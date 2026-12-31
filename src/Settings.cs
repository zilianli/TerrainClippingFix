using System.Collections.Generic;
using Colossal;
using Colossal.IO.AssetDatabase;
using Colossal.Json;
using Colossal.Localization;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;

namespace TerrainClippingFix
{
    // The game saves a changed setting by class name, so LoadSettings must use the same
    // name and it has to be unique across mods.
    [FileLocation("ModsSettings/TerrainClippingFix/TerrainClippingFix")]
    public sealed class TerrainClippingFixSettings : ModSetting
    {
        readonly Dictionary<string, MemorySource> locales = new Dictionary<string, MemorySource>();

        public TerrainClippingFixSettings(IMod mod) : base(mod) { SetDefaults(); }

        [SettingsUISection("General")]
        public bool Enabled { get; set; }

        [Exclude] // shown in the options page, never written to the settings file
        [SettingsUISection("General")]
        public string Status => ClipFix.Describe(Chinese);

        static bool Chinese =>
            GameManager.instance?.localizationManager?.activeLocaleId?.StartsWith("zh") ?? false;

        public override void SetDefaults() { Enabled = true; }

        public void Register(TerrainClippingFixSettings defaults)
        {
            AddLocale("en-US", "Terrain Clipping Fix",
                "Fix terrain clipping",
                "Keeps terrain and roads correct when the camera is close to tunnel entrances and sunken roads. "
                    + "Turn off to compare with the vanilla game. Takes effect immediately.",
                "Status", "Whether the fix is currently in use.");
            AddLocale("zh-HANS", "地形穿模修复",
                "修复地形穿模",
                "镜头靠近隧道口和下沉道路时，保持地形与路面正常显示。关闭后恢复原版效果，可用于对比。立即生效。",
                "状态", "显示修复当前是否正在生效。");
            AssetDatabase.global.LoadSettings(nameof(TerrainClippingFixSettings), this, defaults);
            RegisterInOptionsUI();
        }

        public void Unregister()
        {
            UnregisterInOptionsUI();
            var manager = GameManager.instance?.localizationManager;
            if (manager != null)
                foreach (var pair in locales) manager.RemoveSource(pair.Key, pair.Value);
            locales.Clear();
        }

        void AddLocale(string locale, string title, string enabled, string enabledDesc, string status, string statusDesc)
        {
            var source = new MemorySource(new Dictionary<string, string>
            {
                { GetSettingsLocaleID(), title },
                { GetOptionTabLocaleID("General"), title },
                { GetOptionLabelLocaleID(nameof(Enabled)), enabled },
                { GetOptionDescLocaleID(nameof(Enabled)), enabledDesc },
                { GetOptionLabelLocaleID(nameof(Status)), status },
                { GetOptionDescLocaleID(nameof(Status)), statusDesc },
            });
            GameManager.instance.localizationManager.AddSource(locale, source);
            locales[locale] = source;
        }
    }
}
