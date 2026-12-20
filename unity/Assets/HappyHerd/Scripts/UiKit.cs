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
        public static readonly Color Ink = Painter.Hex("#3B231B");
        public static readonly Color Dim = Painter.Hex("#7A5A48");

        static Font regular, heavy;
        static Sprite card, pill, fill;

        static Font LoadFont(string name)
        {
            var font = Resources.Load<Font>("Fonts/" + name);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // Fredoka comes as one file per weight: Unity can't pick a weight from a variable font.
        static Font Typeface(bool bold) => bold
            ? heavy != null ? heavy : heavy = LoadFont("Fredoka-Bold")
            : regular != null ? regular : regular = LoadFont("Fredoka-Medium");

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

        public static Button Button(Transform parent, float x, float y, float w, float h, string text,
            Color fill, Color textColor, Action onClick, int size = 16)
        {
            var image = Box(parent, x, y, w, h, fill);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            Label(image.transform, 0, 0, w, h, text, size, textColor, TextAnchor.MiddleCenter, bold: true);
            return button;
        }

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
