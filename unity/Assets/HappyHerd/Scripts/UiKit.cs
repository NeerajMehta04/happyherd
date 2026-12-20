using System;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>Small helpers for building the interface in code. Positions are from the parent's top-left.</summary>
    public static class UiKit
    {
        public static readonly Color Panel = Painter.Hex("#2E1D08");
        public static readonly Color Accent = Painter.Hex("#FFD166");
        public static readonly Color Cream = Painter.Hex("#FFF8E7");
        public static readonly Color Dim = Painter.Hex("#C4A87A");
        public static readonly Color Ink = Painter.Hex("#1C1206");

        static Font font;
        static Sprite rounded;

        static Font DefaultFont => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>A white rounded square that stretches without distorting its corners.</summary>
        static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                var p = new Painter(new Rect(0, 0, 24, 24));
                p.RoundRect(0, 0, 24, 24, 8, Color.white);
                var painted = p.ToSprite(1f);
                // The painter draws 3 texture pixels per unit, so the 8px corner is 24 texels.
                return rounded = Sprite.Create(painted.texture, painted.rect, new Vector2(0.5f, 0.5f), 300f, 0,
                    SpriteMeshType.FullRect, new Vector4(25, 25, 25, 25));
            }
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

        public static Image Box(Transform parent, float x, float y, float w, float h, Color color, bool round = true)
        {
            var image = Node("Box", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (round)
            {
                image.sprite = Rounded;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static Text Label(Transform parent, float x, float y, float w, float h, string text, int size,
            Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var label = Node("Text", parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = DefaultFont;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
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

        /// <summary>A track with a coloured fill; set the fill with <see cref="SetBar"/>.</summary>
        public static Image Bar(Transform parent, float x, float y, float w, float h, Color color)
        {
            var track = Box(parent, x, y, w, h, Painter.Hex("#180900"));
            return Box(track.transform, 0, 0, w, h, color);
        }

        public static void SetBar(Image fill, float fraction)
        {
            var track = (RectTransform)fill.transform.parent;
            fraction = Mathf.Clamp01(fraction);
            fill.enabled = fraction > 0.005f;
            fill.rectTransform.sizeDelta = new Vector2(track.sizeDelta.x * fraction, track.sizeDelta.y);
        }
    }
}
