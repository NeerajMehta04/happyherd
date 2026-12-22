using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Farmers, butchers, weapons and taken babies, in the storybook cartoon style.</summary>
    public static class HunterArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Color Ink => PlaceholderArt.Ink;

        static Painter Canvas() => new Painter(new Rect(-32, -36, 64, 64));

        static void Edge(Painter p, Action draw) => p.Outlined(Ink, 3f, draw);

        public static Sprite Farmer(float ppu)
        {
            var p = Canvas();
            p.Place(0, 0, 0.36f);
            var skin = C("#E8AE86");
            var denim = C("#4F7AA8");
            Edge(p, () => p.RoundRect(-22, 34, 17, 22, 6, C("#4A3726")));
            Edge(p, () => p.RoundRect(5, 34, 17, 22, 6, C("#4A3726")));
            Edge(p, () => p.Line(40, 40, 52, -62, 7, C("#7A4A26")));
            Edge(p, () =>
            {
                var steel = C("#AEB9C0");
                p.Line(38, -62, 66, -58, 5, steel);
                foreach (float x in new[] { 40f, 52f, 64f }) p.Line(x, -61, x + 3, -85, 5, steel);
            });
            Edge(p, () => p.RoundRect(-30, -6, 60, 48, 20, C("#C9573F")));
            Edge(p, () => p.Rectangle(-18, 8, 36, 34, denim));
            p.Line(-18, 8, -24, -4, 7, denim);
            p.Line(18, 8, 24, -4, 7, denim);
            Edge(p, () => p.Circle(-33, 20, 9, skin));
            Edge(p, () => p.Circle(38, 16, 9, skin));
            Edge(p, () => p.Circle(0, -24, 27, skin));
            Edge(p, () => p.Polygon(C("#8A5A3A"), Painter.Curve(V(-14, -10), V(0, 4), V(14, -10), V(0, -4), V(-14, -10))));
            foreach (float s in new[] { -1f, 1f })
            {
                p.Circle(s * 9, -24, 4, Ink);
                p.Line(s * 17, -33, s * 4, -29, 4, Ink);
            }
            var straw = C("#E2B350");
            Edge(p, () => p.Ellipse(0, -44, 46, 11, straw));
            Edge(p, () => p.Polygon(C("#EEC468"), Painter.Curve(V(-24, -46), V(-22, -72), V(0, -72), V(22, -72), V(24, -46))));
            p.Rectangle(-24, -54, 48, 8, C("#A5672D"));
            return p.ToSprite(ppu);
        }

        public static Sprite Butcher(bool fleeing, float ppu)
        {
            var p = Canvas();
            p.Place(0, 0, 0.36f);
            var skin = C(fleeing ? "#E3A890" : "#DDA078");
            Edge(p, () => p.RoundRect(-24, 34, 18, 22, 6, C("#2B2320")));
            Edge(p, () => p.RoundRect(6, 34, 18, 22, 6, C("#2B2320")));
            Edge(p, () => p.RoundRect(-36, -8, 72, 50, 22, C("#5A3B45")));
            Edge(p, () => p.Polygon(C("#EFE9DF"), V(-20, 0), V(20, 0), V(24, 42), V(-24, 42)));
            if (!fleeing)
            {
                var stain = C("#A92B2B");
                p.Circle(-6, 20, 5, stain);
                p.Circle(8, 30, 3.5f, stain);
                p.Circle(-10, 33, 2.5f, stain);
            }
            Edge(p, () => p.Circle(-40, 20, 10, skin));
            Edge(p, () => p.Circle(40, 20, 10, skin));
            Edge(p, () => p.Circle(0, -26, 28, skin));
            var cap = C("#2B2028");
            Edge(p, () => p.Polygon(cap, Painter.Curve(V(-30, -44), V(-32, -70), V(0, -68), V(32, -70), V(30, -44))));
            p.RoundRect(-33, -48, 66, 9, 4, C("#17111A"));
            foreach (float s in new[] { -1f, 1f })
            {
                if (fleeing)
                {
                    p.Circle(s * 10, -26, 7.5f, Color.white);
                    p.Circle(s * 10, -25, 3.5f, Ink);
                }
                else
                {
                    p.Circle(s * 9, -26, 4.5f, C("#D8261C"));
                    p.Line(s * 19, -38, s * 4, -30, 5, Ink);
                }
            }
            if (fleeing) p.Ellipse(0, -10, 8, 7, Ink);
            else p.Stroke(Ink, 4, Painter.Curve(V(-16, -8), V(0, -20), V(16, -8)));
            return p.ToSprite(ppu);
        }

        /// <summary>Knife, cleaver, axe, then chain and hook as the pig grows older. Pivot is the grip.</summary>
        public static Sprite Weapon(int tier, float ppu)
        {
            var p = new Painter(new Rect(-10, -30, 40, 60));
            void Line(Action draw) => p.Outlined(Ink, 1.2f, draw);
            var wood = C("#7A4A26");
            var steel = C("#C3D0D6");
            if (tier == 0)
            {
                Line(() => p.Polygon(steel, V(1, -1), V(1, -16), V(3, -19), V(6, -13), V(5, -1)));
                Line(() => p.RoundRect(-1, -1, 7, 7, 2, wood));
                p.Ellipse(2.5f, -10, 0.8f, 4, C("#FFFFFF", 0.8f));
            }
            else if (tier == 1)
            {
                Line(() => p.RoundRect(-1, -5, 9, 9, 2, wood));
                Line(() => p.RoundRect(0, -18, 16, 14, 2, steel));
                p.Circle(12, -14, 1.6f, Ink);
                p.Rectangle(1, -7, 14, 2, C("#A92B2B", 0.8f));
            }
            else if (tier == 2)
            {
                Line(() => p.RoundRect(3, -20, 5, 26, 2, wood));
                Line(() => p.Polygon(steel, Painter.Curve(V(6, -20), V(14, -23), V(19, -20), V(22, -11), V(18, -3), V(13, -8), V(6, -7))));
            }
            else
            {
                for (int i = 0; i < 4; i++) Line(() => p.Circle(5, i * 5 - 5, 2.2f, steel));
                Line(() => p.Arc(5, 17, 8, 3, Mathf.PI * 0.8f, Mathf.PI * 1.9f, steel));
            }
            return p.ToSprite(ppu);
        }

        /// <summary>The pink marker over a farmer who is after a piglet.</summary>
        public static Sprite BabyBubble(float ppu)
        {
            var p = new Painter(new Rect(-9, -9, 18, 18));
            p.Outlined(Ink, 1f, () => p.Circle(0, 0, 6.5f, C("#FF5FA8")));
            p.Place(0, 0.5f, 0.1f);
            PlaceholderArt.PigShapes(p, golden: false, small: true, worried: false, line: 3f);
            return p.ToSprite(ppu);
        }

        public static Sprite Star(float ppu)
        {
            var p = new Painter(new Rect(-5, -5, 10, 10));
            p.Triangle(new Vector2(0, -4.5f), new Vector2(1.5f, 0), new Vector2(-1.5f, 0), Color.white);
            p.Triangle(new Vector2(0, 4.5f), new Vector2(1.5f, 0), new Vector2(-1.5f, 0), Color.white);
            p.Triangle(new Vector2(-4.5f, 0), new Vector2(0, -1.5f), new Vector2(0, 1.5f), Color.white);
            p.Triangle(new Vector2(4.5f, 0), new Vector2(0, -1.5f), new Vector2(0, 1.5f), Color.white);
            return p.ToSprite(ppu);
        }

        /// <summary>A small hanging lantern, centred on its handle's hook.</summary>
        public static Sprite Lantern(float ppu)
        {
            var p = new Painter(new Rect(-9, -12, 18, 26));
            p.Stroke(Ink, 1.6f, Painter.Curve(V(-4, -4), V(0, -11), V(4, -4)));
            p.Outlined(Ink, 1.8f, () =>
            {
                p.Rectangle(-6, -4, 12, 3, C("#3A3A3A"));
                p.RoundRect(-5, -1, 10, 11, 2f, C("#FFD27A"));
                p.Rectangle(-6, 10, 12, 3, C("#3A3A3A"));
            });
            p.Ellipse(0, 4.5f, 2f, 3.2f, C("#FF8A2A"));
            return p.ToSprite(ppu);
        }

        /// <summary>The warm pool of lantern light, soft at the edge; it sits above the night.</summary>
        public static Sprite LanternGlow(float ppu)
        {
            const float reach = 70f;
            var p = new Painter(new Rect(-reach, -reach, reach * 2f, reach * 2f));
            for (int i = 12; i >= 1; i--)
                p.Circle(0, 0, reach * i / 12f, C("#FFD27A", 0.05f + (12 - i) * 0.004f));
            return p.ToSprite(ppu);
        }

        public static Sprite PigletFace(bool worried, float ppu)
        {
            var p = new Painter(new Rect(-12, -13, 24, 25));
            p.Place(0, 0.5f, 0.21f);
            PlaceholderArt.PigShapes(p, golden: false, small: true, worried: worried, line: 4f);
            return p.ToSprite(ppu);
        }

        static readonly Dictionary<(int, int, Color), Sprite> rings = new();

        /// <summary>Clockwise-from-the-top timer ring, cached in 60 steps.</summary>
        public static Sprite Ring(int radius, float fraction, Color color, float ppu)
        {
            int step = Mathf.Clamp(Mathf.CeilToInt(fraction * 60f), 0, 60);
            var key = (radius, step, color);
            if (rings.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var p = new Painter(new Rect(-radius - 3, -radius - 3, radius * 2 + 6, radius * 2 + 6));
            float start = -Mathf.PI / 2f;
            if (step > 0) p.Arc(0, 0, radius, 3, start, start + Mathf.PI * 2f * step / 60f, color);
            return rings[key] = p.ToSprite(ppu);
        }
    }
}
