using BepInEx;
using UnityEngine;

namespace BD2CutsceneViewer
{
    [BepInPlugin("qzink.bd2.cutsceneviewer", "BD2 Cutscene Viewer", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            var hotkey = Config.Bind("Cutscene", "MenuHotkey", KeyCode.F9, "打开或关闭技能动画菜单的快捷键。");
            var costumeId = Config.Bind("Cutscene", "CostumeId", 0, "上次选择的服装 ID。");
            var debug = Config.Bind("Cutscene", "Debug", false, "在技能动画菜单中显示服装 ID 输入框。");

            var host = new GameObject("BD2CutsceneViewer.Menu");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            var menu = host.AddComponent<CutsceneMenu>();

            var bridge = GameCompatibility.Bind(Logger);
            menu.Initialize(hotkey, costumeId, debug, bridge, Logger);
            if (bridge == null)
                Logger.LogWarning(GameCompatibility.IncompatibleVersionMessage);
            else
                Logger.LogInfo("BD2 Cutscene Viewer plugin successfully loaded.");
        }
    }
}
