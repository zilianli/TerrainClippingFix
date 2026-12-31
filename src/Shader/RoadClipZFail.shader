// Depth-fail replacement for passes 0 (roads) and 2 (areas) of the game's
// Hidden/TerrainCascade/RoadClip. The vanilla passes invert the stencil for every
// clip-volume face IN FRONT of the terrain, which miscounts once the camera is inside
// a volume. Counting the faces BEHIND the terrain gives the same parity for a closed
// volume and does not depend on where the camera is.
Shader "Hidden/TerrainClippingFix/RoadClipZFail"
{
    SubShader
    {
        Cull Off
        ZTest Greater
        ZWrite Off
        ZClip False // keep faces beyond the far plane (shadow cascades) in the count
        ColorMask 0
        Stencil { Ref 192 ReadMask 255 WriteMask 192 Comp Always Pass Invert Fail Keep ZFail Keep }

        HLSLINCLUDE
        #pragma target 5.0
        #pragma only_renderers d3d11

        // Same name and offsets as HDRP's global buffer; only these two members are used.
        cbuffer ShaderVariablesGlobal
        {
            float4x4 _ViewProjMatrix : packoffset(c20);
            float4 _WorldSpaceCameraPos_Internal : packoffset(c44);
        };

        float4 _ClipOffset; // xyz camera position, w lift per metre of distance

        float4 ToClip(float3 world)
        {
            return mul(_ViewProjMatrix, float4(world - _WorldSpaceCameraPos_Internal.xyz, 1.0));
        }

        void frag() {}
        ENDHLSL

        Pass // 0: roads
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct RoadData // 104 bytes, TerrainSystem.ClipMapDraw
            {
                float4 leftX, leftY, leftZ;
                float4 rightX, rightY, rightZ;
                float height;
                float offsetFactor;
            };
            StructuredBuffer<RoadData> _RoadData;

            float4 vert(float3 v : POSITION, float2 uv : TEXCOORD0, uint id : SV_InstanceID) : SV_POSITION
            {
                RoadData r = _RoadData[id];
                float t = uv.y, s = 1.0 - t;
                float4 b = float4(s * s * s, 3.0 * s * s * t, 3.0 * s * t * t, t * t * t);
                float3 left = float3(dot(r.leftX, b), dot(r.leftY, b), dot(r.leftZ, b));
                float3 right = float3(dot(r.rightX, b), dot(r.rightY, b), dot(r.rightZ, b));
                float3 p = lerp(left, right, uv.x);
                p.y += r.height * v.y;
                p.y += distance(_ClipOffset.xyz, p) * _ClipOffset.w * r.offsetFactor * v.y;
                return ToClip(p);
            }
            ENDHLSL
        }

        Pass // 1: areas
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 v : POSITION) : SV_POSITION
            {
                float3 p = v.xyz;
                p.y += distance(_ClipOffset.xyz, p) * _ClipOffset.w * v.w;
                return ToClip(p);
            }
            ENDHLSL
        }
    }
}
