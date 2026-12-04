using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using Newtonsoft.Json;
using UnityEngine;

namespace BD2CutsceneViewer
{
    internal partial class CutsceneMenu : MonoBehaviour
    {
        private bool isMenuVisible = false;
        private GameCutsceneBridge bridge;
        private ConfigEntry<KeyCode> hotkey;
        private ConfigEntry<int> costumeId;
        private ConfigEntry<bool> debug;
        private ManualLogSource logger;
        private List<Costume> costumes = new List<Costume>();
        private string manifestMessage;
        private string playbackMessage;

        private Rect menuRect = new Rect(20, 80, 400, 600);
        private string inputText = string.Empty;
        private string searchText = string.Empty;
        private Vector2 scrollPosition;

        internal void Initialize(ConfigEntry<KeyCode> hotkey, ConfigEntry<int> costumeId, ConfigEntry<bool> debug, GameCutsceneBridge bridge, ManualLogSource logSource)
        {
            this.hotkey = hotkey;
            this.costumeId = costumeId;
            this.debug = debug;
            this.logger = logSource;
            this.bridge = bridge;

            if (bridge == null)
                return;

            string pluginPath = typeof(Plugin).Assembly.Location;
            string pluginDir = Path.GetDirectoryName(pluginPath);
            string manifestPath = Path.Combine(pluginDir, "cutscene_costumes.json");
            try
            {
                costumes = Costume.Load(manifestPath, out int skipped);
                if (skipped > 0)
                    logger.LogWarning($"Skipped {skipped} invalid costume entries in {manifestPath}.");
                if (costumes.Count == 0)
                    manifestMessage = "No costume entries found in cutscene_costumes.json.";
                logger.LogInfo($"Loaded {costumes.Count} costumes from {manifestPath}");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                manifestMessage = WithLogPath("Could not load cutscene_costumes.json.");
                logger.LogWarning($"Could not load {manifestPath}: {ex.Message}");
            }
        }

        private void Update()
        {
            if (HandleRecordingUpdate()) return;

            if (Input.GetKeyDown(hotkey.Value))
            {
                isMenuVisible = !isMenuVisible;
                recordingNotice = null;
                playbackMessage = null;
                UpdateInputBlocker();
                if (isMenuVisible)
                    inputText = costumeId.Value.ToString();
            }
        }

        private void OnGUI()
        {
            if (isMenuVisible)
            {
                EnsureStyles();
                float width = Mathf.Clamp(Screen.width - 16f, 1f, 560f);
                float height = Mathf.Clamp(Screen.height - 16f, 1f, bridge != null ? 720f : 140f);
                menuRect.size = new Vector2(width, height);
                menuRect.x = Mathf.Clamp(menuRect.x, 0f, Screen.width - width);
                menuRect.y = Mathf.Clamp(menuRect.y, 0f, Screen.height - height);
                menuRect = GUILayout.Window(1, menuRect, DrawWindow, GUIContent.none, windowStyle,
                    GUILayout.Width(width), GUILayout.Height(height));
                if (isMenuVisible || !waitingForViewer) UpdateInputBlocker();
            }
        }

        private void DrawWindow(int windowID)
        {
            GUILayout.Label("BD2 Cutscene Viewer", titleStyle);
            GUILayout.Space(8f);
            if (bridge != null)
            {
                if (recordingNotice != null)
                    GUILayout.Label(recordingNotice, labelStyle);
                DrawSearchResults();
                if (debug.Value)
                    DrawManualInput();
            }
            else
            {
                GUILayout.Label(GameCompatibility.IncompatibleVersionMessage, labelStyle);
                GUILayout.FlexibleSpace();
            }

            if (playbackMessage != null)
                GUILayout.Label(playbackMessage, labelStyle);

            GUILayout.Space(6f);
            if (bridge != null)
                GUILayout.Label($"Record saves after one loop. Press {hotkey.Value} while recording to save early.", labelStyle);
            GUILayout.Label($"Menu hotkey: {hotkey.Value}", labelStyle);
            GUI.DragWindow(new Rect(0, 0, menuRect.width, 38f));
        }

        private void DrawSearchResults()
        {
            if (manifestMessage != null)
            {
                GUILayout.Label(manifestMessage, labelStyle);
                GUILayout.FlexibleSpace();
                return;
            }

            GUILayout.Label("Search", labelStyle);
            string newSearchText = GUILayout.TextField(searchText, fieldStyle);
            if (searchText != newSearchText)
            {
                searchText = newSearchText;
                scrollPosition = Vector2.zero;
            }
            string query = searchText.Trim();
            bool hasMatches = false;
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
            foreach (Costume costume in costumes)
            {
                if (query.Length == 0 || costume.Matches(query))
                {
                    hasMatches = true;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{costume.Id}  {costume.Character} - {costume.Name}", labelStyle, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Open", buttonStyle, GUILayout.Width(80f)))
                    {
                        SelectCostume(costume.Id);
                    }
                    if (GUILayout.Button("Record", buttonStyle, GUILayout.Width(72f)))
                    {
                        RequestRecording(costume.Id);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (!hasMatches)
                GUILayout.Label("No matching costumes.", labelStyle);
            GUILayout.EndScrollView();
        }

        private void DrawManualInput()
        {
            GUILayout.Space(10f);
            GUILayout.Label("Manual Costume ID", labelStyle);
            GUILayout.BeginHorizontal();
            inputText = GUILayout.TextField(inputText, fieldStyle);
            if (GUILayout.Button("Open", buttonStyle, GUILayout.Width(80f)))
            {
                if (int.TryParse(inputText, out int costumeId) && costumeId > 0)
                {
                    SelectCostume(costumeId);
                }
                else
                    logger.LogInfo($"Invalid Costume ID={inputText}");
            }
            GUILayout.EndHorizontal();
        }

        private void SelectCostume(int id)
        {
            costumeId.Value = id;
            inputText = id.ToString();
            playbackMessage = null;
            try
            {
                bridge.WithViewer(viewer => OpenWithViewer(viewer, id));
            }
            catch (Exception ex) when (!(ex is ExitGUIException))
            {
                ReportPlaybackFailure(id, ex.ToString());
            }
        }

        private void OpenWithViewer(Component viewer, int id)
        {
            if (viewer == null)
            {
                ReportPlaybackFailure(id, "The game returned no cutscene viewer.");
                return;
            }

            try
            {
                bridge.Show(viewer, id);
            }
            catch (Exception ex) when (!(ex is ExitGUIException))
            {
                ReportPlaybackFailure(id, ex.ToString());
                return;
            }

            isMenuVisible = false;
            UpdateInputBlocker();
            logger.LogInfo($"Opened cutscene for costume {id}.");
        }

        private void ReportPlaybackFailure(int id, string details)
        {
            string message = $"Could not open the cutscene for costume {id}.";
            playbackMessage = WithLogPath(message);
            logger.LogError($"{message} {details}");
        }

        private static string WithLogPath(string message)
        {
            string path = Path.Combine(BepInEx.Paths.BepInExRootPath, "LogOutput.log");
            return $"{message}\nOpen this log file for details: {path}";
        }

        private void OnDestroy()
        {
            DisposeRecording();
            DestroyStyleTextures();
        }
    }
}
