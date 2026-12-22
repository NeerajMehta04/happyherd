using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Forest's own pieces, painted in the storybook style until there are drawn ones: the hunter up in his
    /// tree stand in blaze orange, the jay that scolds near him, the deer, the corn and the marks of his aim.
    /// </summary>
    public static class ForestArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Color Ink => PlaceholderArt.Ink;

        static void Edge(Painter p, Action draw, float line = 2.2f) => p.Outlined(Ink, line, draw);

        /// <summary>
        /// The hunter sitting up in his stand, rifle across his knees or at his shoulder (pointing right), centred
        /// on the platform. Blaze orange, as real hunters wear, so he is easy to spot once you look.
        /// </summary>
        public static Sprite StandHunter(bool aiming, float ppu)
        {
            var p = new Painter(new Rect(-26, -34, 56, 48));
            var skin = C("#E8AE86");
            var orange = C("#F26B1D");
            var camo = C("#5E6B3A");
            // Legs dangling over the edge.
            Edge(p, () =>
            {
                p.RoundRect(-10, 2, 8, 12, 3, camo);
                p.RoundRect(2, 2, 8, 12, 3, camo);
            });
            // Body: an orange vest over camouflage.
            Edge(p, () => p.RoundRect(-13, -14, 26, 20, 9, camo));
            Edge(p, () => p.Polygon(orange, V(-11, -12), V(11, -12), V(10, 5), V(-10, 5)));
            p.Line(0, -12, 0, 5, 1.2f, C("#B44A10"));
            // The rifle: across his knees, or raised to his shoulder.
            Edge(p, () =>
            {
                if (aiming)
                {
                    p.Line(4, -12, 28, -15, 3.2f, C("#3B3B3B"));
                    p.RoundRect(-2, -14, 11, 5, 2, C("#7A4A26"));
                }
                else
                {
                    p.Line(-16, 0, 20, -4, 3.2f, C("#3B3B3B"));
                    p.RoundRect(-18, -3, 12, 5, 2, C("#7A4A26"));
                }
            }, 1.6f);
            // Hands on the rifle.
            Edge(p, () =>
            {
                if (aiming) { p.Circle(8, -11, 3.4f, skin); p.Circle(17, -13, 3.4f, skin); }
                else { p.Circle(-6, -1, 3.4f, skin); p.Circle(9, -3, 3.4f, skin); }
            }, 1.6f);
            // Head, with an orange cap pulled low.
            Edge(p, () => p.Circle(0, -22, 9, skin));
            Edge(p, () => p.Polygon(orange, Painter.Curve(V(-10, -24), V(-10, -34), V(0, -34), V(10, -34), V(10, -24))));
            p.RoundRect(aiming ? 2 : -3, -26, 13, 3.5f, 1.5f, C("#D45810"));
            if (aiming)
            {
                p.Line(3, -21, 8, -21, 1.8f, Ink);   // one eye shut along the sights
                p.Circle(-4, -21, 1.6f, Ink);
            }
            else
            {
                p.Circle(-3.5f, -21, 1.6f, Ink);
                p.Circle(3.5f, -21, 1.6f, Ink);
            }
            p.Line(-3, -16, 3, -16, 1.2f, Ink);
            return p.ToSprite(ppu);
        }

        /// <summary>A jay: blue wings with black bars, a pale crest and a black whisker; beak open when it scolds.</summary>
        public static Sprite Jay(bool calling, float ppu)
        {
            var p = new Painter(new Rect(-12, -11, 24, 20));
            var body = C("#C8A58A");
            Edge(p, () =>
            {
                p.Polygon(C("#2B2B2B"), V(-6, 1), V(-12, -1), V(-12, 4), V(-6, 4));   // tail
                p.Ellipse(0, 1, 7.5f, 5.5f, body);
                p.Circle(5, -4, 4.5f, body);
                p.Polygon(C("#E9E2D6"), V(3, -8), V(6, -11), V(7, -7));               // crest
            }, 1.4f);
            Edge(p, () => p.Ellipse(-1, 1.5f, 5f, 3.2f, C("#3E7CC9")), 1.2f);          // the blue wing
            p.Line(-4, 0.5f, -4, 3f, 1f, Ink);
            p.Line(-1.5f, 0.5f, -1.5f, 3f, 1f, Ink);
            p.Line(1f, 0.5f, 1f, 3f, 1f, Ink);
            p.Circle(6, -4.5f, 1.1f, Ink);
            p.Line(5, -2.5f, 7.5f, -1, 1f, Ink);
            if (calling)
            {
                p.Triangle(V(8.5f, -5), V(12, -6.5f), V(9, -3.6f), C("#2B2B2B"));
                p.Triangle(V(8.5f, -3.4f), V(12, -1.6f), V(9, -2.6f), C("#2B2B2B"));
            }
            else p.Triangle(V(8.5f, -5), V(12, -4), V(8.5f, -3), C("#2B2B2B"));
            p.Line(-1, 6, -2, 8.5f, 1f, Ink);
            p.Line(2, 6, 2, 8.5f, 1f, Ink);
            return p.ToSprite(ppu);
        }

        /// <summary>The jay's scolding: a little shout bubble.</summary>
        public static Sprite Scold(float ppu)
        {
            var p = new Painter(new Rect(-8, -9, 16, 16));
            Edge(p, () => p.Circle(0, -1, 6.5f, C("#FFFDF5")), 1.3f);
            p.RoundRect(-1.2f, -5.5f, 2.4f, 5.5f, 1.2f, C("#D8261C"));
            p.Circle(0, 2.6f, 1.4f, C("#D8261C"));
            return p.ToSprite(ppu);
        }

        /// <summary>A doe, side on, facing right: grazing with her head down, or alert with her white tail up.</summary>
        public static Sprite Deer(bool alert, float ppu)
        {
            var p = new Painter(new Rect(-24, -30, 50, 46));
            var coat = C("#B07A45");
            var dark = C("#8A5A30");
            Edge(p, () =>
            {
                foreach (float x in new[] { -13f, -8f, 8f, 13f })
                    p.RoundRect(x - 1.8f, 0, 3.6f, 13, 1.6f, x < 0 ? dark : coat);
                p.Ellipse(0, -2, 16, 8.5f, coat);
                if (alert)
                {
                    p.Polygon(coat, V(8, -6), V(13, -22), V(18, -21), V(16, -4));   // neck up
                    p.Ellipse(18, -23, 6, 4.2f, coat, -0.3f);
                    p.Ellipse(14, -29, 2, 4, coat, -0.4f);                          // ears
                    p.Ellipse(19, -29, 2, 4, coat, 0.3f);
                    p.Polygon(C("#FFFFFF"), V(-15, -6), V(-21, -15), V(-17, -16), V(-12, -7));   // the white tail flag
                }
                else
                {
                    p.Polygon(coat, V(8, -6), V(20, 4), V(23, 0), V(14, -9));      // neck down to the grass
                    p.Ellipse(22, 4, 5.5f, 4f, coat, 0.6f);
                    p.Ellipse(18, -2, 1.8f, 3.6f, coat, -0.6f);
                    p.Polygon(coat, V(-15, -6), V(-19, -2), V(-15, -1));
                }
            }, 1.8f);
            p.Ellipse(-2, 1, 10, 3.5f, C("#E8D2B4", 0.85f));   // pale belly
            foreach (var spot in new[] { V(-6, -6), V(0, -7), V(5, -5), V(-3, -3) }) p.Circle(spot.x, spot.y, 1.2f, C("#F4E6CF"));
            if (alert)
            {
                p.Circle(19.5f, -24, 1.3f, Ink);
                p.Circle(23.5f, -22, 1.2f, Ink);
            }
            else
            {
                p.Circle(23, 3, 1.1f, Ink);
                p.Circle(25.5f, 6, 1.1f, Ink);
            }
            return p.ToSprite(ppu);
        }

        /// <summary>A cob of corn in its green husk, food in the Forest (the hunters' bait).</summary>
        public static Sprite Corn(float r, float ppu)
        {
            var p = new Painter(new Rect(-r - 4, -r - 4, r * 2 + 8, r * 2 + 8));
            float s = r / 9f;
            Edge(p, () =>
            {
                p.Ellipse(-4 * s, 3 * s, 3.5f * s, 8 * s, C("#5FA845"), -0.5f);
                p.Ellipse(4 * s, 3 * s, 3.5f * s, 8 * s, C("#4E9B3A"), 0.5f);
                p.Ellipse(0, -1 * s, 4.6f * s, 8.5f * s, C("#F2C230"));
            }, 1.8f);
            for (int row = 0; row < 5; row++)
                for (int col = -1; col <= 1; col++)
                    p.Circle(col * 2.6f * s, (-7 + row * 3.2f) * s, 1.1f * s, C("#FFE27A"));
            return p.ToSprite(ppu);
        }

        /// <summary>One dot of the red line that fills as he aims.</summary>
        public static Sprite AimDot(float ppu)
        {
            var p = new Painter(new Rect(-3, -3, 6, 6));
            p.Circle(0, 0, 2.2f, C("#FFFFFF", 0.9f));
            p.Circle(0, 0, 1.6f, C("#E53935"));
            return p.ToSprite(ppu);
        }

        /// <summary>The ring that closes in on her while he aims.</summary>
        public static Sprite Crosshair(float ppu)
        {
            var p = new Painter(new Rect(-20, -20, 40, 40));
            var red = C("#E53935");
            p.Arc(0, 0, 15, 4.2f, 0f, Mathf.PI * 2f, C("#FFFFFF", 0.7f));
            p.Arc(0, 0, 15, 2.4f, 0f, Mathf.PI * 2f, red);
            foreach (var d in new[] { V(1, 0), V(-1, 0), V(0, 1), V(0, -1) })
                p.Line(d.x * 10, d.y * 10, d.x * 19, d.y * 19, 2.4f, red);
            return p.ToSprite(ppu);
        }

        /// <summary>A tree stand seen from above: a trunk, a plank platform with a rail, and a ladder down.</summary>
        public static void Stand(Painter p, float x, float y, float c)
        {
            p.Ellipse(x + 3f, y + c * 0.45f, c * 0.6f, c * 0.3f, C("#1E140C", 0.3f));
            // The ladder down from the platform.
            p.Outlined(Ink, 1.6f, () =>
            {
                p.Rectangle(x - 6f, y + 4f, 2.5f, c * 0.75f, C("#8B5A2B"));
                p.Rectangle(x + 3.5f, y + 4f, 2.5f, c * 0.75f, C("#8B5A2B"));
            });
            for (float ry = y + 8f; ry < y + c * 0.75f + 4f; ry += 4.5f) p.Line(x - 4f, ry, x + 4f, ry, 1.6f, C("#6A4220"));
            // The platform, planks and a rail.
            p.Outlined(Ink, 2.2f, () => p.RoundRect(x - c * 0.55f, y - c * 0.5f, c * 1.1f, c * 0.7f, 3f, C("#A8743F")));
            for (int i = 1; i < 4; i++) p.Line(x - c * 0.55f + i * c * 0.275f, y - c * 0.48f, x - c * 0.55f + i * c * 0.275f, y + c * 0.18f, 1f, C("#6A4220", 0.7f));
            p.Line(x - c * 0.55f, y - c * 0.52f, x + c * 0.55f, y - c * 0.52f, 2.4f, C("#5A3418"));
        }

        /// <summary>The corn put out under a stand: kernels scattered on the ground.</summary>
        public static void CornPile(Painter p, float x, float y, float c, System.Random random)
        {
            p.Ellipse(x, y + 2f, c * 0.55f, c * 0.32f, C("#8A6A40", 0.45f));
            for (int i = 0; i < 26; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f, d = (float)random.NextDouble() * c * 0.5f;
                p.Circle(x + Mathf.Cos(a) * d, y + 2f + Mathf.Sin(a) * d * 0.6f, 1.4f, C(i % 3 == 0 ? "#E0A820" : "#F2C230"));
            }
        }
    }
}
