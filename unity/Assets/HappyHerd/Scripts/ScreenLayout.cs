using UnityEngine;

namespace HappyHerd
{
    /// <summary>Where the field and the two panels go for a given window shape.</summary>
    public struct ScreenLayout
    {
        /// <summary>The panels on a phone: as wide as the field, one over it (where she is, her needs) and one under it: the visitor's strip, then the room for the thumbs (the stick and the Oink).</summary>
        public const float PhoneWidth = 520f, NeedsHeight = 108f, StripHeight = 90f, ThumbLeast = 200f, ThumbMost = 300f, Gap = 10f;
        /// <summary>The panels beside the field on a wide screen, and how tall the right one is.</summary>
        public const float PanelWidth = 270f, WidePanelHeight = 372f;
        /// <summary>The line of news outside the field: under it on a phone, under the quest panel on a wide screen.</summary>
        public const float NewsHeight = 28f, NewsGap = 4f, WideNewsHeight = 64f;

        /// <summary>Beside the field of a phone held sideways: the news stands next to the pause button.</summary>
        public const float SideNewsWidth = 206f, SideNewsHeight = 46f;

        public bool portrait;
        /// <summary>The stick and the round Oink are there: always on an upright screen, on a wide one once it is touched.</summary>
        public bool thumbs;
        /// <summary>Interface units for one unit of the panels: they are bigger on a phone held sideways.</summary>
        public float panelScale;
        /// <summary>Screen pixels per interface unit.</summary>
        public float scale;
        /// <summary>Screen size in interface units.</summary>
        public Vector2 size;
        /// <summary>Field and panel rectangles in interface units, from the top-left.</summary>
        public Rect field, first, second, news;

        /// <param name="touch">It is a screen for fingers.</param>
        public static ScreenLayout For(float width, float height, bool touch = false)
        {
            var layout = new ScreenLayout { portrait = height > width, panelScale = 1f };
            layout.thumbs = layout.portrait || touch;
            var reference = layout.portrait ? new Vector2(540, 960) : new Vector2(1280, 720);
            layout.scale = Mathf.Min(width / reference.x, height / reference.y);
            var size = layout.size = new Vector2(width, height) / layout.scale;

            if (layout.portrait)
            {
                float rest = size.y - NeedsHeight - StripHeight - NewsHeight - NewsGap * 2 - Gap * 3;
                float side = Mathf.Min(size.x - Gap * 2, rest - ThumbLeast);
                // What is left over is for the thumbs; on a very tall phone some of it goes to the top.
                float room = Mathf.Min(ThumbMost, rest - side), top = Gap + (rest - side - room) / 2f;
                layout.first = new Rect((size.x - PhoneWidth) / 2f, top, PhoneWidth, NeedsHeight);
                layout.field = new Rect((size.x - side) / 2f, layout.first.yMax + Gap, side, side);
                // Always kept free, so nothing jumps when there is news.
                layout.news = new Rect(layout.field.x, layout.field.yMax + NewsGap, side, NewsHeight);
                layout.second = new Rect(layout.first.x, layout.news.yMax + NewsGap, PhoneWidth, StripHeight + Gap + room);
            }
            else if (touch)
            {
                // The same pieces as large as the sides allow, so that they can be read and hit on a small screen.
                float side = Mathf.Min(size.y - Gap * 2, size.x - (300f + Gap * 2) * 2);
                float across = Mathf.Min(360f, (size.x - side) / 2f - Gap * 2);
                float k = layout.panelScale = across / PanelWidth;
                layout.field = new Rect((size.x - side) / 2f, (size.y - side) / 2f, side, side);
                layout.first = new Rect(layout.field.x - across - Gap, layout.field.y, across, side);
                layout.second = new Rect(layout.field.xMax + Gap, layout.field.y, across, side);
                layout.news = new Rect(layout.second.x, layout.second.y, SideNewsWidth * k, SideNewsHeight * k);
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
