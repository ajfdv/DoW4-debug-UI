using System;
using HarmonyLib;

namespace DOWDebugMenu
{
    internal static class ApplicationUpdateHooks
    {
        internal static void Install(Harmony harmony)
        {
            var type = FindUpdateBehaviourType();
            if (type == null)
            {
                Plugin.Logger?.LogError("ApplicationUpdateBehaviour was not found; debug menu hooks were not installed.");
                return;
            }

            var update = AccessTools.Method(type, "Update");
            var onGui = AccessTools.Method(type, "OnGUI");
            if (update == null || onGui == null)
            {
                Plugin.Logger?.LogError($"Debug menu hook methods missing: Update={update != null}, OnGUI={onGui != null}");
                return;
            }

            harmony.Patch(update, postfix: new HarmonyMethod(typeof(ApplicationUpdateHooks), nameof(UpdatePostfix)));
            harmony.Patch(onGui, postfix: new HarmonyMethod(typeof(ApplicationUpdateHooks), nameof(OnGuiPostfix)));
            Plugin.Logger?.LogInfo("ApplicationUpdateBehaviour debug menu hooks installed.");
        }

        private static Type FindUpdateBehaviourType()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType("KingArt.GameCore.Internal.ApplicationUpdater.ApplicationUpdateBehaviour", false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static void UpdatePostfix()
        {
            DebugMenuGui.Instance.Update();
        }

        private static void OnGuiPostfix()
        {
            DebugMenuGui.Instance.Draw();
        }
    }
}
