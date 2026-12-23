using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MidnightPump
{
    public static class UiFactory
    {
        static TMP_FontAsset _font;
        static Font _legacy;

        public static TMP_FontAsset FontAsset
        {
            get
            {
                if (_font != null) return _font;
                if (TMP_Settings.defaultFontAsset != null)
                {
                    _font = TMP_Settings.defaultFontAsset;
                    return _font;
                }

                Font source = LegacyFont;
                if (source != null)
                    _font = TMP_FontAsset.CreateFontAsset(source);
                return _font;
            }
        }

        public static Font LegacyFont
        {
            get
            {
                if (_legacy != null) return _legacy;
                _legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_legacy == null)
                    _legacy = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _legacy;
            }
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<XRUIInputModule>();
        }

        public static Canvas CreateWorldCanvas(string name, Transform parent, Vector2 size, float worldWidth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            float scale = worldWidth / Mathf.Max(1f, size.x);
            rt.localScale = Vector3.one * scale;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.08f, 0.82f);
            return canvas;
        }

        public static TextMeshProUGUI AddText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (FontAsset != null) tmp.font = FontAsset;
            var rt = tmp.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return tmp;
        }

        public static Button AddButton(Transform parent, string name, string label, Vector2 anchored, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = anchored;
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.25f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            button.colors = colors;

            var text = AddText(go.transform, "Label", label, 28, TextAlignmentOptions.Center, Color.white);
            text.raycastTarget = false;
            return button;
        }

        public static RectTransform Stretch(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }
    }
}
