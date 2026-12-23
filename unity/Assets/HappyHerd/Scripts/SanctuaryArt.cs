using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Sanctuary at the end of the road: a real place on the ground, with a meadow, a fence, an open
    /// shelter with straw, a pond and a tree. No halo, glow or sky above: the pigs simply live here.
    /// </summary>
    public static class SanctuaryArt
    {
        public const float Width = 460f, Height = 230f;
        /// <summary>Where the meadow begins: pigs stand below this line.</summary>
        public const float Meadow = 112f;

        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static Color Ink => PlaceholderArt.Ink;

        /// <summary>The drawn meadow, Resources/Places/sanctuary-meadow, if there is one; else painted.</summary>
        public static Sprite Backdrop()
        {
            var texture = Resources.Load<Texture2D>("Places/sanctuary-meadow");
            if (texture != null)
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 1f), texture.width / (Width / HappyHerdGame.PixelsPerUnit));
            return Painted();
        }

        static Sprite Painted()
        {
            var p = new Painter(new Rect(0, 0, Width, Height));
            var random = new System.Random(20);
            float R() => (float)random.NextDouble();

            p.Rectangle(0, 0, Width, Height, C("#BFE3F5"));
            foreach (var (x, y) in new[] { (70f, 26f), (250f, 18f), (390f, 34f) })
            {
                p.Ellipse(x, y, 26f, 9f, C("#FFFFFF", 0.9f));
                p.Ellipse(x + 14f, y - 5f, 16f, 8f, C("#FFFFFF", 0.9f));
            }
            p.Ellipse(120f, 92f, 170f, 40f, C("#9ACD72"));
            p.Ellipse(360f, 96f, 160f, 36f, C("#8CC46A"));
            p.Rectangle(0, 84f, Width, Height - 84f, C("#7DBB55"));
            for (int i = 0; i < 26; i++)
                p.Ellipse(R() * Width, 96f + R() * (Height - 96f), 18f + R() * 30f, 5f + R() * 6f, C("#6FAE4A", 0.6f));

            // The fence along the back.
            p.Outlined(Ink, 2f, () =>
            {
                p.Rectangle(0, 88f, Width, 5f, C("#C99A62"));
                p.Rectangle(0, 100f, Width, 5f, C("#C99A62"));
                for (float x = 12f; x < Width; x += 46f) p.Rectangle(x, 80f, 7f, 32f, C("#B7854F"));
            });

            // The open shelter, with straw inside.
            p.Rectangle(28f, 108f, 120f, 8f, C("#1E140C", 0.2f));
            p.Outlined(Ink, 2.5f, () =>
            {
                p.Rectangle(34f, 56f, 108f, 56f, C("#7A5236"));
                p.Polygon(C("#C8553D"), new Vector2(22f, 60f), new Vector2(88f, 22f), new Vector2(154f, 60f));
                p.Rectangle(34f, 56f, 8f, 56f, C("#A8754A"));
                p.Rectangle(134f, 56f, 8f, 56f, C("#A8754A"));
            });
            p.Rectangle(42f, 64f, 92f, 46f, C("#4E3424"));
            p.Ellipse(88f, 104f, 46f, 9f, C("#E7BE55"));
            for (int i = 0; i < 14; i++)
            {
                float x = 50f + R() * 76f;
                p.Line(x, 102f + R() * 6f, x + 6f - R() * 12f, 96f + R() * 6f, 1.2f, C("#C99A3C"));
            }
            for (float x = 34f; x < 150f; x += 12f) p.Line(x, 48f - (x - 34f) * 0f, x + 6f, 60f, 1f, C("#A23F2D", 0.5f));

            // A tree and the pond.
            p.Outlined(Ink, 2.5f, () =>
            {
                p.Rectangle(404f, 60f, 12f, 48f, C("#7A5236"));
                p.Circle(410f, 48f, 30f, C("#4C8A3F"));
                p.Circle(388f, 62f, 20f, C("#57994A"));
                p.Circle(432f, 62f, 20f, C("#57994A"));
            });
            p.Outlined(Ink, 2.5f, () => p.Ellipse(330f, 132f, 46f, 13f, C("#6FB6DD")));
            p.Line(312f, 130f, 330f, 130f, 1.4f, C("#D6EEF8"));
            p.Line(336f, 135f, 350f, 135f, 1.4f, C("#D6EEF8"));

            // Flowers.
            string[] petals = { "#FFFFFF", "#FFD84D", "#F49AC1" };
            for (int i = 0; i < 46; i++)
            {
                float x = R() * Width, y = Meadow + 8f + R() * (Height - Meadow - 10f);
                p.Circle(x, y, 2f, C(petals[i % petals.Length]));
            }
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        /// <summary>A name tag's height, and how far below her top it sits: in a crowd over her feet, clear of the row in front.</summary>
        public static (float height, float down) Tag(int count, float size) => count <= 14 ? (14f, size - 4f) : (12f, size - 10f);

        /// <summary>
        /// Where each freed pig stands on the meadow (top-left corners, in picture units, y down) and how tall
        /// she is drawn. The sow stands in the middle at the front, so the spots leave room for her.
        /// </summary>
        public static List<Vector2> Spots(int count, out float size)
        {
            var spots = new List<Vector2>();
            int perRow = count <= 6 ? 6 : count <= 14 ? 7 : 7;
            size = count <= 6 ? 56f : count <= 14 ? 46f : 36f;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)perRow));
            float rowHeight = (Height - Meadow - 4f) / Mathf.Max(1, rows);
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, column = i % perRow;
                int inRow = Mathf.Min(perRow, count - row * perRow);
                // Skip the middle for the sow, front row only.
                float gap = row == rows - 1 ? 96f : 0f;
                float span = Width - 40f - gap;
                float step = span / inRow;
                float x = 20f + column * step + (column >= inRow / 2f ? gap : 0f) + (step - size) / 2f;
                float y = Meadow + row * rowHeight + (rowHeight - size) * 0.3f;
                spots.Add(new Vector2(x, y));
            }
            return spots;
        }
    }
}
