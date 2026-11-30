using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Creates placeholder uGUI elements in code (rounded panels, texts, buttons).</summary>
    public sealed class UiFactory
    {
        private const int CornerRadius = 16;

        /// <summary>Creates the factory and generates its placeholder sprites.</summary>
        public UiFactory()
        {
            RoundedSprite = CreateRoundedSprite(64, CornerRadius, true, "PH_Rounded");
            CircleSprite = CreateRoundedSprite(64, 32, false, "PH_Circle");
        }

        /// <summary>White 9-sliced rounded rectangle.</summary>
        public Sprite RoundedSprite { get; }

        /// <summary>White circle.</summary>
        public Sprite CircleSprite { get; }

        /// <summary>Creates an empty RectTransform under <paramref name="parent"/>.</summary>
        public RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Creates an image. Raycasts are off unless enabled by the caller.</summary>
        public Image CreateImage(string name, Transform parent, Color color, bool rounded = true)
        {
            var img = CreateRect(name, parent).gameObject.AddComponent<Image>();
            if (rounded)
            {
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Creates a TextMeshPro label with word wrapping and no raycasts.</summary>
        public TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var t = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>Creates a rounded button with a centred bold label.</summary>
        public Button CreateButton(string name, Transform parent, string label, Color background, Color textColor,
            float fontSize, UnityAction onClick)
        {
            var img = CreateImage(name, parent, background);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            if (onClick != null) button.onClick.AddListener(onClick);

            var text = CreateText("Label", img.transform, label, fontSize, textColor, TextAlignmentOptions.Center,
                FontStyles.Bold);
            Stretch(text.rectTransform, 12f, 12f, 6f, 6f);
            return button;
        }

        /// <summary>Creates a full-screen dimmed overlay that blocks clicks behind it.</summary>
        public RectTransform CreateOverlay(string name, Transform parent, Color dim)
        {
            var img = CreateImage(name, parent, dim, false);
            img.raycastTarget = true;
            Stretch(img.rectTransform);
            return img.rectTransform;
        }

        /// <summary>Creates a centred rounded panel with a vertical layout.</summary>
        public RectTransform CreatePanel(string name, Transform parent, Vector2 size, Color color, int padding = 48,
            float spacing = 24f)
        {
            var img = CreateImage(name, parent, color);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var layout = img.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Creates a horizontal row (for button groups) of fixed height.</summary>
        public RectTransform CreateRow(string name, Transform parent, float height, float spacing = 30f)
        {
            var rt = CreateRect(name, parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            SetLayout(rt, -1f, height);
            return rt;
        }

        /// <summary>Adds or updates a LayoutElement. Negative values are left unset.</summary>
        public static LayoutElement SetLayout(Component target, float preferredWidth, float preferredHeight)
        {
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f) element.preferredWidth = preferredWidth;
            if (preferredHeight >= 0f) element.preferredHeight = preferredHeight;
            return element;
        }

        /// <summary>Stretches <paramref name="rt"/> over its parent with optional insets.</summary>
        public static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f,
            float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Places <paramref name="rt"/> at a single anchor point with a fixed size.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Dark or white text colour, whichever reads better on <paramref name="background"/>.</summary>
        public static Color ReadableTextOn(Color background)
        {
            float luminance = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return luminance > 0.6f ? new Color(0.12f, 0.12f, 0.12f) : Color.white;
        }

        private static Sprite CreateRoundedSprite(int size, int radius, bool sliced, string name)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = Math.Max(0f, Math.Max(radius - px, px - (size - radius)));
                    float dy = Math.Max(0f, Math.Max(radius - py, py - (size - radius)));
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance + 0.5f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }
    }
}
