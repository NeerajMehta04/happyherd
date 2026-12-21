using UnityEngine;

namespace HappyHerd
{
    /// <summary>Storybook-style mud, hay and falling season bits, painted in code.</summary>
    public static class NatureArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static readonly Color Ink = PlaceholderArt.Ink;

        /// <summary>A mud wallow: a lumpy puddle with a wet shine and a few bubbles.</summary>
        public static Sprite Mud(float radius, float ppu)
        {
            float r = radius;
            var p = new Painter(new Rect(-r * 1.3f, -r, r * 2.6f, r * 2f));
            p.Outlined(C("#4A2E1A"), 1.6f, () =>
            {
                p.Ellipse(0, 0, r, r * 0.68f, C("#9A683C"));
                p.Ellipse(-r * 0.5f, r * 0.12f, r * 0.55f, r * 0.42f, C("#9A683C"));
                p.Ellipse(r * 0.55f, -r * 0.1f, r * 0.5f, r * 0.4f, C("#9A683C"));
                p.Ellipse(r * 0.1f, r * 0.42f, r * 0.45f, r * 0.26f, C("#9A683C"));
            });
            p.Ellipse(r * 0.05f, r * 0.04f, r * 0.74f, r * 0.44f, C("#7B4E2B"));
            p.Ellipse(-r * 0.4f, r * 0.15f, r * 0.34f, r * 0.2f, C("#7B4E2B"));
            p.Stroke(C("#C79A6A", 0.85f), 2f, new Vector2(-r * 0.45f, -r * 0.2f), new Vector2(-r * 0.15f, -r * 0.3f), new Vector2(r * 0.1f, -r * 0.27f));
            p.Stroke(C("#C79A6A", 0.7f), 1.6f, new Vector2(r * 0.3f, -r * 0.05f), new Vector2(r * 0.5f, -r * 0.1f));
            foreach (var b in new[] { new Vector3(0.25f, 0.18f, 3f), new Vector3(0.4f, 0.3f, 2f), new Vector3(-0.2f, 0.28f, 2.4f) })
            {
                p.Circle(r * b.x, r * b.y, b.z, C("#5E3A20"));
                p.Circle(r * b.x - 0.7f, r * b.y - 0.8f, b.z * 0.35f, C("#E2BE92", 0.9f));
            }
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// A place's walls, painted over the whole field: wooden pen walls with planks, grey crates with bars,
        /// a dark door. Joined squares share one outline. Null when the place has no walls.
        /// </summary>
        public static Sprite Walls(MapGrid map, float fieldSize, float ppu)
        {
            if (map.empty) return null;
            float c = map.cell;
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            var solid = new System.Collections.Generic.List<(Vector2Int square, char kind)>();
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                    if (map.SolidAt(x, y)) solid.Add((new Vector2Int(x, y), map.At(x, y)));

            foreach (var (s, _) in solid) p.Rectangle(s.x * c + 2f, s.y * c + 5f, c, c, C("#2E4A1E", 0.22f));   // shadow
            p.Outlined(Ink, 2.5f, () =>
            {
                foreach (var (s, kind) in solid)
                    p.Rectangle(s.x * c, s.y * c, c, c, C(kind == MapGrid.Crate ? "#A7B3BC" : kind == MapGrid.Door ? "#7A4B2A" : "#B98250"));
            });
            foreach (var (s, kind) in solid)
            {
                float x = s.x * c, y = s.y * c;
                if (kind == MapGrid.Crate)
                    for (int i = 1; i < 4; i++) p.Line(x + c * i / 4f, y + 3f, x + c * i / 4f, y + c - 3f, 1.6f, C("#6B7884"));
                else
                {
                    var plank = C(kind == MapGrid.Door ? "#5A3620" : "#8F5F36");
                    p.Line(x + 2f, y + c / 3f, x + c - 2f, y + c / 3f, 1.3f, plank);
                    p.Line(x + 2f, y + c * 2f / 3f, x + c - 2f, y + c * 2f / 3f, 1.3f, plank);
                    p.Line(x + 3f, y + 3f, x + c - 3f, y + 3f, 1.2f, C("#D9A774", 0.8f));   // light along the top
                }
            }
            return p.ToSprite(ppu);
        }

        static void Straw(Painter p, float x, float y, float length, float lean, string hex)
        {
            p.Line(x, y, x + lean, y - length, 1.5f, C(hex));
        }

        static readonly Rect HayArea = new Rect(-48, -46, 96, 80);

        /// <summary>The back of the haystack, behind the pig.</summary>
        public static Sprite HayBack(float radius, float ppu)
        {
            float r = radius;
            var p = new Painter(HayArea);
            p.Ellipse(0, r * 0.62f, r * 1.05f, r * 0.2f, C("#2F4A1E", 0.3f));
            p.Outlined(Ink, 1.7f, () =>
                p.Polygon(C("#E7BE55"), Painter.Curve(new Vector2(-r, r * 0.55f),
                    new Vector2(-r * 0.95f, -r * 0.7f), new Vector2(0, -r * 0.75f),
                    new Vector2(r * 0.95f, -r * 0.7f), new Vector2(r, r * 0.55f),
                    new Vector2(0, r * 0.7f), new Vector2(-r, r * 0.55f))));
            var random = new System.Random(11);
            for (int i = 0; i < 26; i++)
            {
                float x = -r * 0.85f + (float)random.NextDouble() * r * 1.7f;
                float top = -r * 0.55f * (1f - Mathf.Abs(x) / r * 0.7f);
                float y = top + (float)random.NextDouble() * (r * 1.05f);
                Straw(p, x, y + 6, 8, (float)(random.NextDouble() - 0.5) * 6f, i % 3 == 0 ? "#F6DD8E" : "#C89A2E");
            }
            return p.ToSprite(ppu);
        }

        /// <summary>The front tuft, drawn over the pig's lower half when she hides.</summary>
        public static Sprite HayFront(float radius, float ppu)
        {
            float r = radius;
            var p = new Painter(HayArea);
            p.Outlined(Ink, 1.7f, () =>
            {
                p.Ellipse(0, r * 0.42f, r * 0.98f, r * 0.3f, C("#EBC65E"));
                p.Ellipse(-r * 0.55f, r * 0.3f, r * 0.4f, r * 0.26f, C("#EBC65E"));
                p.Ellipse(r * 0.55f, r * 0.3f, r * 0.4f, r * 0.26f, C("#EBC65E"));
            });
            var random = new System.Random(5);
            for (int i = 0; i < 18; i++)
            {
                float x = -r * 0.85f + (float)random.NextDouble() * r * 1.7f;
                Straw(p, x, r * 0.55f - (float)random.NextDouble() * 6f, 8, (float)(random.NextDouble() - 0.5) * 7f, i % 3 == 0 ? "#F6DD8E" : "#C89A2E");
            }
            return p.ToSprite(ppu);
        }

        /// <summary>A leaf or petal, white so a colour can tint it.</summary>
        public static Sprite Leaf(float ppu)
        {
            var p = new Painter(new Rect(-7, -5, 14, 10));
            p.Ellipse(0, 0, 5.6f, 3.2f, Color.white);
            p.Line(-4.5f, 0, 4f, 0, 0.7f, new Color(0.7f, 0.7f, 0.7f));
            return p.ToSprite(ppu);
        }

        /// <summary>A snowflake or a golden mote, white so a colour can tint it.</summary>
        public static Sprite Dot(float ppu)
        {
            var p = new Painter(new Rect(-5, -5, 10, 10));
            p.Circle(0, 0, 3.4f, new Color(1, 1, 1, 0.35f));
            p.Circle(0, 0, 2.2f, Color.white);
            return p.ToSprite(ppu);
        }
    }
}
