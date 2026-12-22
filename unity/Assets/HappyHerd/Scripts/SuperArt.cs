using UnityEngine;

namespace HappyHerd
{
    /// <summary>The freed-pig friends, and what makes the sow a super pig: a cape and a golden aura.</summary>
    public static class SuperArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static readonly Color Ink = PlaceholderArt.Ink;

        /// <summary>A friend's coat: her breed's colour (never the sow's pink).</summary>
        public static Color CoatColor(string name) => PigCoats.Of(name).coat;

        /// <summary>Her coat in three shades (lit, mid, shadow) for the painted pig.</summary>
        static string[] Shades(string name)
        {
            var coat = CoatColor(name);
            string Hex(float k) => "#" + ColorUtility.ToHtmlStringRGB(new Color(coat.r * k, coat.g * k, coat.b * k));
            return new[] { Hex(1f), Hex(0.88f), Hex(0.76f) };
        }

        /// <summary>A freed pig, painted (when her drawn picture is missing): her breed's coat, no trimmings.</summary>
        public static Sprite FriendPig(float r, float ppu, string name, Color accent)
        {
            var p = new Painter(new Rect(-26, -26, 52, 52));
            p.Place(0, 0, r / 40f);
            PlaceholderArt.PigShapes(p, golden: false, small: false, worried: false, line: 3f, coat: Shades(name));
            return p.ToSprite(ppu);
        }

        /// <summary>The super pig's red cape, seen flaring out behind her.</summary>
        public static Sprite Cape(float r, float ppu)
        {
            var p = new Painter(new Rect(-34, -20, 68, 60));
            p.Place(0, 0, r / 40f);
            p.Outlined(Ink, 3f, () =>
                p.Polygon(C("#E03A3E"), new Vector2(-18, -20), new Vector2(18, -20), new Vector2(48, 30), new Vector2(30, 52),
                    new Vector2(12, 42), new Vector2(0, 54), new Vector2(-12, 42), new Vector2(-30, 52), new Vector2(-48, 30)));
            p.Polygon(C("#F26A6D"), new Vector2(-10, -14), new Vector2(0, -16), new Vector2(-14, 44), new Vector2(-30, 40));
            p.Stroke(C("#FFD166"), 3f, new Vector2(-46, 30), new Vector2(-30, 50), new Vector2(-12, 40), new Vector2(0, 52), new Vector2(12, 40), new Vector2(30, 50), new Vector2(46, 30));
            return p.ToSprite(ppu);
        }

        /// <summary>A golden glow with rays, drawn behind her.</summary>
        public static Sprite Aura(float ppu)
        {
            var p = new Painter(new Rect(-44, -44, 88, 88));
            for (int i = 0; i < 6; i++) p.Circle(0, 0, 36 - i * 4.5f, C("#FFD166", 0.11f));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f, w = 0.11f;
                p.Triangle(Vector2.zero,
                    new Vector2(Mathf.Cos(a - w), Mathf.Sin(a - w)) * 42f,
                    new Vector2(Mathf.Cos(a + w), Mathf.Sin(a + w)) * 42f, C("#FFE08A", 0.5f));
            }
            return p.ToSprite(ppu);
        }
    }
}
