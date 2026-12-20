using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The field, food and pig in a storybook cartoon style: chunky outlines, bright colours.</summary>
    public static class PlaceholderArt
    {
        static readonly Vector2[] Trees =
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
        public static Sprite Field(float size, float ppu)
        {
            var p = new Painter(new Rect(0, 0, size, size));
            float w = size, h = size;
            p.Rectangle(0, 0, w, h, C("#77B550"));
            p.RoundRect(30, 30, w - 60, h - 60, 24, C("#9ED36A"));

            // A fixed seed, so the meadow looks the same every time.
            var random = new System.Random(7);
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var tuft = C("#6FAE47");
            for (int i = 0; i < 120; i++)
            {
                float x = Between(46, w - 52), y = Between(52, h - 44);
                p.Stroke(tuft, 1.4f, V(x, y), V(x + 2, y - 5), V(x + 4, y), V(x + 6.5f, y - 4));
            }
            for (int i = 0; i < 18; i++)
            {
                float x = Between(50, w - 50), y = Between(50, h - 50);
                foreach (var petal in new[] { V(-2.6f, 0), V(2.6f, 0), V(0, -2.6f), V(0, 2.6f) })
                    p.Circle(x + petal.x, y + petal.y, 2.1f, C("#FFF6E0"));
                p.Circle(x, y, 1.7f, C("#F2B632"));
            }

            var rail = C("#A96F3D");
            foreach (var r in new[]
            {
                new Rect(31.5f, 31.5f, w - 63, 5), new Rect(31.5f, h - 36.5f, w - 63, 5),
                new Rect(31.5f, 31.5f, 5, h - 63), new Rect(w - 36.5f, 31.5f, 5, h - 63),
            })
                p.Outlined(Ink, 1.3f, () => p.RoundRect(r.x, r.y, r.width, r.height, 2.5f, rail));

            var post = C("#C48A52");
            for (int i = 0; i <= 7; i++)
            {
                float at = 34 + i / 7f * (w - 68) - 4;
                foreach (var corner in new[] { V(at, 27), V(at, h - 42), V(27, at), V(w - 36, at) })
                    p.Outlined(Ink, 1.3f, () => p.RoundRect(corner.x, corner.y, 9, 15, 3, post));
            }

            foreach (var tree in Trees) Tree(p, tree);
            return p.ToSprite(ppu);
        }

        static void Tree(Painter p, Vector2 at)
        {
            p.Place(at.x, at.y - 3, 0.52f);
            p.Ellipse(4, 30, 32, 9, C("#000000", 0.18f));
            p.Outlined(Ink, 2.6f, () => p.RoundRect(-7, 0, 14, 30, 4, C("#7A4A26")));
            var leaf = C("#4F9D45");
            p.Outlined(Ink, 2.6f, () =>
            {
                p.Circle(-18, -6, 20, leaf);
                p.Circle(18, -6, 20, leaf);
                p.Circle(0, -20, 25, leaf);
            });
            var light = C("#7CC456");
            p.Circle(-8, -28, 13, light);
            p.Circle(14, -10, 8, light);
            p.Place(0, 0, 1);
        }

        public static Sprite Shadow(float rx, float ry, float ppu)
        {
            var p = new Painter(new Rect(-rx - 1, -ry - 1, rx * 2 + 2, ry * 2 + 2));
            p.Ellipse(0, 0, rx, ry, C("#000000", 0.18f));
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
        internal static void PigShapes(Painter p, bool golden, bool small, bool worried, float line)
        {
            var skin = C(golden ? "#FFD166" : "#FFB3CF");
            var shade = C(golden ? "#E8AE38" : "#F593B8");
            var deep = C(golden ? "#F4A800" : "#F4679C");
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
                p.Ellipse(s * 29, 6, 7, 4.5f, C(golden ? "#F4A800" : "#F4679C", 0.55f));
                if (worried) p.Line(s * 24, -22, s * 10, -18, 4, Ink);
            }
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
