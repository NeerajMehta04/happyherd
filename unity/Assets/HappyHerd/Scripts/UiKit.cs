using System;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>Small helpers for building the interface in code. Positions are from the parent's top-left.</summary>
    public static class UiKit
    {
        // Storybook cartoon: warm paper, cream cards, dark brown outlines.
        public static readonly Color Paper = Painter.Hex("#F4E6CC");
        public static readonly Color Panel = Painter.Hex("#FFFAF0");
        public static readonly Color Accent = Painter.Hex("#C2410C");
        public static readonly Color OnAccent = Color.white;
        /// <summary>The button to press next, and the one that is chosen.</summary>
        public static readonly Color Go = Painter.Hex("#FF9A2E");
        /// <summary>A golden button: now!</summary>
        public static readonly Color Golden = Painter.Hex("#FFE14A");
        public static readonly Color Ink = Painter.Hex("#3B231B");
        public static readonly Color Dim = Painter.Hex("#7A5A48");

        static Font regular, heavy, big;
        static Sprite card, pill, fill, warm, soft, board, tray, track, fluid, plate, straw, glow, shadow, disc, discFill;

        /// <summary>How deep the lower edge of a button and of a board is.</summary>
        public const float ButtonLip = 5f, BoardLip = 6f;

        static Font LoadFont(string name)
        {
            var font = Resources.Load<Font>("Fonts/" + name);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // Fredoka comes as one file per weight: Unity can't pick a weight from a variable font.
        static Font Typeface(bool bold) => bold
            ? heavy != null ? heavy : heavy = LoadFont("Fredoka-Bold")
            : regular != null ? regular : regular = LoadFont("Fredoka-Medium");

        /// <summary>The chunky face of titles, names, buttons and the words that pop up; Fredoka stays for reading.</summary>
        static Font Big => big != null ? big : big = LoadFont("LilitaOne-Regular");

        /// <summary>A card with a chunky outline, a small outlined capsule, or a capsule with none.</summary>
        public enum Shape { Card, Pill, Fill, Plain }

        static Sprite SpriteFor(Shape shape) => shape switch
        {
            Shape.Card => card != null ? card : card = Rounded(12f, 2.5f),
            Shape.Pill => pill != null ? pill : pill = Rounded(7f, 2f),
            Shape.Fill => fill != null ? fill : fill = Rounded(5f, 0f),
            _ => null,
        };

        /// <summary>
        /// A white rounded square with a dark border that stretches without distorting its corners.
        /// Tinting it colours the inside; the border stays dark.
        /// </summary>
        static Sprite Rounded(float radius, float border)
        {
            float side = radius * 2f + 2f;
            var p = new Painter(new Rect(0, 0, side, side));
            if (border > 0f) p.RoundRect(0, 0, side, side, radius, Painter.Hex("#4A2A20"));
            p.RoundRect(border, border, side - border * 2f, side - border * 2f, radius - border, Color.white);
            var painted = p.ToSprite(1f);
            // The painter draws 3 texture pixels per unit.
            float slice = radius * 3f;
            return Sprite.Create(painted.texture, painted.rect, new Vector2(0.5f, 0.5f), 300f, 0,
                SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        /// <summary>A button in a colour of its own: the light runs from the tint to a warmer, deeper one.</summary>
        public static Sprite Warm => warm != null ? warm : warm = Slab(12f, 2.5f, ButtonLip, t => Color.Lerp(Color.white, new Color(0.97f, 0.70f, 0.50f), t), new Color(0.70f, 0.45f, 0.42f));
        /// <summary>A quiet cream button.</summary>
        static Sprite Soft => soft != null ? soft : soft = Slab(12f, 2.5f, ButtonLip, t => Color.Lerp(Color.white, new Color(0.97f, 0.91f, 0.80f), t), Painter.Hex("#CEAA78"));
        /// <summary>A cream card with a thick lower edge.</summary>
        public static Sprite Tray => tray != null ? tray : tray = Slab(14f, 3f, BoardLip, t => Color.Lerp(Painter.Hex("#FFFDF4"), Painter.Hex("#F8E8C8"), t), Painter.Hex("#CEAA78"));
        /// <summary>A plain rounded shape, a little rounder than a tray, for a bright outline behind one; tint it.</summary>
        public static Sprite Halo => halo != null ? halo : halo = Rounded(18f, 0f);
        static Sprite halo;
        /// <summary>The dark hollow a meter's colour lies in.</summary>
        public static Sprite Track => track != null ? track : track = Slab(12f, 3f, 0f, t => Color.Lerp(Painter.Hex("#54321F"), Painter.Hex("#7B5138"), t), Color.white, 0f);
        /// <summary>The colour in a meter, with a light along its top; tint it.</summary>
        public static Sprite Fluid => fluid != null ? fluid : fluid = Slab(6f, 0f, 3f, t => Color.Lerp(Color.white, new Color(0.92f, 0.90f, 0.90f), t), new Color(0.72f, 0.68f, 0.70f), 1f);
        /// <summary>The brown plate of a counter.</summary>
        public static Sprite Plate => plate != null ? plate : plate = Slab(12f, 2.5f, 4f, t => Color.Lerp(Painter.Hex("#9C6B49"), Painter.Hex("#83543A"), t), Painter.Hex("#5F3A27"), 0.25f);
        /// <summary>A wooden board for a name.</summary>
        public static Sprite Board => board != null ? board : board = Slab(8f, 3f, BoardLip, t =>
            Color.Lerp(Painter.Hex("#D6965C"), Painter.Hex("#B06E3E"), t) * (Mathf.Abs(t - 0.22f) < 0.025f || Mathf.Abs(t - 0.84f) < 0.025f ? new Color(0.84f, 0.80f, 0.76f) : Color.white),
            Painter.Hex("#744226"));
        /// <summary>A round button (its outline, its thick lower edge and an empty face), and the colour that fills it; tint them. Drawn whole, <see cref="DiscTall"/> times as high as wide.</summary>
        public static Sprite Disc => disc != null ? disc : disc = Slab(DiscRadius, DiscEdge, DiscLip, t => Color.Lerp(Color.white, new Color(0.93f, 0.88f, 0.86f), t), new Color(0.70f, 0.45f, 0.42f), 0f);
        public static Sprite DiscFill => discFill != null ? discFill : discFill = Slab(DiscRadius, 0f, 0f, t => Color.Lerp(Color.white, new Color(0.97f, 0.70f, 0.50f), t), Color.white, 0.4f);
        const float DiscRadius = 56f, DiscEdge = 2.8f, DiscLip = 6f, DiscWide = DiscRadius * 2f + 2f;
        public const float DiscTall = (DiscWide + DiscLip) / DiscWide, DiscInset = DiscEdge / DiscWide;
        /// <summary>One straw, for the ones that fly about; tint it.</summary>
        public static Sprite Straw => straw != null ? straw : straw = Slab(2.6f, 1.2f, 0f, t => Color.white, Color.white);
        /// <summary>White light, brightest in its middle.</summary>
        public static Sprite Glow => glow != null ? glow : glow = Round(d => new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, 1f - d)));
        /// <summary>The soft shade under something that stands on the ground.</summary>
        public static Sprite Shadow => shadow != null ? shadow : shadow = Round(d => new Color(0.23f, 0.15f, 0.08f, 0.34f * Mathf.SmoothStep(0f, 1f, (1f - d) / 0.45f)));

        static Sprite Round(Func<float, Color> colour)
        {
            const int side = 96;
            var pixels = new Color[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                    pixels[y * side + x] = colour(Mathf.Clamp01(new Vector2((x + 0.5f) / side * 2f - 1f, (y + 0.5f) / side * 2f - 1f).magnitude));
            return Sprite.Create(Paint(side, side, pixels), new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
        }

        static Texture2D Paint(int w, int h, Color[] pixels)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>
        /// A rounded slab with a dark outline, a face that runs from light to deep (0 at its top to 1), a thin light rim
        /// along its top and a thick lower edge. It stretches without distorting its corners.
        /// </summary>
        static Sprite Slab(float radius, float border, float lip, Func<float, Color> face, Color lipColour, float rim = 0.55f)
        {
            const float scale = 3f;   // texture pixels per unit
            float w = radius * 2f + 2f, h = w + lip;
            int across = Mathf.RoundToInt(w * scale), down = Mathf.RoundToInt(h * scale);
            Color ink = Painter.Hex("#4A2A20");
            var pixels = new Color[across * down];
            // How far inside a rounded box a point is.
            float In(float x, float y, float left, float top, float right, float bottom, float r)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (left + right) / 2f) - ((right - left) / 2f - r));
                float dy = Mathf.Max(0f, Mathf.Abs(y - (top + bottom) / 2f) - ((bottom - top) / 2f - r));
                return r - Mathf.Sqrt(dx * dx + dy * dy);
            }
            float Cover(float inside) => Mathf.Clamp01(inside * scale + 0.5f);
            for (int j = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                {
                    float x = (i + 0.5f) / scale, y = (j + 0.5f) / scale, inner = radius - border;
                    float whole = Cover(In(x, y, 0f, 0f, w, h, radius));
                    var c = Color.Lerp(ink, lipColour, Cover(In(x, y, border, border, w - border, h - border, inner)));
                    float top = In(x, y, border, border, w - border, h - border - lip, inner);
                    var shown = face(Mathf.Clamp01((y - border) / (h - lip - border * 2f)));
                    shown.a = 1f;
                    if (y < h / 2f) shown = Color.Lerp(shown, Color.white, rim * (1f - Cover(top - 1.4f)));
                    c = Color.Lerp(c, shown, Cover(top));
                    c.a = whole;
                    pixels[(down - 1 - j) * across + i] = c;
                }
            float slice = radius * scale;
            return Sprite.Create(Paint(across, down, pixels), new Rect(0, 0, across, down), new Vector2(0.5f, 0.5f), 300f, 0,
                SpriteMeshType.FullRect, new Vector4(slice, slice + lip * scale, slice, slice));
        }

        /// <summary>A picture that stretches: a tray, a board.</summary>
        public static Image Sheet(string name, Transform parent, float x, float y, float w, float h, Sprite sprite)
        {
            var image = Node(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A wooden board with a name on it, turned a little.</summary>
        public static Text Sign(Transform parent, float x, float y, float w, float h, string text, int size, float turned = 0f)
        {
            var sheet = Sheet("Sign", parent, x, y, w, h, Board);
            Centre(sheet.rectTransform).localRotation = Quaternion.Euler(0f, 0f, turned);
            return Word(sheet.transform, 6, 0, w - 12, h - BoardLip, text, size, Look.Cream);
        }

        /// <summary>Lettering on one line; made smaller if it is too long for its place.</summary>
        public static Text Word(Transform parent, float x, float y, float w, float h, string text, int size, Look look, TextAnchor anchor = TextAnchor.MiddleCenter, float tilt = 3f)
        {
            var word = Label(parent, x, y, w, h, text, size, Color.white, anchor);
            word.font = Big;
            word.horizontalOverflow = HorizontalWrapMode.Overflow;
            float room = w - size * 0.2f, wide = word.preferredWidth;
            if (wide > room && room > 0f) word.fontSize = Mathf.Max(8, Mathf.FloorToInt(size * room / wide));
            word.gameObject.AddComponent<Lettering>().Dress(look, tilt);
            return word;
        }

        /// <summary>Other words for lettering, as big as fits its place (at most <paramref name="size"/>), on more lines where there is room for them.</summary>
        public static void Refit(Text word, string text, int size)
        {
            word.text = text;
            var room = word.rectTransform.sizeDelta;
            var settings = word.GetGenerationSettings(new Vector2(room.x, 0f));
            settings.scaleFactor = 1f;
            settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            var measure = word.cachedTextGeneratorForLayout;
            float Wide(string piece) => measure.GetPreferredWidth(piece, settings);
            for (; size > 9; size--)
            {
                settings.fontSize = size;
                float across = room.x - size * 0.2f;
                settings.generationExtents = new Vector2(across, 0f);
                settings.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (Wide(text) <= across) break;
                if (room.y < size * 2.3f) continue;
                bool fits = true;
                foreach (var piece in text.Split(' ')) fits &= Wide(piece) <= across;
                settings.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (fits && measure.GetPreferredHeight(text, settings) <= room.y) break;
            }
            word.fontSize = size;
            word.horizontalOverflow = room.y >= size * 2.3f ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        }

        /// <summary>Turns and grows about its middle from now on, where it is.</summary>
        public static RectTransform Centre(RectTransform node) => Pivot(node, 0.5f, 0.5f);

        public static RectTransform Pivot(RectTransform node, float x, float y)
        {
            var moved = new Vector2(x, y) - node.pivot;
            node.pivot = new Vector2(x, y);
            node.anchoredPosition += Vector2.Scale(moved, node.sizeDelta);
            return node;
        }

        /// <summary>Words too long for their place are written smaller, down to <paramref name="least"/>.</summary>
        public static void Shrink(Text label, int least)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = least;
            label.resizeTextMaxSize = label.fontSize;
            // Only what may not run over is made to fit.
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Takes a piece of the interface away.</summary>
        public static void Drop(GameObject piece)
        {
            piece.transform.SetParent(null, false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(piece);
            else UnityEngine.Object.DestroyImmediate(piece);
        }

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color color, Shape shape = Shape.Card)
        {
            var image = Node("Box", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (shape != Shape.Plain)
            {
                image.sprite = SpriteFor(shape);
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static Text Label(Transform parent, float x, float y, float w, float h, string text, int size,
            Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var label = Node("Text", parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = Typeface(bold);
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>
        /// A chunky button. In a colour its words are lettering; on cream they are plain and dark. The node itself takes
        /// the press and never moves: what is seen is its "Face", which squashes (<see cref="ButtonFeel"/>).
        /// </summary>
        public static Button Button(Transform parent, float x, float y, float w, float h, string text,
            Color fill, Color textColor, Action onClick, int size = 16)
        {
            var root = Node("Button", parent, x, y, w, h);
            var image = Sheet("Face", root, 0, 0, w, h, Soft);
            image.raycastTarget = true;
            Centre(image.rectTransform);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            ButtonFeel.On(root.gameObject, image.rectTransform);
            Word(image.transform, 0, 0, w, h - ButtonLip, text, size + 1, Look.Cream, tilt: 0f);
            Dress(button, fill, textColor);
            return button;
        }

        /// <summary>Gives a button another colour, and its words what suits it.</summary>
        public static void Dress(Button button, Color fill, Color textColor)
        {
            bool quiet = fill == Panel;
            var image = (Image)button.targetGraphic;
            image.sprite = quiet ? Soft : Warm;
            image.color = quiet ? Color.white : fill;
            var word = button.GetComponentInChildren<Text>();
            word.color = quiet ? textColor : Color.white;
            var lettering = word.GetComponent<Lettering>();
            if (lettering != null) lettering.enabled = !quiet;
        }

        public static ButtonFeel Feel(Button button) => button.GetComponent<ButtonFeel>();

        const float Inset = 2f;   // the track's outline

        /// <summary>A track with a coloured fill; set the fill with <see cref="SetBar"/>.</summary>
        public static Image Bar(Transform parent, float x, float y, float w, float h, Color color)
        {
            var track = Box(parent, x, y, w, h, Painter.Hex("#EADFCE"), Shape.Pill);
            return Box(track.transform, Inset, Inset, w - Inset * 2f, h - Inset * 2f, color, Shape.Fill);
        }

        public static void SetBar(Image fill, float fraction)
        {
            var track = (RectTransform)fill.transform.parent;
            fraction = Mathf.Clamp01(fraction);
            fill.enabled = fraction > 0.005f;
            fill.rectTransform.sizeDelta =
                new Vector2((track.sizeDelta.x - Inset * 2f) * fraction, track.sizeDelta.y - Inset * 2f);
        }
    }
}
