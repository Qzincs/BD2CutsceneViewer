using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace BD2CutsceneViewer
{
    internal class CutsceneMenu : MonoBehaviour
    {
        private bool isMenuVisible = false;
        private bool isCompatible = false;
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
        private GameObject inputBlocker;
        private RectTransform inputBlockerRect;
        private GUIStyle windowStyle;
        private GUIStyle titleStyle;
        private GUIStyle labelStyle;
        private GUIStyle fieldStyle;
        private GUIStyle buttonStyle;
        private Texture2D windowBackground;
        private Texture2D fieldBackground;
        private Texture2D buttonBackground;
        private Texture2D highlightBackground;

        internal void Initialize(ConfigEntry<KeyCode> hotkey, ConfigEntry<int> costumeId, ConfigEntry<bool> debug, bool isCompatible, ManualLogSource logSource)
        {
            this.hotkey = hotkey;
            this.costumeId = costumeId;
            this.debug = debug;
            this.logger = logSource;
            this.isCompatible = isCompatible;

            if (!isCompatible)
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
            if (Input.GetKeyDown(hotkey.Value))
            {
                isMenuVisible = !isMenuVisible;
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
                float height = Mathf.Clamp(Screen.height - 16f, 1f, isCompatible ? 720f : 140f);
                menuRect.size = new Vector2(width, height);
                menuRect.x = Mathf.Clamp(menuRect.x, 0f, Screen.width - width);
                menuRect.y = Mathf.Clamp(menuRect.y, 0f, Screen.height - height);
                menuRect = GUILayout.Window(1, menuRect, DrawWindow, GUIContent.none, windowStyle,
                    GUILayout.Width(width), GUILayout.Height(height));
                UpdateInputBlocker();
            }
        }

        private void DrawWindow(int windowID)
        {
            GUILayout.Label("BD2 Cutscene Viewer", titleStyle);
            GUILayout.Space(8f);
            if (isCompatible)
            {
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
                GameCutsceneBridge.WithViewer(viewer => OpenWithViewer(viewer, id));
            }
            catch (Exception ex) when (!(ex is ExitGUIException))
            {
                ReportPlaybackFailure(id, ex.ToString());
            }
        }

        private void OpenWithViewer(CutsceneViewerUI viewer, int id)
        {
            if (viewer == null)
            {
                ReportPlaybackFailure(id, "The game returned no cutscene viewer.");
                return;
            }

            try
            {
                GameCutsceneBridge.Show(viewer, id);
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

        private void UpdateInputBlocker()
        {
            if (!isMenuVisible)
            {
                if (inputBlocker != null)
                    inputBlocker.SetActive(false);
                return;
            }

            if (inputBlocker == null)
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;
                gameObject.AddComponent<GraphicRaycaster>();
                inputBlocker = new GameObject("RaycastPanel");
                inputBlocker.transform.SetParent(gameObject.transform, false);
                inputBlockerRect = inputBlocker.AddComponent<RectTransform>();
                inputBlockerRect.anchorMin = new Vector2(0f, 1f);
                inputBlockerRect.anchorMax = new Vector2(0f, 1f);
                inputBlockerRect.pivot = new Vector2(0f, 1f);
                Image image = inputBlocker.AddComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = true;
            }
            inputBlockerRect.anchoredPosition = new Vector2(menuRect.x, -menuRect.y);
            inputBlockerRect.sizeDelta = new Vector2(menuRect.width, menuRect.height);
            inputBlocker.SetActive(true);
        }

        private void EnsureStyles()
        {
            if (windowStyle != null) return;

            windowBackground = SolidTexture(new Color32(22, 26, 34, 255));
            fieldBackground = SolidTexture(new Color32(42, 49, 62, 255));
            buttonBackground = SolidTexture(new Color32(53, 72, 96, 255));
            highlightBackground = SolidTexture(new Color32(66, 93, 123, 255));

            windowStyle = new GUIStyle { padding = new RectOffset(16, 16, 10, 14) };
            windowStyle.normal.background = windowBackground;
            windowStyle.onNormal.background = windowBackground;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true
            };
            labelStyle.normal.textColor = Color.white;
            titleStyle = new GUIStyle(labelStyle) { fontSize = 18 };

            fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                border = new RectOffset(),
                padding = new RectOffset(9, 9, 3, 3),
                fixedHeight = 30f
            };
            fieldStyle.normal.background = fieldBackground;
            fieldStyle.hover.background = fieldBackground;
            fieldStyle.active.background = highlightBackground;
            fieldStyle.focused.background = highlightBackground;
            fieldStyle.normal.textColor = fieldStyle.hover.textColor =
                fieldStyle.active.textColor = fieldStyle.focused.textColor = Color.white;

            buttonStyle = new GUIStyle(GUI.skin.button) { border = new RectOffset(), fixedHeight = 30f };
            buttonStyle.normal.background = buttonBackground;
            buttonStyle.hover.background = buttonStyle.focused.background = highlightBackground;
            buttonStyle.active.background = fieldBackground;
            buttonStyle.normal.textColor = buttonStyle.hover.textColor =
                buttonStyle.active.textColor = buttonStyle.focused.textColor = Color.white;
        }

        private static Texture2D SolidTexture(Color32 color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (windowBackground != null) Destroy(windowBackground);
            if (fieldBackground != null) Destroy(fieldBackground);
            if (buttonBackground != null) Destroy(buttonBackground);
            if (highlightBackground != null) Destroy(highlightBackground);
        }
    }
}
