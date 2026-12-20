using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The web game's farmer, butcher, weapon and taken-baby drawings as sprites.</summary>
    public static class HunterArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);

        static Painter Canvas() => new Painter(new Rect(-32, -36, 64, 64));

        public static Sprite Farmer(float ppu)
        {
            var p = Canvas();
            p.Ellipse(0, 5, 13, 14, C("#5C7A52"));
            p.Rectangle(-6, -2, 12, 14, C("#DEB887"));
            p.Rectangle(-4, 2, 8, 10, C("#7A5C14"));
            p.Rectangle(-5, 2, 2, 10, C("#4A3A10"));
            p.Rectangle(3, 2, 2, 10, C("#4A3A10"));
            p.Rectangle(-18, 0, 8, 5, C("#DEB887"));
            p.Rectangle(10, 0, 8, 5, C("#DEB887"));
            p.Circle(-17, 2, 3.5f, C("#C8936A"));
            p.Circle(17, 2, 3.5f, C("#C8936A"));
            var wood = C("#6B4226");
            p.Line(17, 2, 20, -28, 2, wood);
            foreach (float x in new[] { 17f, 20f, 23f }) p.Line(x, -20, x, -28, 1.5f, wood);
            p.Line(15, -20, 25, -20, 1.5f, wood);
            p.Circle(0, -10, 11, C("#C8936A"));
            p.Rectangle(-17, -21, 34, 5, C("#D4A843"));
            p.Rectangle(-17, -21, 34, 2, C("#C8982A"));
            p.Rectangle(-8, -31, 16, 10, C("#C49A30"));
            p.Rectangle(-8, -23, 16, 2, C("#8B6914"));
            p.Circle(-4, -10, 2, C("#2A1A0A"));
            p.Circle(4, -10, 2, C("#2A1A0A"));
            return p.ToSprite(ppu);
        }

        public static Sprite Butcher(bool fleeing, float ppu)
        {
            var p = Canvas();
            p.Ellipse(0, 5, 14, 14, C(fleeing ? "#5D3A28" : "#3A2820"));
            var shirt = C(fleeing ? "#5A3A18" : "#2E1E14");
            p.Rectangle(-7, -2, 14, 14, shirt);
            p.RoundRect(-5, 0, 10, 14, 2, fleeing ? C("#DCD2C8", 0.7f) : C("#F0EBE1", 0.9f));
            p.Rectangle(-7, 0, 3, 2, C("#C8BEB4", 0.8f));
            p.Rectangle(4, 0, 3, 2, C("#C8BEB4", 0.8f));
            if (!fleeing)
            {
                var blood = C("#A00000", 0.7f);
                p.Circle(-1, 4, 2.5f, blood);
                p.Circle(3, 7, 1.5f, blood);
                p.Circle(-3, 10, 2, blood);
                p.Circle(1, 11, 1, blood);
            }
            p.Rectangle(-20, -1, 9, 5, shirt);
            p.Rectangle(11, -1, 9, 5, shirt);
            p.Circle(-19, 2, 3.5f, C("#C8936A"));
            p.Circle(19, 2, 3.5f, C("#C8936A"));
            p.Circle(0, -10, 11, C(fleeing ? "#C07050" : "#C8936A"));
            var cap = C(fleeing ? "#5A3A18" : "#1A1008");
            p.Rectangle(-11, -22, 22, 7, cap);
            p.RoundRect(-8, -27, 16, 6, 3, cap);
            p.Rectangle(-13, -17, 26, 3, C(fleeing ? "#4A2A10" : "#0A0806"));
            foreach (float x in new[] { -4f, 4f })
            {
                if (fleeing)
                {
                    p.Circle(x, -10, 3, Color.white);
                    p.Circle(x, -10, 1.5f, C("#1A0A00"));
                }
                else
                {
                    p.Circle(x, -10, 2.5f, C("#1A0A00"));
                    p.Circle(x, -10, 1.3f, C("#EE1100"));
                }
            }
            if (fleeing) p.Ellipse(0, -5, 4, 3, C("#5D1A00"));
            else
            {
                p.Line(-7, -14, -2, -12, 2, C("#3E2723"));
                p.Line(7, -14, 2, -12, 2, C("#3E2723"));
            }
            return p.ToSprite(ppu);
        }

        /// <summary>Knife, cleaver, axe, then chain and hook as the pig grows older. Pivot is the grip.</summary>
        public static Sprite Weapon(int tier, float ppu)
        {
            var p = new Painter(new Rect(-10, -30, 40, 60));
            if (tier == 0)
            {
                p.Rectangle(1, -16, 3, 16, C("#E0E0E0"));
                p.Rectangle(-1, 0, 6, 5, C("#6D4C41"));
                p.Ellipse(2.5f, -10, 1, 4, C("#FFFFFF", 0.7f), 0.3f);
            }
            else if (tier == 1)
            {
                p.Rectangle(0, -17, 15, 13, C("#B0BEC5"));
                p.Rectangle(3, -17, 12, 13, C("#B40000", 0.35f));
                p.Rectangle(-1, -4, 9, 6, C("#6D4C41"));
            }
            else if (tier == 2)
            {
                p.Rectangle(4, -20, 4, 22, C("#8D6E63"));
                p.Triangle(new Vector2(4, -20), new Vector2(17, -19), new Vector2(4, -4), C("#90A4AE"));
                p.Triangle(new Vector2(17, -19), new Vector2(18, -4), new Vector2(4, -4), C("#90A4AE"));
            }
            else
            {
                for (int i = 0; i < 4; i++) p.Circle(5, i * 5 - 5, 2, C("#78909C"));
                p.Arc(5, 15, 8, 3, Mathf.PI * 0.8f, Mathf.PI * 1.9f, C("#90A4AE"));
            }
            return p.ToSprite(ppu);
        }

        /// <summary>The pink marker over a farmer who is after a piglet.</summary>
        public static Sprite BabyBubble(float ppu)
        {
            var p = new Painter(new Rect(-8, -8, 16, 16));
            p.Circle(0, 0, 6, C("#FF64B4", 0.85f));
            p.Circle(0, 0, 3.5f, C("#FFD9B8"));
            p.Circle(-1.3f, -0.5f, 0.7f, C("#3E2723"));
            p.Circle(1.3f, -0.5f, 0.7f, C("#3E2723"));
            return p.ToSprite(ppu);
        }

        /// <summary>Roped piglet, positioned relative to the farmer carrying it.</summary>
        public static Sprite RopedPiglet(float ppu)
        {
            var p = Canvas();
            var rope = C("#8B6914");
            Vector2 a = new(11, 8), b = new(14, 10), c = new(14, 2), d = new(18, 4), from = a;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f, u = 1f - t;
                var to = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
                p.Line(from.x, from.y, to.x, to.y, 1.5f, rope);
                from = to;
            }
            p.Circle(18, 4, 7, C("#FFB6D6"));
            p.Circle(20, 6, 4, C("#FF8BB5"));
            foreach (float x in new[] { 14f, 22f })
            {
                p.Circle(x, -1, 2.5f, C("#FFB6D6"));
                p.Circle(x, -1, 1.5f, C("#E91E8C"));
            }
            p.Ellipse(18, 7, 3, 2.5f, C("#F06292"));
            p.Circle(16, 3, 1, C("#3E2723"));
            p.Circle(20, 3, 1, C("#3E2723"));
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

        public static Sprite PigletFace(bool worried, float ppu)
        {
            var p = new Painter(new Rect(-12, -12, 24, 24));
            p.Circle(0, 0, 9, C("#FFB6D6"));
            p.Circle(2, 2, 4.5f, C("#FF8BB5"));
            foreach (float side in new[] { -1f, 1f })
            {
                p.Circle(5 * side, -7, 3.5f, C("#FFB6D6"));
                p.Circle(5 * side, -7, 2, C("#E91E8C"));
            }
            p.Ellipse(0, 3, 4.5f, 3.5f, C("#F06292"));
            p.Circle(-1.5f, 3.5f, 1, C("#AD1457"));
            p.Circle(1.5f, 3.5f, 1, C("#AD1457"));
            p.Circle(-3, -2, 1.5f, C("#3E2723"));
            p.Circle(3, -2, 1.5f, C("#3E2723"));
            if (worried)
            {
                p.Line(-5, -5, -2, -4, 1, C("#3E2723"));
                p.Line(5, -5, 2, -4, 1, C("#3E2723"));
            }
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
