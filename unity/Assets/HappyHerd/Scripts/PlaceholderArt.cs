using UnityEngine;

namespace HappyHerd
{
    /// <summary>The web game's _drawGrass, _drawTree, _drawFood and _drawPig as sprites.</summary>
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

        /// <summary>Pivot is the field's top-left corner.</summary>
        public static Sprite Field(float size, float ppu)
        {
            var p = new Painter(new Rect(0, 0, size, size));
            float w = size, h = size;
            p.Rectangle(0, 0, w, h, C("#6AAF4B"));
            for (int gx = 0; gx < 8; gx++)
            for (int gy = 0; gy < 8; gy++)
                if ((gx + gy) % 2 == 0) p.Rectangle(gx * 60, gy * 60, 60, 60, C("#5FA040"));
            p.RoundRect(36, 36, w - 72, h - 72, 8, C("#72BA52"));

            var rail = C("#7A4F28");
            p.Rectangle(31.5f, 31.5f, w - 63, 5, rail);
            p.Rectangle(31.5f, h - 36.5f, w - 63, 5, rail);
            p.Rectangle(31.5f, 36.5f, 5, h - 73, rail);
            p.Rectangle(w - 36.5f, 36.5f, 5, h - 73, rail);

            var post = C("#8B5E3C");
            for (int i = 0; i <= 7; i++)
            {
                float at = 34 + i / 7f * (w - 68) - 3;
                p.Rectangle(at, 30, 6, 12, post);
                p.Rectangle(at, h - 42, 6, 12, post);
                p.Rectangle(30, at, 12, 6, post);
                p.Rectangle(w - 42, at, 12, 6, post);
            }

            foreach (var tree in Trees)
            {
                float x = tree.x, y = tree.y;
                p.Ellipse(x + 3, y + 6, 11, 6, C("#000000", 0.12f));
                p.Rectangle(x - 3, y - 2, 7, 11, C("#6B3E1A"));
                p.Circle(x, y - 14, 13, C("#2E6B1E"));
                p.Circle(x - 6, y - 10, 9, C("#3A8028"));
                p.Circle(x + 6, y - 10, 9, C("#3A8028"));
                p.Circle(x, y - 16, 10, C("#4E9E38"));
            }
            return p.ToSprite(ppu);
        }

        public static Sprite Shadow(float rx, float ry, float ppu)
        {
            var p = new Painter(new Rect(-rx - 1, -ry - 1, rx * 2 + 2, ry * 2 + 2));
            p.Ellipse(0, 0, rx, ry, C("#000000", 0.14f));
            return p.ToSprite(ppu);
        }

        public static Sprite Pig(float r, float ppu, bool golden = false)
        {
            var p = new Painter(new Rect(-22, -22, 44, 44));
            var cheek = C(golden ? "#F4A800" : "#FF8BB5");
            p.Circle(0, 0, r, C(golden ? "#FFD166" : "#FFB6D6"));
            p.Circle(3, 3, r * 0.55f, cheek);
            foreach (float side in new[] { -1f, 1f })
            {
                p.Circle(10 * side, -11, 5, cheek);
                p.Circle(10 * side, -11, 3, C(golden ? "#C07000" : "#E91E8C"));
            }
            var nostril = C(golden ? "#C07000" : "#AD1457");
            p.Ellipse(0, 5, 7, 5.5f, C(golden ? "#E8A000" : "#F06292"));
            p.Circle(-2.5f, 6, 1.5f, nostril);
            p.Circle(2.5f, 6, 1.5f, nostril);
            p.Circle(-5, -2, 2.2f, C("#3E2723"));
            p.Circle(5, -2, 2.2f, C("#3E2723"));
            p.Circle(-4.2f, -2.9f, 0.8f, Color.white);
            p.Circle(5.8f, -2.9f, 0.8f, Color.white);
            return p.ToSprite(ppu);
        }

        public static Sprite Apple(float r, float ppu)
        {
            var p = new Painter(new Rect(-14, -20, 28, 32));
            p.Circle(0, 0, r, C("#D92B1E"));
            p.Circle(-2, -2, r * 0.4f, C("#FFFFFF", 0.28f));
            p.Line(0, -r, 3, -r - 5, 2, C("#4A2C0A"));
            p.Ellipse(3, -r - 4, 4, 2.5f, C("#3A7A14"), 0.4f);
            return p.ToSprite(ppu);
        }

        public static Sprite Golden(float r, float ppu)
        {
            var p = new Painter(new Rect(-18, -18, 36, 36));
            p.Circle(0, 0, r + 6, C("#FFD166", 0.18f));
            p.Circle(0, 0, r + 3, C("#FFD166", 0.25f));
            p.Circle(0, 0, r, C("#FFD166"));
            p.Circle(-2, -2, r * 0.4f, C("#FFFFFF", 0.5f));
            var ink = C("#1C1206");
            p.Triangle(new Vector2(0, -4), new Vector2(1.5f, 1), new Vector2(-1.5f, 1), ink);
            p.Triangle(new Vector2(0, 4), new Vector2(1.5f, 1), new Vector2(-1.5f, 1), ink);
            p.Triangle(new Vector2(-4, 1), new Vector2(0, -0.5f), new Vector2(0, 2.5f), ink);
            p.Triangle(new Vector2(4, 1), new Vector2(0, -0.5f), new Vector2(0, 2.5f), ink);
            return p.ToSprite(ppu);
        }

        public static Sprite Carrot(float r, float ppu)
        {
            var p = new Painter(new Rect(-14, -20, 28, 32));
            p.Triangle(new Vector2(0, r), new Vector2(-r * 0.8f, -r), new Vector2(r * 0.8f, -r), C("#F4821F"));
            var leaf = C("#3A7A14");
            p.Line(-3, -r, -7, -r - 7, 2, leaf);
            p.Line(0, -r, 0, -r - 9, 2, leaf);
            p.Line(3, -r, 7, -r - 7, 2, leaf);
            return p.ToSprite(ppu);
        }
    }
}
