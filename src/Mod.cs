using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Game;
using Game.Areas;
using Game.Modding;
using Game.Rendering;
using Game.Simulation;
using Game.Tools;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TerrainClippingFix
{
    public sealed class Mod : IMod
    {
        GameObject host;
        TerrainClippingFixSettings settings;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // The game keeps the last instance created per mod, so the defaults come first.
            var defaults = new TerrainClippingFixSettings(this);
            settings = new TerrainClippingFixSettings(this);
            // A problem with the options page must not stop the fix; it then runs with defaults.
            try { settings.Register(defaults); }
            catch (Exception e) { ClipFix.Log("options page unavailable: " + e); }
            host = new GameObject("TerrainClippingFix");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<ClipFix>().Init(updateSystem.World, settings);
        }

        public void OnDispose()
        {
            if (host) { host.SetActive(false); UnityEngine.Object.Destroy(host); }
            settings?.Unregister();
            settings = null;
        }
    }

    // Replaces the game's terrain clip callback. Road and area volumes are counted with
    // the depth-fail shader; the final depth write stays the vanilla pass.
    [DefaultExecutionOrder(30000)]
    public sealed class ClipFix : MonoBehaviour
    {
        const int RoadPass = 0, AreaPass = 1, VanillaDepthPass = 3;
        const int RoadStride = 104;
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly int RoadDataId = Shader.PropertyToID("_RoadData");
        static readonly int ClipOffsetId = Shader.PropertyToID("_ClipOffset");

        TerrainSystem terrain;
        RenderingSystem rendering;
        ToolSystem tools;
        Func<ComputeBuffer> roadBuffer;
        Func<int> roadCount;
        Material vanillaMaterial, material;
        Mesh roadMesh;
        AssetBundle bundle;

        TerrainSurface surface;
        Action<CommandBuffer, HDCamera> vanilla, draw, blocked;
        static readonly Unity.Profiling.ProfilerMarker DrawMarker = new Unity.Profiling.ProfilerMarker("TerrainClippingFix.Record");
        TerrainClippingFixSettings settings;
        bool ready, loggedDraw, lastEnabled;
        string error;
        static ClipFix active;

        // Text for the options page.
        public static string Describe(bool chinese)
        {
            if (!active || active.error != null)
                return chinese ? "出错，正在使用原版效果（见 TerrainClippingFix.log）" : "Error, using vanilla (see TerrainClippingFix.log)";
            if (!active.settings.Enabled) return chinese ? "已关闭，正在使用原版效果" : "Off, using vanilla";
            if (active.blocked != null) return chinese ? "其他组件已接管地形裁切，修复已暂停" : "Paused, another component controls terrain clipping";
            if (!active.surface || active.surface.RenderClipAreas != active.draw) return chinese ? "等待进入城市" : "Waiting for a city";
            return chinese ? "修复正在生效" : "Fix is active";
        }

        internal static void Log(string msg)
        {
            try
            {
                File.AppendAllText(Path.Combine(Application.persistentDataPath, "TerrainClippingFix.log"),
                    DateTime.Now.ToString("s") + " " + msg + Environment.NewLine);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning(e.Message); }
        }

        void Fail(string reason)
        {
            ready = false;
            Restore();
            error = reason;
            Log("vanilla clipping in use: " + reason);
        }

        public void Init(World world, TerrainClippingFixSettings modSettings)
        {
            settings = modSettings;
            draw = Draw;
            lastEnabled = settings.Enabled;
            active = this;
            try
            {
                Log("release=1.0.0.1 game=" + Application.version + " version=" + typeof(Mod).Assembly.GetName().Version + " unity=" + Application.unityVersion
                    + " api=" + SystemInfo.graphicsDeviceType
                    + " enabled=" + settings.Enabled);
                ValidateLayout();
                terrain = world.GetOrCreateSystemManaged<TerrainSystem>();
                rendering = world.GetOrCreateSystemManaged<RenderingSystem>();
                tools = world.GetOrCreateSystemManaged<ToolSystem>();
                roadBuffer = Getter<ComputeBuffer>("clipMapBuffer");
                roadCount = Getter<int>("clipMapInstances");

                using (var stream = typeof(Mod).Assembly.GetManifestResourceStream("terrainclippingfix.bundle"))
                using (var bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    bundle = AssetBundle.LoadFromMemory(bytes.ToArray());
                }
                if (!bundle) throw new InvalidOperationException("shader bundle did not load");
                var shader = bundle.LoadAllAssets<Shader>().FirstOrDefault();
                if (!shader || shader.name != "Hidden/TerrainClippingFix/RoadClipZFail" || !shader.isSupported) throw new InvalidOperationException("shader is not supported");
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                if (material.passCount != 2) throw new InvalidOperationException("shader passes=" + material.passCount);
                ready = true;
                Log("shader ready");
            }
            catch (Exception e) { Fail(e.ToString()); }
        }

        static void ValidateLayout()
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                !SystemInfo.supportsInstancing || SystemInfo.graphicsShaderLevel < 50)
                throw new NotSupportedException("Requires D3D11, shader model 5 and instancing");
            var globals = typeof(HDCamera).Assembly.GetType("UnityEngine.Rendering.HighDefinition.ShaderVariablesGlobal", true);
            // RoadClipZFail reads these two packed HDRP registers, c20 and c44.
            if (!globals.IsLayoutSequential ||
                globals.GetField("_ViewProjMatrix", Flags)?.FieldType != typeof(Matrix4x4) ||
                globals.GetField("_WorldSpaceCameraPos_Internal", Flags)?.FieldType != typeof(Vector4) ||
                System.Runtime.InteropServices.Marshal.OffsetOf(globals, "_ViewProjMatrix").ToInt32() != 320 ||
                System.Runtime.InteropServices.Marshal.OffsetOf(globals, "_WorldSpaceCameraPos_Internal").ToInt32() != 704)
                throw new NotSupportedException("HDRP global shader layout changed");
        }

        Func<T> Getter<T>(string name)
        {
            var get = typeof(TerrainSystem).GetProperty(name, Flags)?.GetGetMethod(true);
            if (get == null) throw new MissingMemberException("TerrainSystem." + name);
            return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), terrain, get);
        }

        T Field<T>(string name) where T : UnityEngine.Object
        {
            return typeof(TerrainSystem).GetField(name, Flags)?.GetValue(terrain) as T;
        }

        void Draw(CommandBuffer cmd, HDCamera hd)
        {
            if (!ready || !surface || !settings.Enabled || surface.RenderClipAreas != draw) { vanilla(cmd, hd); return; }

            using (DrawMarker.Auto()) Record(cmd, hd);
        }

        void Record(CommandBuffer cmd, HDCamera hd)
        {
            int count;
            Mesh areas = null;
            try
            {
                count = roadCount();
                if (count > 0)
                {
                    var buffer = roadBuffer();
                    if (buffer == null || !buffer.IsValid() || buffer.stride != RoadStride || count > buffer.count)
                        throw new InvalidOperationException("unexpected road clip buffer");
                    material.SetBuffer(RoadDataId, buffer);
                }
                var camera = hd.camera;
                Vector4 offset = camera.transform.position;
                offset.w = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) * 0.002f;
                material.SetVector(ClipOffsetId, offset);
                // Vanilla rule: hide area clipping while surfaces are being edited.
                if (rendering.hideOverlay || tools.activeTool == null
                    || (tools.activeTool.requireAreas & AreaTypeMask.Surfaces) == 0)
                    areas = terrain.areaClipMesh;
                if (!material || !vanillaMaterial || !roadMesh) throw new InvalidOperationException("vanilla clip assets are gone");
            }
            catch (Exception e)
            {
                ready = false;
                Fail(e.ToString());
                vanilla(cmd, hd);
                return;
            }

            // Never replay the vanilla callback over partially submitted stencil draws.
            try
            {
                if (count > 0) cmd.DrawMeshInstancedProcedural(roadMesh, 0, material, RoadPass, count);
                if (areas) cmd.DrawMesh(areas, Matrix4x4.identity, material, 0, AreaPass);
                cmd.DrawProcedural(Matrix4x4.identity, vanillaMaterial, VanillaDepthPass, MeshTopology.Triangles, 3, 1);
            }
            catch (Exception e)
            {
                Fail("draw failed, reverting on next callback: " + e);
                return;
            }
            if (!loggedDraw) { loggedDraw = true; Log("fix drawing, road volumes=" + count); }
        }

        void LateUpdate()
        {
            if (!ready) return;
            try { UpdateCallback(); }
            catch (Exception e) { Fail(e.ToString()); }
        }

        void UpdateCallback()
        {
            if (settings.Enabled != lastEnabled)
            {
                lastEnabled = settings.Enabled;
                Log("switch " + (lastEnabled ? "ON" : "OFF"));
            }
            if (!lastEnabled)
            {
                if (surface || blocked != null) Restore();
                return;
            }
            var current = TerrainSurface.GetValidSurface();
            if (surface && surface != current) Restore();
            var callback = current ? current.RenderClipAreas : null;
            if (callback == null) { Restore(); return; }
            if (callback == draw) { surface = current; blocked = null; return; }
            if (ReferenceEquals(blocked, callback)) return;
            if (!ReferenceEquals(callback.Target, terrain) || callback.GetInvocationList().Length != 1)
            {
                blocked = callback;
                Log("paused for another clip callback");
                return;
            }
            vanillaMaterial = Field<Material>("m_ClipMaterial");
            roadMesh = Field<Mesh>("m_ClipMesh");
            if (!roadMesh || !vanillaMaterial || vanillaMaterial.passCount != 5 || roadMesh.vertexCount != 36 || roadMesh.GetIndexCount(0) != 204)
            {
                ready = false;
                Fail("vanilla clip assets changed");
                return;
            }
            Restore();
            surface = current;
            vanilla = callback;
            current.RenderClipAreas = draw;
            Log("callback installed");
        }

        void Restore()
        {
            if (surface && surface.RenderClipAreas == draw) surface.RenderClipAreas = vanilla;
            surface = null;
            blocked = null;
        }

        void OnDisable() { Restore(); }

        void OnDestroy()
        {
            if (active == this) active = null;
            if (material) Destroy(material);
            if (bundle) bundle.Unload(true);
        }
    }
}



