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

        static void Straw(Painter p, float x, float y, float length, float lean, string hex)
        {
            p.Line(x, y, x + lean, y - length, 1.5f, C(hex));
        }

        static readonly Rect HayArea = new Rect(-48, -46, 96, 80);

        /// <summary>
        /// The drawn hay pile (Places/farm-hay, or farm-hay-front for the lower half that covers her), standing
        /// where the painted one does. Null when there is no picture.
        /// </summary>
        public static Sprite DrawnHay(string name, float radius, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/" + name);
            if (texture == null) return null;
            float width = radius * 2.9f, height = width * texture.height / texture.width;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, radius * 0.78f / height), texture.width / (width / ppu));
        }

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
