using UnityEngine;

namespace HappyHerd
{
    /// <summary>Where the field and the two panels go for a given window shape.</summary>
    public struct ScreenLayout
    {
        /// <summary>The needs panel is shorter than the quest panel: its buttons moved into the menu.</summary>
        public const float PanelWidth = 270f, NeedsHeight = 198f, PanelHeight = 240f, Gap = 10f;

        public bool portrait;
        /// <summary>Screen pixels per interface unit.</summary>
        public float scale;
        /// <summary>Screen size in interface units.</summary>
        public Vector2 size;
        /// <summary>Field and panel rectangles in interface units, from the top-left.</summary>
        public Rect field, first, second;

        public static ScreenLayout For(float width, float height)
        {
            var layout = new ScreenLayout { portrait = height > width };
            var reference = layout.portrait ? new Vector2(540, 960) : new Vector2(1280, 720);
            layout.scale = Mathf.Min(width / reference.x, height / reference.y);
            var size = layout.size = new Vector2(width, height) / layout.scale;

            if (layout.portrait)
            {
                float side = Mathf.Min(size.x - Gap * 2, size.y - NeedsHeight - PanelHeight - Gap * 4);
                float top = (size.y - side - NeedsHeight - PanelHeight - Gap * 2) / 2f;
                layout.first = new Rect((size.x - PanelWidth) / 2f, top, PanelWidth, NeedsHeight);
                layout.field = new Rect((size.x - side) / 2f, layout.first.yMax + Gap, side, side);
                layout.second = new Rect(layout.first.x, layout.field.yMax + Gap, PanelWidth, PanelHeight);
            }
            else
            {
                float side = Mathf.Min(size.y - Gap * 2, size.x - (PanelWidth + Gap * 2) * 2);
                layout.field = new Rect((size.x - side) / 2f, (size.y - side) / 2f, side, side);
                layout.first = new Rect(layout.field.x - PanelWidth - Gap, layout.field.y, PanelWidth, side);
                layout.second = new Rect(layout.field.xMax + Gap, layout.field.y, PanelWidth, side);
            }
            return layout;
        }
    }
}
