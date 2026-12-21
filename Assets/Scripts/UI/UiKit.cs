using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BridgeViz
{
    public static class UiKit
    {
        public static readonly Color BgDark = Hex("#0E1B17");
        public static readonly Color BgPanel = Hex("#152A24");
        public static readonly Color BgPanel2 = Hex("#1C352D");
        public static readonly Color Primary = Hex("#2F6B5E");
        public static readonly Color Wood = Hex("#B47A45");
        public static readonly Color Gold = Hex("#D8B25A");
        public static readonly Color Cream = Hex("#F5EFE3");
        public static readonly Color Muted = Hex("#A8B8B0");
        public static readonly Color Coral = Hex("#D07A57");

        private static TMP_FontAsset body;
        private static TMP_FontAsset bold;
        private static TMP_FontAsset serif;
        private static Sprite roundedSprite;

        public static TMP_FontAsset Body => body != null ? body : (body = Resources.Load<TMP_FontAsset>("Fonts/NotoSansSC-Regular"));
        public static TMP_FontAsset Bold => bold != null ? bold : (bold = Resources.Load<TMP_FontAsset>("Fonts/NotoSansSC-Bold"));
        public static TMP_FontAsset Serif => serif != null ? serif : (serif = Resources.Load<TMP_FontAsset>("Fonts/SourceHanSerifSC-SemiBold"));

        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        public static Sprite Rounded
        {
            get
            {
                if (roundedSprite == null) roundedSprite = MakeRoundedSprite(64, 18);
                return roundedSprite;
            }
        }

        private static Sprite MakeRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "RoundedRectRuntime";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f, dy = 0f;
                    if (x < r) dx = r - x - 0.5f; else if (x > size - r - 1) dx = x - (size - r - 1) + 0.5f;
                    if (y < r) dy = r - y - 0.5f; else if (y > size - r - 1) dy = y - (size - r - 1) + 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sp.name = "RoundedRect";
            return sp;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static Canvas CreateCanvas(string name)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Stretch(GameObject go, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image RawRect(Transform parent, string name, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TMP_Text Label(Transform parent, string name, string text, float size, Color color, bool isBold = false, bool isSerif = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = isSerif ? Serif : (isBold ? Bold : Body);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = true;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Color bg, Color fg, UnityAction onClick, float fontSize = 24f, bool bold = true)
        {
            var img = Panel(parent, name, bg, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var text = Label(img.transform, "Label", label, fontSize, fg, bold, false, TextAlignmentOptions.Center);
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 4f);
            rt.offsetMax = new Vector2(-12f, -4f);
            return btn;
        }

        public static void SetButtonLabel(Button btn, string label)
        {
            var t = btn.GetComponentInChildren<TMP_Text>();
            if (t != null) t.text = label;
        }

        public static Image Divider(Transform parent, Color color)
        {
            return RawRect(parent, "Divider", color, false);
        }

        public static string RichTitle(string title, string body, Color titleColor, Color bodyColor)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(titleColor) + "><b>" + title + "</b></color>\n" +
                   "<size=85%><color=#" + ColorUtility.ToHtmlStringRGB(bodyColor) + ">" + body + "</color></size>";
        }
    }
}