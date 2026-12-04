using UnityEngine;
using UnityEngine.UI;

namespace BD2CutsceneViewer
{
    internal partial class CutsceneMenu
    {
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

        private void DestroyStyleTextures()
        {
            if (windowBackground != null) Destroy(windowBackground);
            if (fieldBackground != null) Destroy(fieldBackground);
            if (buttonBackground != null) Destroy(buttonBackground);
            if (highlightBackground != null) Destroy(highlightBackground);
        }
    }
}
