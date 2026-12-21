using UnityEngine;

namespace HappyHerd
{
    /// <summary>The freed-pig friends, and what makes the sow a super pig: a cape and a golden aura.</summary>
    public static class SuperArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static readonly Color Ink = PlaceholderArt.Ink;

        // Friends never share the sow's pink: cream, ginger or slate coats, so she is never confused with the player.
        static readonly string[][] Coats =
        {
            new[] { "#FFF2D8", "#EBD3A5", "#DDB57E" },
            new[] { "#C98F5B", "#A8703F", "#8A5530" },
            new[] { "#B9BAC9", "#9798AB", "#767790" },
        };

        public static int CoatFor(string name)
        {
            int hash = 0;
            foreach (char c in name) hash = hash * 31 + c;
            return Mathf.Abs(hash) % Coats.Length;
        }

        public static Color CoatColor(string name) => C(Coats[CoatFor(name)][0]);

        /// <summary>A friend's scarf and bow, placed to fit the drawn sow (which faces left).</summary>
        public static Sprite FriendTrim(Color accent, float ppu)
        {
            var p = new Painter(new Rect(-26, -30, 52, 52));
            p.Outlined(Ink, 1.2f, () => p.Polygon(accent, new Vector2(-17, -4), new Vector2(-3, -3), new Vector2(-11, 5)));
            p.Outlined(Ink, 1.2f, () =>
            {
                p.Triangle(new Vector2(6, -25), new Vector2(-3, -29), new Vector2(-3, -20), accent);
                p.Triangle(new Vector2(6, -25), new Vector2(15, -29), new Vector2(15, -20), accent);
                p.Circle(6, -25, 2.8f, Color.Lerp(accent, Color.white, 0.3f));
            });
            return p.ToSprite(ppu);
        }

        /// <summary>A freed pig: her own coat, a scarf and a bow in her colour.</summary>
        public static Sprite FriendPig(float r, float ppu, string name, Color accent)
        {
            var p = new Painter(new Rect(-26, -26, 52, 52));
            p.Place(0, 0, r / 40f);
            PlaceholderArt.PigShapes(p, golden: false, small: false, worried: false, line: 3f, coat: Coats[CoatFor(name)]);
            // scarf under the chin
            p.Outlined(Ink, 3f, () => p.Polygon(accent, new Vector2(-26, 24), new Vector2(26, 24), new Vector2(0, 52)));
            p.Circle(0, 31, 4f, Color.Lerp(accent, Color.white, 0.5f));
            // bow on an ear
            p.Outlined(Ink, 3f, () =>
            {
                p.Triangle(new Vector2(-26, -44), new Vector2(-48, -56), new Vector2(-48, -32), accent);
                p.Triangle(new Vector2(-26, -44), new Vector2(-4, -56), new Vector2(-4, -32), accent);
                p.Circle(-26, -44, 7, Color.Lerp(accent, Color.white, 0.3f));
            });
            return p.ToSprite(ppu);
        }

        /// <summary>A pulsing ring that marks a friend.</summary>
        public static Sprite Ring(Color color, float ppu)
        {
            var p = new Painter(new Rect(-28, -28, 56, 56));
            p.Arc(0, 0, 24, 3f, 0f, Mathf.PI * 2f, new Color(color.r, color.g, color.b, 0.85f));
            p.Arc(0, 0, 24, 6f, 0f, Mathf.PI * 2f, new Color(color.r, color.g, color.b, 0.25f));
            return p.ToSprite(ppu);
        }

        public static Sprite Heart(Color color, float ppu)
        {
            var p = new Painter(new Rect(-8, -8, 16, 16));
            p.Outlined(Ink, 1.4f, () =>
            {
                p.Circle(-3, -2, 3.6f, color);
                p.Circle(3, -2, 3.6f, color);
                p.Triangle(new Vector2(-6.4f, -0.2f), new Vector2(6.4f, -0.2f), new Vector2(0, 6.5f), color);
            });
            p.Circle(-3.8f, -3.2f, 1.1f, new Color(1, 1, 1, 0.8f));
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
