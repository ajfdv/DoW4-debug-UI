using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace DOWDebugMenu
{
    internal static class PluginInfo
    {
        public const string Guid = "com.ajfdv.dow4.debugmenu";
        public const string Name = "DOWDebugMenu";
        public const string Version = "0.1.0";
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public sealed class Plugin : BasePlugin
    {
        internal static ManualLogSource Logger;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> ToggleKey;
        internal static ConfigEntry<bool> RequireAltModifier;
        internal static ConfigEntry<bool> OpenOnStart;

        private Harmony _harmony;

        public override void Load()
        {
            Logger = Log;

            Enabled = Config.Bind("General", "Enabled", true, "Enable the debug menu.");
            ToggleKey = Config.Bind("General", "ToggleKey", "F10", "Key used to toggle the debug menu. Uses UnityEngine.InputSystem key names.");
            RequireAltModifier = Config.Bind("General", "RequireAltModifier", false, "Require Alt to be held for the toggle key.");
            OpenOnStart = Config.Bind("General", "OpenOnStart", false, "Open the debug menu automatically when the game starts.");

            _harmony = new Harmony(PluginInfo.Guid);
            ApplicationUpdateHooks.Install(_harmony);

            Logger.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded.");
            Logger.LogInfo($"Toggle key: {(RequireAltModifier.Value ? "Alt+" : "")}{ToggleKey.Value}");
        }

        public override bool Unload()
        {
            _harmony?.UnpatchSelf();
            return true;
        }
    }
}

