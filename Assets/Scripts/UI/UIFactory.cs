using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityLife
{
    /// <summary>Code-built uGUI helpers: a single consistent "dark glass + amber" look with no default Unity styling.</summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.06f, 0.09f, 0.16f, 0.86f);
        public static readonly Color PanelLight = new Color(0.11f, 0.15f, 0.26f, 0.95f);
        public static readonly Color Accent = new Color(1f, 0.72f, 0.16f, 1f);
        public static readonly Color Accent2 = new Color(0.22f, 0.78f, 1f, 1f);
        public static readonly Color Good = new Color(0.30f, 0.88f, 0.52f, 1f);
        public static readonly Color Bad = new Color(1f, 0.38f, 0.40f, 1f);
        public static readonly Color TextMain = new Color(0.96f, 0.97f, 1f, 1f);
        public static readonly Color TextDim = new Color(0.68f, 0.74f, 0.88f, 1f);

        static Font font;
        static Sprite rounded, circle, white;

        public static Font GetFont()
        {
            if (font == null)
            {
                font = Resources.Load<Font>("Fonts/LilitaOne");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }

        public static Sprite White()
        {
            if (white != null) return white;
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply();
            white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            return white;
        }

        public static Sprite Rounded()
        {
            if (rounded != null) return rounded;
            const int S = 64; const float R = 22f;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float px = Mathf.Min(x + 0.5f, S - x - 0.5f);
                    float py = Mathf.Min(y + 0.5f, S - y - 0.5f);
                    float a = 1f;
                    if (px < R && py < R)
                    {
                        float d = Mathf.Sqrt((R - px) * (R - px) + (R - py) * (R - py));
                        a = Mathf.Clamp01(R - d + 0.5f);
                    }
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            rounded = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            return rounded;
        }

        public static Sprite Circle()
        {
            if (circle != null) return circle;
            const int S = 128;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            float c = (S - 1) * 0.5f, r = S * 0.5f - 1f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                }
            t.Apply();
            circle = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }

        // ---------- structure ----------
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        public static void Stretch(RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
        }

        public static Image Box(Transform parent, string name, Color color, bool round = true)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = round ? Rounded() : White();
            img.type = round ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, string name = "Text")
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = GetFont();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text Shadowed(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.55f);
            s.effectDistance = new Vector2(2, -2);
            return t;
        }

        // ---------- controls ----------
        public static Button MakeButton(Transform parent, string label, Vector2 size, Action onClick, Color? color = null, int fontSize = 30)
        {
            var img = Box(parent, "Button_" + label, color ?? PanelLight);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.sizeDelta = size;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var txt = Label(rt, label, fontSize, TextMain, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            btn.onClick.AddListener(() => { AudioManager.PlayUI("ui_click"); if (onClick != null) onClick(); });
            img.gameObject.AddComponent<UIHoverSound>();
            return btn;
        }

        public static Slider MakeSlider(Transform parent, Vector2 size, float min, float max, float value, Action<float> onChange)
        {
            var root = Rect("Slider", parent);
            root.sizeDelta = size;
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = Box(root, "Background", new Color(0.02f, 0.04f, 0.09f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0, 0.32f); bg.rectTransform.anchorMax = new Vector2(1, 0.68f);
            bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0, 0.32f); fillArea.anchorMax = new Vector2(1, 0.68f);
            fillArea.offsetMin = new Vector2(4, 0); fillArea.offsetMax = new Vector2(-4, 0);
            var fill = Box(fillArea, "Fill", Accent);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.sizeDelta = new Vector2(10, 0);

            var handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea, 12, 0, 12, 0);
            var handle = Box(handleArea, "Handle", Color.white, false);
            handle.sprite = Circle(); handle.type = Image.Type.Simple;
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(30, 30);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min; slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => { if (onChange != null) onChange(v); });
            return slider;
        }
    }

    public class UIHoverSound : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData e) { AudioManager.PlayUI("ui_hover", 0.5f); }
    }
}
