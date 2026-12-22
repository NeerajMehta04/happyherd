using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The field, food and pig in a storybook cartoon style: chunky outlines, bright colours.</summary>
    public static class PlaceholderArt
    {
        /// <summary>Where the Farm's trees stand round the fence (the drawn ones too).</summary>
        public static readonly Vector2[] Trees =
        {
            new(28, 28), new(452, 28), new(28, 452), new(452, 452),
            new(240, 24), new(24, 240), new(456, 240), new(240, 456),
            new(120, 24), new(360, 24), new(24, 120), new(456, 120),
            new(24, 360), new(456, 360), new(120, 456), new(360, 456),
        };

        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        internal static readonly Color Ink = Painter.Hex("#4A2A20");

        /// <summary>Pivot is the field's top-left corner.</summary>
        /// <param name="trees">False when the drawn trees stand on top.</param>
        /// <param name="fence">False when the drawn fence stands on top.</param>
        public static Sprite Field(float size, float ppu, bool winter = false, bool trees = true, bool fence = true)
        {
            var p = new Painter(new Rect(0, 0, size, size));
            float w = size, h = size;
            p.Rectangle(0, 0, w, h, C(winter ? "#A9C0D2" : "#77B550"));
            p.RoundRect(30, 30, w - 60, h - 60, 24, C(winter ? "#EAF3F9" : "#9ED36A"));

            // A fixed seed, so the meadow looks the same every time.
            var random = new System.Random(7);
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var tuft = C(winter ? "#B7CCDB" : "#6FAE47");
            for (int i = 0; i < 120; i++)
            {
                float x = Between(46, w - 52), y = Between(52, h - 44);
                p.Stroke(tuft, 1.4f, V(x, y), V(x + 2, y - 5), V(x + 4, y), V(x + 6.5f, y - 4));
            }
            if (winter)
            {
                // snow drifts and a few glints instead of flowers
                for (int i = 0; i < 26; i++)
                {
                    float x = Between(52, w - 52), y = Between(56, h - 50), sx = Between(9, 18);
                    p.Ellipse(x, y + 2, sx, sx * 0.36f, C("#C3D8E8"));
                    p.Ellipse(x, y, sx, sx * 0.36f, Color.white);
                }
                for (int i = 0; i < 30; i++)
                {
                    float x = Between(48, w - 48), y = Between(52, h - 46);
                    p.Line(x - 2.2f, y, x + 2.2f, y, 1.1f, C("#9CC4E4"));
                    p.Line(x, y - 2.2f, x, y + 2.2f, 1.1f, C("#9CC4E4"));
                }
            }
            else for (int i = 0; i < 18; i++)
            {
                float x = Between(50, w - 50), y = Between(50, h - 50);
                foreach (var petal in new[] { V(-2.6f, 0), V(2.6f, 0), V(0, -2.6f), V(0, 2.6f) })
                    p.Circle(x + petal.x, y + petal.y, 2.1f, C("#FFF6E0"));
                p.Circle(x, y, 1.7f, C("#F2B632"));
            }

            var rail = C("#A96F3D");
            if (fence) foreach (var r in new[]
            {
                new Rect(31.5f, 31.5f, w - 63, 5), new Rect(31.5f, h - 36.5f, w - 63, 5),
                new Rect(31.5f, 31.5f, 5, h - 63), new Rect(w - 36.5f, 31.5f, 5, h - 63),
            })
            {
                p.Outlined(Ink, 1.3f, () => p.RoundRect(r.x, r.y, r.width, r.height, 2.5f, rail));
                if (winter) p.RoundRect(r.x + 1, r.y - 0.4f, r.width - 2, Mathf.Min(3f, r.height), 1.4f, Color.white);
            }

            var post = C("#C48A52");
            for (int i = 0; i <= 7 && fence; i++)
            {
                float at = 34 + i / 7f * (w - 68) - 4;
                foreach (var corner in new[] { V(at, 27), V(at, h - 42), V(27, at), V(w - 36, at) })
                {
                    p.Outlined(Ink, 1.3f, () => p.RoundRect(corner.x, corner.y, 9, 15, 3, post));
                    if (winter) p.Ellipse(corner.x + 4.5f, corner.y + 1f, 5.6f, 3.2f, Color.white);
                }
            }

            if (trees) foreach (var tree in Trees) Tree(p, tree, winter);
            return p.ToSprite(ppu);
        }

        static void Tree(Painter p, Vector2 at, bool winter = false)
        {
            p.Place(at.x, at.y - 3, 0.52f);
            p.Ellipse(4, 30, 32, 9, C("#000000", 0.18f));
            p.Outlined(Ink, 2.6f, () => p.RoundRect(-7, 0, 14, 30, 4, C("#7A4A26")));
            var leaf = C(winter ? "#3B7A58" : "#4F9D45");
            p.Outlined(Ink, 2.6f, () =>
            {
                p.Circle(-18, -6, 20, leaf);
                p.Circle(18, -6, 20, leaf);
                p.Circle(0, -20, 25, leaf);
            });
            var light = C(winter ? "#5DA07A" : "#7CC456");
            p.Circle(-8, -28, 13, light);
            p.Circle(14, -10, 8, light);
            if (winter)
            {
                // snow resting on the branches
                p.Outlined(Ink, 2f, () =>
                {
                    p.Ellipse(0, -42, 19, 8, Color.white);
                    p.Ellipse(-24, -22, 12, 6, Color.white);
                    p.Ellipse(24, -22, 12, 6, Color.white);
                });
            }
            p.Place(0, 0, 1);
        }

        public static Sprite Shadow(float rx, float ry, float ppu, float alpha = 0.18f)
        {
            var p = new Painter(new Rect(-rx - 1, -ry - 1, rx * 2 + 2, ry * 2 + 2));
            p.Ellipse(0, 0, rx, ry, C("#000000", alpha));
            return p.ToSprite(ppu);
        }

        public static Sprite Pig(float r, float ppu, bool golden = false)
        {
            var p = new Painter(new Rect(-24, -24, 48, 48));
            p.Place(0, 0, r / 40f);
            PigShapes(p, golden, small: false, worried: false, line: 3f);
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// A front-facing pig about 42 units in radius. A small one (a piglet) has no legs or tail.
        /// </summary>
        internal static void PigShapes(Painter p, bool golden, bool small, bool worried, float line, string[] coat = null)
        {
            var skin = C(coat != null ? coat[0] : golden ? "#FFD166" : "#FFB3CF");
            var shade = C(coat != null ? coat[1] : golden ? "#E8AE38" : "#F593B8");
            var deep = C(coat != null ? coat[2] : golden ? "#F4A800" : "#F4679C");
            void Edge(Action draw) => p.Outlined(Ink, line, draw);

            if (!small)
            {
                Edge(() => p.RoundRect(-30, 22, 16, 22, 7, shade));
                Edge(() => p.RoundRect(14, 22, 16, 22, 7, shade));
                Edge(() => p.Stroke(shade, 4, Painter.Curve(V(36, 8), V(58, 6), V(50, -8), V(42, -16), V(38, -6))));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Edge(() => p.Triangle(V(s * 12, -24), V(s * 36, -52), V(s * 38, -38), skin));
                Edge(() => p.Triangle(V(s * 12, -24), V(s * 38, -38), V(s * 36, -14), skin));
                p.Triangle(V(s * 20, -30), V(s * 32, -44), V(s * 33, -36), deep);
            }
            Edge(() => p.Ellipse(0, 0, 42, 38, skin));
            p.Polygon(shade, Painter.Curve(V(-34, 14), V(0, 46), V(34, 14), V(28, 36), V(0, 38), V(-28, 36), V(-34, 14)));
            Edge(() => p.Ellipse(0, 10, 19, 14, deep));
            p.Ellipse(-7, 10, 3.5f, 5.5f, Ink);
            p.Ellipse(7, 10, 3.5f, 5.5f, Ink);
            foreach (float s in new[] { -1f, 1f })
            {
                p.Circle(s * 16, -10, 6.5f, Ink);
                p.Circle(s * 16 + 2, -12.5f, 2.4f, Color.white);
                p.Ellipse(s * 29, 6, 7, 4.5f, C(coat != null ? coat[2] : golden ? "#F4A800" : "#F4679C", 0.55f));
                if (worried) p.Line(s * 24, -22, s * 10, -18, 4, Ink);
            }
        }

        /// <summary>A piglet, front-facing and about 17 field pixels across.</summary>
        public static Sprite Piglet(float ppu)
        {
            var p = new Painter(new Rect(-15, -15, 30, 30));
            p.Place(0, 0.5f, 0.25f);
            PigShapes(p, golden: false, small: true, worried: false, line: 4f);
            return p.ToSprite(ppu);
        }

        // The farrowing crate, centred on the sow: her stall, and a smaller pen for the piglets on the right.
        static readonly Rect CrateArea = new Rect(-62, -46, 180, 100);

        // A heated slatted floor: warm plastic slats with dark gaps and a light edge on each.
        static void SlatFloor(Painter p, float x, float y, float w, float h, string baseHex, string hiHex)
        {
            p.Outlined(Ink, 1.4f, () => p.RoundRect(x, y, w, h, 5, C(baseHex)));
            for (float yy = y + 5f; yy < y + h - 6f; yy += 8f)
            {
                p.Line(x + 3, yy + 5.5f, x + w - 3, yy + 5.5f, 2.2f, C("#8A4B16", 0.75f));   // gap
                p.Line(x + 4, yy + 0.8f, x + w - 4, yy + 0.8f, 1.3f, C(hiHex, 0.9f));          // lit edge
            }
        }

        /// <summary>Shadow and orange slatted floors, drawn behind the pigs.</summary>
        public static Sprite CrateFloor(float ppu)
        {
            var p = new Painter(CrateArea);
            p.Ellipse(28, 38, 84, 12, C("#2F4A1E", 0.28f));
            SlatFloor(p, -48, -33, 96, 66, "#F2A23A", "#FFD08A");
            SlatFloor(p, 52, -26, 52, 52, "#F7BC66", "#FFE2B0");
            // a steel feed trough at the back of her stall
            p.Outlined(Ink, 1.2f, () => p.RoundRect(-20, -33, 40, 8, 3, C("#9AA7B0")));
            p.Line(-17, -31, 17, -31, 1.4f, C("#E8EEF2", 0.9f));
            return p.ToSprite(ppu);
        }

        // One galvanised steel bar: dark outline comes from the caller, then a lit left edge and a shaded right edge.
        static void Bar(Painter p, float x1, float y1, float x2, float y2, float w, bool vertical)
        {
            p.Line(x1, y1, x2, y2, w, C("#C9D3D9"));
        }

        static void BarShine(Painter p, float x1, float y1, float x2, float y2, float w, bool vertical)
        {
            float o = w * 0.22f;
            if (vertical)
            {
                p.Line(x1 - o, y1 + 2, x2 - o, y2 - 2, w * 0.28f, C("#FFFFFF", 0.85f));
                p.Line(x1 + o * 1.3f, y1 + 2, x2 + o * 1.3f, y2 - 2, w * 0.22f, C("#7E8C97", 0.6f));
            }
            else
            {
                p.Line(x1 + 2, y1 - o, x2 - 2, y2 - o, w * 0.28f, C("#FFFFFF", 0.85f));
                p.Line(x1 + 2, y1 + o * 1.3f, x2 - 2, y2 + o * 1.3f, w * 0.22f, C("#7E8C97", 0.6f));
            }
        }

        /// <summary>The steel cage and blue front panels, drawn in front of the pig and the piglets.</summary>
        public static Sprite CrateBars(float ppu)
        {
            var p = new Painter(CrateArea);
            const float top = -38f, bottom = 36f, left = -52f, right = 108f, mid = 50f;
            var uprights = new[] { -36f, -22f, 22f, 36f, 66f, 80f, 94f };   // the middle of her stall stays open so her face shows

            // blue panels low along the front, so she lies inside the crate
            foreach (var (x0, x1) in new[] { (left, mid), (mid, right) })
            {
                p.Outlined(Ink, 1.3f, () => p.RoundRect(x0, 25, x1 - x0, 11, 3, C("#2F6BC4")));
                p.Line(x0 + 4, 28, x1 - 4, 28, 1.6f, C("#7FB0F0", 0.9f));
                for (float x = x0 + 9; x < x1 - 4; x += 16) p.Circle(x, 32, 1.1f, C("#17407F"));
            }

            p.Outlined(Ink, 1.4f, () =>
            {
                foreach (float x in uprights) Bar(p, x, top, x, 26, 3.4f, true);
                Bar(p, left, top, right, top, 5f, false);        // top beam of the outer cage
                Bar(p, left, top, left, bottom, 5f, true);
                Bar(p, right, top, right, bottom, 5f, true);
                Bar(p, mid, top, mid, bottom, 5f, true);         // wall between the sow and her piglets
                Bar(p, left, -24, mid, -24, 3f, false);          // a rail across the stall
                Bar(p, mid, -24, right, -24, 3f, false);
            });
            foreach (float x in uprights) BarShine(p, x, top, x, 26, 3.4f, true);
            foreach (float x in new[] { left, right, mid }) BarShine(p, x, top, x, bottom, 5f, true);
            BarShine(p, left, top, right, top, 5f, false);
            // bolts where the rails meet the posts
            foreach (float x in new[] { left, mid, right })
                foreach (float y in new[] { top, -24f })
                    p.Circle(x, y, 1.5f, C("#5D6B76"));
            return p.ToSprite(ppu);
        }

        public static Sprite Apple(float r, float ppu)
        {
            var p = new Painter(new Rect(-16, -22, 32, 36));
            p.Place(0, 0, r / 15f);
            p.Outlined(Ink, 2.5f, () => p.Polygon(C("#E0392D"), Painter.Curve(V(0, -11),
                V(-16, -20), V(-17, -2), V(-17, 15), V(-6, 15), V(0, 12), V(6, 15),
                V(17, 15), V(17, -2), V(16, -20), V(0, -11))));
            p.Stroke(C("#5A3418"), 3.5f, Painter.Curve(V(0, -12), V(1, -19), V(6, -22)));
            p.Outlined(Ink, 2.5f, () => p.Ellipse(11, -18, 8, 4.5f, C("#4F9A2C"), -0.4f));
            p.Ellipse(-8, -4, 3.5f, 5.5f, C("#FFFFFF", 0.45f));
            return p.ToSprite(ppu);
        }

        /// <summary>A sprig of blackberries, food in the Forest.</summary>
        public static Sprite Berries(float r, float ppu)
        {
            var p = new Painter(new Rect(-18, -20, 36, 36));
            p.Place(0, 0, r / 15f);
            p.Outlined(Ink, 2.2f, () => p.Ellipse(-8, -12, 9, 4.5f, C("#4F9A2C"), -0.5f));
            p.Outlined(Ink, 2.2f, () => p.Ellipse(8, -13, 8, 4f, C("#5FAE36"), 0.5f));
            p.Outlined(Ink, 2.2f, () =>
            {
                p.Circle(-7, 1, 7f, C("#5B3FA8"));
                p.Circle(7, 1, 7f, C("#4A2F92"));
                p.Circle(0, 9, 7f, C("#6A4CBC"));
                p.Circle(0, -6, 6.5f, C("#5B3FA8"));
            });
            foreach (var (x, y) in new[] { (-9f, -1f), (5f, -1f), (-2f, 7f), (-2f, -8f) }) p.Circle(x, y, 2f, C("#FFFFFF", 0.55f));
            return p.ToSprite(ppu);
        }

        /// <summary>A red-capped mushroom with white spots, food in the Forest.</summary>
        public static Sprite Mushroom(float r, float ppu)
        {
            var p = new Painter(new Rect(-18, -20, 36, 36));
            p.Place(0, 0, r / 15f);
            p.Outlined(Ink, 2.4f, () => p.RoundRect(-6, -2, 12, 16, 4f, C("#F6ECD8")));
            p.Outlined(Ink, 2.4f, () => p.Polygon(C("#D9443A"), Painter.Curve(V(-17, 0), V(-15, -14), V(0, -19), V(15, -14), V(17, 0), V(0, 2), V(-17, 0))));
            p.Circle(-8, -8, 3f, C("#FFF8EC"));
            p.Circle(4, -12, 3.5f, C("#FFF8EC"));
            p.Circle(10, -4, 2.5f, C("#FFF8EC"));
            return p.ToSprite(ppu);
        }

        public static Sprite Golden(float r, float ppu)
        {
            var p = new Painter(new Rect(-18, -18, 36, 36));
            p.Circle(0, 0, r + 7, C("#FFF3A0", 0.3f));
            p.Outlined(Ink, 1.3f, () => p.Circle(0, 0, r, C("#FFD166")));
            p.Circle(-3, -3, r * 0.3f, C("#FFFFFF", 0.7f));
            var star = new Vector2[10];
            for (int i = 0; i < star.Length; i++)
            {
                float a = i * Mathf.PI / 5f - Mathf.PI / 2f, reach = i % 2 == 0 ? r * 0.62f : r * 0.27f;
                star[i] = V(Mathf.Cos(a), Mathf.Sin(a)) * reach;
            }
            p.Polygon(C("#C97A10"), star);
            return p.ToSprite(ppu);
        }

        public static Sprite Carrot(float r, float ppu)
        {
            var p = new Painter(new Rect(-16, -22, 32, 36));
            p.Place(0, 0, r / 16f);
            var leaf = C("#3F8A24");
            p.Outlined(Ink, 1.5f, () =>
            {
                foreach (float x in new[] { -12f, 0f, 12f })
                    p.Stroke(leaf, 6, Painter.Curve(V(0, -10), V(x / 2f, -20), V(x, -29)));
            });
            p.Outlined(Ink, 2.5f, () => p.Polygon(C("#F58A24"), Painter.Curve(V(-12, -10),
                V(0, -18), V(12, -10), V(7, 6), V(2, 22), V(0, 25), V(-2, 22), V(-7, 6), V(-12, -10))));
            var groove = C("#C96512");
            p.Line(-7, -2, 1, -2, 2.5f, groove);
            p.Line(-2, 8, 5, 8, 2.5f, groove);
            return p.ToSprite(ppu);
        }
    }
}
