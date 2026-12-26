using UnityEngine;

namespace HappyHerd
{
    /// <summary>Where the field and the two panels go for a given window shape.</summary>
    public struct ScreenLayout
    {
        /// <summary>The panels on a phone: as wide as the field, one over it (where she is, her needs) and one under it (the visitor, the Oink).</summary>
        public const float PhoneWidth = 520f, NeedsHeight = 108f, PanelHeight = 182f, Gap = 10f;
        /// <summary>The panels beside the field on a wide screen, and how tall the right one is.</summary>
        public const float PanelWidth = 270f, WidePanelHeight = 372f;
        /// <summary>The line of news outside the field: under it on a phone, under the quest panel on a wide screen.</summary>
        public const float NewsHeight = 28f, NewsGap = 4f, WideNewsHeight = 64f;

        public bool portrait;
        /// <summary>Screen pixels per interface unit.</summary>
        public float scale;
        /// <summary>Screen size in interface units.</summary>
        public Vector2 size;
        /// <summary>Field and panel rectangles in interface units, from the top-left.</summary>
        public Rect field, first, second, news;

        public static ScreenLayout For(float width, float height)
        {
            var layout = new ScreenLayout { portrait = height > width };
            var reference = layout.portrait ? new Vector2(540, 960) : new Vector2(1280, 720);
            layout.scale = Mathf.Min(width / reference.x, height / reference.y);
            var size = layout.size = new Vector2(width, height) / layout.scale;

            if (layout.portrait)
            {
                float side = Mathf.Min(size.x - Gap * 2, size.y - NeedsHeight - PanelHeight - NewsHeight - NewsGap * 2 - Gap * 3);
                float top = (size.y - side - NeedsHeight - PanelHeight - NewsHeight - NewsGap * 2 - Gap) / 2f;
                layout.first = new Rect((size.x - PhoneWidth) / 2f, top, PhoneWidth, NeedsHeight);
                layout.field = new Rect((size.x - side) / 2f, layout.first.yMax + Gap, side, side);
                // Always kept free, so nothing jumps when there is news.
                layout.news = new Rect(layout.field.x, layout.field.yMax + NewsGap, side, NewsHeight);
                layout.second = new Rect(layout.first.x, layout.news.yMax + NewsGap, PhoneWidth, PanelHeight);
            }
            else
            {
                float side = Mathf.Min(size.y - Gap * 2, size.x - (PanelWidth + Gap * 2) * 2);
                layout.field = new Rect((size.x - side) / 2f, (size.y - side) / 2f, side, side);
                layout.first = new Rect(layout.field.x - PanelWidth - Gap, layout.field.y, PanelWidth, side);
                layout.second = new Rect(layout.field.xMax + Gap, layout.field.y, PanelWidth, WidePanelHeight);
                layout.news = new Rect(layout.second.x, layout.second.yMax + Gap, PanelWidth, WideNewsHeight);
            }
            return layout;
        }
    }
}
