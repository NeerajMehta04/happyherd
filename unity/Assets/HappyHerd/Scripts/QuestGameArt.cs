using UnityEngine;

namespace HappyHerd
{
    /// <summary>The small things of the visitors' games, painted in code: a camera, a sheet of paper, a tick, a ring and dots.</summary>
    public static class QuestGameArt
    {
        static Sprite camera, paper, tick, badge, ring, dot;

        static Sprite Paint(float half, System.Action<Painter> draw)
        {
            var p = new Painter(new Rect(-half, -half, half * 2f, half * 2f));
            draw(p);
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        public static void DrawCamera(Painter p, float s = 1f)
        {
            Color body = Painter.Hex("#4B5563"), glass = Painter.Hex("#7DD3FC");
            p.Outlined(PlaceholderArt.Ink, 1.3f, () =>
            {
                p.RoundRect(-8 * s, -5 * s, 12 * s, 11 * s, 2 * s, body);
                p.Polygon(body, new Vector2(4, -1) * s, new Vector2(9, -4) * s, new Vector2(9, 5) * s, new Vector2(4, 2) * s);
                p.Circle(-4.5f * s, -7 * s, 2.4f * s, body);
                p.Circle(1.2f * s, -7 * s, 2.4f * s, body);
            });
            p.Circle(-2 * s, 0.5f * s, 3 * s, glass);
            p.Circle(-3 * s, -0.5f * s, 1 * s, Color.white);
            p.Circle(2.4f * s, -3 * s, 1.1f * s, Painter.Hex("#EF4444"));
        }

        public static void DrawPaper(Painter p, float s = 1f)
        {
            Vector2 A(float x, float y) => new Vector2(x * 0.98f - y * 0.17f, x * 0.17f + y * 0.98f) * s;   // tilted a little
            p.Outlined(PlaceholderArt.Ink, 1.3f, () => p.Polygon(Painter.Hex("#FFFDF5"), A(-6, -8), A(3, -8), A(6, -5), A(6, 8), A(-6, 8)));
            p.Triangle(A(3, -8), A(6, -5), A(3, -5), Painter.Hex("#D9CDB8"));
            foreach (float y in new[] { -3f, 0f, 3f })
            {
                Vector2 a = A(-3.8f, y), b = A(3.6f, y);
                p.Line(a.x, a.y, b.x, b.y, 1f * s, Painter.Hex("#8C7B6B"));
            }
            var seal = A(2.5f, 5.6f);
            p.Circle(seal.x, seal.y, 1.7f * s, Painter.Hex("#D9482B"));
        }

        /// <summary>A gold ring with sound waves: Oink when it turns gold.</summary>
        public static void DrawCue(Painter p)
        {
            p.Arc(0, 0, 10, 3f, 0f, Mathf.PI * 2f, PlaceholderArt.Ink);
            p.Arc(0, 0, 10, 2.2f, 0f, Mathf.PI * 2f, Painter.Hex("#F5B301"));
            p.Outlined(PlaceholderArt.Ink, 1.1f, () => p.Circle(-3, 0, 3, Painter.Hex("#F6A5B5")));
            for (int i = 0; i < 2; i++) p.Arc(-3, 0, 5f + i * 3f, 1.6f, -0.75f, 0.75f, Painter.Hex("#F5B301"));
        }

        /// <summary>An open hand reaching out, with speed lines behind it: tag, you're it.</summary>
        public static void DrawHand(Painter p)
        {
            var skin = Painter.Hex("#F2B98C");
            p.Outlined(PlaceholderArt.Ink, 1.3f, () =>
            {
                p.Circle(1, 3, 5.4f, skin);
                foreach (var (x, y) in new[] { (-3.4f, -5.6f), (0.2f, -8f), (3.8f, -7.2f), (7f, -4.4f) })
                {
                    float fromX = 1f + (x - 1.6f) * 0.6f;
                    p.Line(fromX, 1, x, y, 3.1f, skin);
                    p.Circle(x, y, 1.55f, skin);
                }
                p.Line(-1, 5, -6.4f, 1.2f, 3.2f, skin);
                p.Circle(-6.4f, 1.2f, 1.6f, skin);
            });
            foreach (var (x, y) in new[] { (-10.5f, 5.5f), (-9.5f, 9f) }) p.Line(x, y, x + 4.5f, y, 1.6f, Painter.Hex("#F5B301"));
        }

        public static Sprite Camera() => camera != null ? camera : camera = Paint(13, p => DrawCamera(p));
        public static Sprite Paper() => paper != null ? paper : paper = Paint(13, p => DrawPaper(p, 1.1f));

        /// <summary>A round cream badge the camera sits on, over a crate still to film.</summary>
        public static Sprite Badge() => badge != null ? badge : badge = Paint(16, p =>
            p.Outlined(PlaceholderArt.Ink, 1.6f, () => p.Circle(0, 0, 12, Painter.Hex("#FFFAF0"))));

        /// <summary>A green badge with a tick: filmed.</summary>
        public static Sprite Tick() => tick != null ? tick : tick = Paint(16, p =>
        {
            p.Outlined(PlaceholderArt.Ink, 1.6f, () => p.Circle(0, 0, 10, Painter.Hex("#34A065")));
            p.Stroke(Color.white, 2.6f, new Vector2(-4.5f, 0.5f), new Vector2(-1.2f, 3.8f), new Vector2(4.8f, -3.6f));
        });

        public const float CueRadius = 40f;

        /// <summary>A white ring with a dark edge, <see cref="CueRadius"/> px, to be tinted and scaled.</summary>
        public static Sprite CueRing() => ring != null ? ring : ring = Paint(CueRadius + 5, p =>
        {
            p.Arc(0, 0, CueRadius, 6.4f, 0f, Mathf.PI * 2f, new Color(0.23f, 0.14f, 0.11f, 0.85f));
            p.Arc(0, 0, CueRadius, 3.8f, 0f, Mathf.PI * 2f, Color.white);
        });

        /// <summary>A white dot with a dark edge: how many are done.</summary>
        public static Sprite Dot() => dot != null ? dot : dot = Paint(7, p => p.Outlined(PlaceholderArt.Ink, 1.3f, () => p.Circle(0, 0, 4f, Color.white)));
    }
}
