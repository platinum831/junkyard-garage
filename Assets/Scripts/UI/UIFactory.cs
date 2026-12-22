using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JunkyardGarage
{
    /// <summary>Small helpers that build uGUI objects in code, with runtime-made rounded sprites.</summary>
    public static class UIFactory
    {
        public static Font Font;
        public static Sprite RoundedSprite;
        public static Sprite RoundedSmallSprite;
        public static Sprite CircleSprite;

        public static void Init()
        {
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Font == null)
            {
                Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            RoundedSprite = MakeRoundedSprite(64, 22, "UIRounded");
            RoundedSmallSprite = MakeRoundedSprite(24, 8, "UIRoundedSmall");
            CircleSprite = MakeCircleSprite(64, "UICircle");
        }

        public static RectTransform Node(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform StretchNode(Transform parent, string name)
        {
            RectTransform rt = Node(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool rounded = true, bool raycast = false)
        {
            RectTransform rt = Node(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = rounded ? RoundedSprite : null;
            image.type = rounded ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Image TopLeftImage(Transform parent, string name, float x, float y, float w, float h, Color color, bool rounded = true, bool raycast = false)
        {
            return Image(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), color, rounded, raycast);
        }

        public static Image StretchImage(Transform parent, string name, Color color, bool raycast, bool rounded = false)
        {
            RectTransform rt = StretchNode(parent, name);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = rounded ? RoundedSprite : null;
            image.type = rounded ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Image RegionImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            RectTransform rt = Node(parent, name);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        public static Text Text(Transform parent, string name, string text, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, bool wrap = true)
        {
            RectTransform rt = Node(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = align;
            label.fontStyle = style;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.05f;
            return label;
        }

        public static Text TopLeftText(Transform parent, string name, float x, float y, float w, float h, string text, int fontSize, Color color, TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal, bool wrap = true)
        {
            return Text(parent, name, text, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), fontSize, color, align, style, wrap);
        }

        public static Text StretchText(Transform parent, string name, string text, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            RectTransform rt = StretchNode(parent, name);
            Text label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = align;
            label.fontStyle = style;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.05f;
            return label;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color background, Color textColor, UnityAction onClick, int fontSize = 26, bool interactable = true)
        {
            Image image = Image(parent, name, anchor, pivot, pos, size, background, true, true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.91f, 0.80f, 1f);
            colors.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.70f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.interactable = interactable;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Text text = Text(image.transform, "Label", label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 14f, size.y - 4f), fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            text.name = "Label";
            return button;
        }

        public static Button TopLeftButton(Transform parent, string name, float x, float y, float w, float h, string label, Color background, Color textColor, UnityAction onClick, int fontSize = 24, bool interactable = true)
        {
            return Button(parent, name, label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), background, textColor, onClick, fontSize, interactable);
        }

        public static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float value, Color backgroundColor, Color fillColor)
        {
            Image background = Image(parent, name, anchor, pivot, pos, size, backgroundColor, true, false);
            background.sprite = RoundedSmallSprite;
            RectTransform fillRect = StretchNode(background.transform, "Fill");
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = RoundedSmallSprite;
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = Mathf.Clamp01(value);
            fill.color = fillColor;
            fill.raycastTarget = false;
            return fill;
        }

        public static Image TopLeftBar(Transform parent, string name, float x, float y, float w, float h, float value, Color backgroundColor, Color fillColor)
        {
            return Bar(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h), value, backgroundColor, fillColor);
        }

        public static void Clear(Transform container)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }

        private static Sprite MakeRoundedSprite(int size, int radius, string spriteName)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = spriteName;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = Mathf.Max(radius - px, px - (size - radius), 0f);
                    float dy = Mathf.Max(radius - py, py - (size - radius), 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            Vector4 border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite MakeCircleSprite(int size, string spriteName)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = spriteName;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            float radius = size * 0.5f - 1f;
            float center = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
