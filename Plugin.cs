using BepInEx;
using UnityEngine;

namespace BD2CutsceneViewer
{
    [BepInPlugin("qzink.bd2.cutsceneviewer", "BD2 Cutscene Viewer", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            var hotkey = Config.Bind("Cutscene", "MenuHotkey", KeyCode.F9, "The hotkey to show or hide the cutscene viewer menu.");
            var costumeId = Config.Bind("Cutscene", "CostumeId", 0, "Last selected costume ID.");
            var debug = Config.Bind("Cutscene", "Debug", false, "Show the manual costume ID input in the cutscene menu.");

            var host = new GameObject("BD2CutsceneViewer.Menu");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            var menu = host.AddComponent<CutsceneMenu>();

            bool isCompatible = GameCompatibility.Check();
            menu.Initialize(hotkey, costumeId, debug, isCompatible, Logger);
            if (!isCompatible)
                Logger.LogWarning(GameCompatibility.IncompatibleVersionMessage);
            else
                Logger.LogInfo("BD2 Cutscene Viewer plugin successfully loaded.");
        }
    }
}
