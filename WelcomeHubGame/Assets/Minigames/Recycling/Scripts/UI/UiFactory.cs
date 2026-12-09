using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Creates uGUI elements in code (panels, texts, buttons) and the generated sprites of the waste-room look
    /// (§10): wooden slat wall, concrete floor, rubber belt, hazard stripes, star.
    /// </summary>
    public sealed class UiFactory
    {
        private const int CornerRadius = 10;
        private const float ButtonEdge = 8f;

        private readonly TMP_FontAsset _headingFont;
        private readonly TMP_FontAsset _bodyFont;

        /// <summary>Creates the factory and generates its sprites.</summary>
        /// <param name="headingFont">Bold font for headings, signs and buttons; null = TextMesh Pro default.</param>
        /// <param name="bodyFont">Font for body text; null = TextMesh Pro default.</param>
        public UiFactory(Font headingFont = null, Font bodyFont = null)
        {
            _headingFont = CreateFontAsset(headingFont);
            _bodyFont = CreateFontAsset(bodyFont);

            RoundedSprite = CreateRoundedSprite(64, CornerRadius, true, "PH_Rounded");
            CircleSprite = CreateRoundedSprite(64, 32, false, "PH_Circle");
            StarSprite = CreateStarSprite(128, "PH_Star");
            WoodSprite = CreateTile("PH_Wood", 256, 256, WoodPixel);
            ConcreteSprite = CreateTile("PH_Concrete", 128, 128, ConcretePixel);
            BeltSprite = CreateTile("PH_Belt", 64, 64, BeltPixel);
            HazardSprite = CreateTile("PH_Hazard", 32, 32, HazardPixel);
        }

        /// <summary>White 9-sliced rounded rectangle.</summary>
        public Sprite RoundedSprite { get; }

        /// <summary>White circle.</summary>
        public Sprite CircleSprite { get; }

        /// <summary>White five-pointed star.</summary>
        public Sprite StarSprite { get; }

        /// <summary>Tile: vertical wooden slats of a waste shed wall.</summary>
        public Sprite WoodSprite { get; }

        /// <summary>Tile: concrete floor.</summary>
        public Sprite ConcreteSprite { get; }

        /// <summary>Tile: dark rubber conveyor belt with ribs.</summary>
        public Sprite BeltSprite { get; }

        /// <summary>Tile: yellow and black hazard stripes.</summary>
        public Sprite HazardSprite { get; }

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

        /// <summary>Creates an image that repeats <paramref name="tile"/> (one of the tile sprites) over its area.</summary>
        public Image CreateTiled(string name, Transform parent, Sprite tile)
        {
            var img = CreateRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = tile;
            img.type = Image.Type.Tiled;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Creates a TextMeshPro label with word wrapping and no raycasts. Bold text uses the heading font
        /// (a real bold cut) when one is assigned; other text uses the body font.
        /// </summary>
        public TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var t = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            bool bold = (style & FontStyles.Bold) != 0;
            if (bold && _headingFont != null)
            {
                t.font = _headingFont;
                style &= ~FontStyles.Bold;
            }
            else if (!bold && _bodyFont != null)
            {
                t.font = _bodyFont;
            }
            t.fontStyle = style;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>
        /// Creates a chunky button with a centred bold label: a darker edge shows under the face, like a real
        /// push button.
        /// </summary>
        public Button CreateButton(string name, Transform parent, string label, Color background, Color textColor,
            float fontSize, UnityAction onClick)
        {
            var edge = CreateImage(name, parent, Color.Lerp(background, Color.black, 0.4f));
            edge.raycastTarget = true;
            var face = CreateImage("Face", edge.transform, background);
            Stretch(face.rectTransform, 0f, 0f, 0f, ButtonEdge);

            edge.gameObject.AddComponent<PressButton>().Setup(face.rectTransform, ButtonEdge, ButtonEdge - 2f);

            var button = edge.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            if (onClick != null) button.onClick.AddListener(onClick);

            var text = CreateText("Label", face.transform, label, fontSize, textColor, TextAlignmentOptions.Center,
                FontStyles.Bold);
            Stretch(text.rectTransform, 12f, 12f, 4f, 4f);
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
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
            shadow.effectDistance = new Vector2(0f, -10f);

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

        private static TMP_FontAsset CreateFontAsset(Font font)
        {
            if (font == null) return null;
            // Dynamic SDF font asset: glyphs are added to the atlas when first used.
            var asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset != null) asset.name = font.name + " (runtime SDF)";
            return asset;
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static Color32 Shade(float r, float g, float b, float light)
        {
            return new Color32((byte)(Mathf.Clamp01(r * light) * 255f), (byte)(Mathf.Clamp01(g * light) * 255f),
                (byte)(Mathf.Clamp01(b * light) * 255f), 255);
        }

        // Vertical slats, 64 px wide, with a dark gap between boards and fine grain along the board.
        private static Color32 WoodPixel(int x, int y)
        {
            int board = x / 64;
            int lx = x % 64;
            if (lx < 3 || lx > 60) return Shade(0.40f, 0.34f, 0.29f, 0.38f);
            float light = 0.90f + 0.14f * Hash(board, 7);
            light *= 0.95f + 0.07f * Hash(x, 3);
            light *= 0.98f + 0.04f * Hash(x, y / 8);
            if (lx == 3) light *= 1.12f;
            if (lx == 60) light *= 0.85f;
            return Shade(0.40f, 0.34f, 0.29f, light);
        }

        private static Color32 ConcretePixel(int x, int y)
        {
            float light = 0.97f + 0.06f * Hash(x, y);
            if (Hash(x / 2, y / 2 + 91) > 0.975f) light *= 0.90f;
            return Shade(0.64f, 0.64f, 0.62f, light);
        }

        private static Color32 BeltPixel(int x, int y)
        {
            float light = 0.96f + 0.08f * Hash(x, y);
            if (x % 32 < 3) light *= 1.35f;
            return Shade(0.16f, 0.17f, 0.19f, light);
        }

        private static Color32 HazardPixel(int x, int y)
        {
            return (x + y) % 32 < 16 ? new Color32(250, 199, 41, 255) : new Color32(33, 33, 33, 255);
        }

        private static Sprite CreateTile(string name, int width, int height, Func<int, int, Color32> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel(x, y);

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        private static Sprite CreateStarSprite(int size, string name)
        {
            // Ten corners of a five-pointed star, first point up.
            var corners = new Vector2[10];
            float centre = size * 0.5f;
            for (int i = 0; i < corners.Length; i++)
            {
                float radius = (i % 2 == 0 ? 0.48f : 0.20f) * size;
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                corners[i] = new Vector2(centre + Mathf.Cos(angle) * radius, centre + Mathf.Sin(angle) * radius);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            const int Samples = 3;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < Samples; sy++)
                        for (int sx = 0; sx < Samples; sx++)
                            if (InPolygon(corners, x + (sx + 0.5f) / Samples, y + (sy + 0.5f) / Samples))
                                inside++;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(inside * 255 / (Samples * Samples)));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        private static bool InPolygon(Vector2[] polygon, float px, float py)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i];
                var b = polygon[j];
                if ((a.y > py) != (b.y > py) && px < (b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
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
