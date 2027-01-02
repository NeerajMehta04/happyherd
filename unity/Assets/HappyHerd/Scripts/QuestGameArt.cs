using UnityEngine;

namespace HappyHerd
{
    /// <summary>The small things of the visitors' games, painted in code: a camera, a sheet of paper, a tick, a ring and dots.</summary>
    public static class QuestGameArt
    {
        static Sprite camera, paper, tick, badge, ring, dot, robot, flag, vote, eyeOpen, eyeShut, frame, flash, photo, card, plate, bucket;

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

        /// <summary>The tech founder's little robot: a round head with a screen for a face, on two wheels.</summary>
        public static void DrawRobot(Painter p, float s = 1f)
        {
            Color shell = Painter.Hex("#F4F7FA"), teal = Painter.Hex("#2FA7A0"), dark = Painter.Hex("#26323D");
            p.Outlined(PlaceholderArt.Ink, 1.4f, () =>
            {
                p.Line(0, -9 * s, 0, -13 * s, 1.6f * s, teal);
                p.Circle(0, -14 * s, 2 * s, Painter.Hex("#FF6B57"));
                p.RoundRect(-9 * s, -10 * s, 18 * s, 13 * s, 5 * s, shell);
                p.RoundRect(-7 * s, 3 * s, 14 * s, 6 * s, 2 * s, teal);
                p.Circle(-5.5f * s, 10 * s, 3 * s, dark);
                p.Circle(5.5f * s, 10 * s, 3 * s, dark);
            });
            p.RoundRect(-7 * s, -8 * s, 14 * s, 9 * s, 3 * s, dark);
            p.Circle(-3 * s, -4 * s, 1.7f * s, Painter.Hex("#7CF3E6"));
            p.Circle(3 * s, -4 * s, 1.7f * s, Painter.Hex("#7CF3E6"));
            p.Arc(0, -3 * s, 2.6f * s, 1.1f * s, 0.5f, Mathf.PI - 0.5f, Painter.Hex("#7CF3E6"));
        }

        static void DrawFlag(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 1.4f, () =>
            {
                p.Line(-7, -15, -7, 13, 2.4f, Painter.Hex("#F3E3C3"));
                p.Rectangle(-6, -15, 17, 12, Color.white);
            });
            for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) if ((x + y) % 2 == 0) p.Rectangle(-6 + x * 4.25f, -15 + y * 4, 4.25f, 4, Painter.Hex("#3A2A26"));
        }

        /// <summary>A pig's snout and the scent it follows.</summary>
        public static void DrawNose(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 1.4f, () => p.Ellipse(-1, 3, 8.5f, 6.5f, Painter.Hex("#F490A8")));
            p.Ellipse(-4, 3, 1.6f, 2.6f, Painter.Hex("#8C3B50"));
            p.Ellipse(2, 3, 1.6f, 2.6f, Painter.Hex("#8C3B50"));
            string[] warm = { "#4AA3E0", "#F5B301", "#EF4B36" };
            for (int i = 0; i < 3; i++) p.Circle(-7 + i * 7, -7 - (i == 1 ? 2 : 0), 2.1f, Painter.Hex(warm[i]));
        }

        /// <summary>A voting slip with a green tick.</summary>
        public static void DrawVote(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 1.3f, () => p.RoundRect(-8, -9, 16, 18, 2, Painter.Hex("#FFFDF5")));
            p.Line(-5, -5.5f, 5, -5.5f, 1.3f, Painter.Hex("#B8A48E"));
            p.Stroke(Painter.Hex("#2E9B57"), 3f, new Vector2(-4.5f, 2f), new Vector2(-1f, 5.5f), new Vector2(5f, -1.5f));
        }

        /// <summary>Two sets of footprints side by side: shoes and trotters.</summary>
        public static void DrawSteps(Painter p)
        {
            Color shoe = Painter.Hex("#6B4A36"), trotter = Painter.Hex("#EE7F98");
            foreach (var (x, y) in new[] { (-6.5f, 5f), (-3.5f, -5f) }) { p.Ellipse(x, y - 1.5f, 2.1f, 3.2f, shoe); p.Circle(x, y + 3.4f, 1.6f, shoe); }
            foreach (var (x, y) in new[] { (3.5f, 5f), (6.5f, -5f) }) { p.Ellipse(x - 1.5f, y, 1.3f, 3f, trotter); p.Ellipse(x + 1.5f, y, 1.3f, 3f, trotter); }
        }

        /// <summary>A hunters' poster coming off.</summary>
        public static void DrawPoster(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 1.3f, () => p.Polygon(Painter.Hex("#F6E3B4"), new Vector2(-7, -9), new Vector2(3, -9), new Vector2(7, -5), new Vector2(7, 9), new Vector2(-7, 9)));
            p.Triangle(new Vector2(3, -9), new Vector2(7, -5), new Vector2(2, -4), Painter.Hex("#FFF8E4"));
            p.Circle(0, 0, 3.8f, Painter.Hex("#F58FA6"));
            p.Ellipse(0, 1, 1.8f, 1.3f, Painter.Hex("#C95673"));
            p.Rectangle(-4.5f, 5.5f, 9, 1.6f, Painter.Hex("#C8553D"));
        }

        /// <summary>The hesitating butcher's eyes: open, or shut with their lashes down.</summary>
        public static void DrawEye(Painter p, bool open)
        {
            var ink = PlaceholderArt.Ink;
            foreach (float x in new[] { -5.5f, 5.5f })
            {
                if (open)
                {
                    p.Outlined(ink, 1.5f, () => p.Ellipse(x, -1, 4f, 5.2f, Color.white));
                    p.Circle(x, 0, 2.3f, ink);
                    p.Circle(x + 0.8f, -1, 0.8f, Color.white);
                }
                else
                {
                    p.Arc(x, -3, 4.2f, 2f, 0.25f, Mathf.PI - 0.25f, ink);
                    p.Line(x - 2.6f, 1, x - 3.8f, 3.2f, 1.4f, ink);
                    p.Line(x, 1.8f, x, 4.2f, 1.4f, ink);
                    p.Line(x + 2.6f, 1, x + 3.8f, 3.2f, 1.4f, ink);
                }
            }
        }

        /// <summary>A camera's view finder: four corners and a small red light.</summary>
        public static void DrawFrame(Painter p, float half)
        {
            float arm = half * 0.42f, thick = Mathf.Max(2.2f, half * 0.1f);
            void Corners(float t, Color c)
            {
                foreach (int x in new[] { -1, 1 })
                    foreach (int y in new[] { -1, 1 })
                        p.Stroke(c, t, new Vector2(x * half, y * (half - arm)), new Vector2(x * half, y * half), new Vector2(x * (half - arm), y * half));
            }
            Corners(thick + 2.6f, PlaceholderArt.Ink);
            Corners(thick, Color.white);
            p.Outlined(PlaceholderArt.Ink, 1.2f, () => p.Circle(-half * 0.68f, -half * 0.68f, Mathf.Max(1.8f, half * 0.06f), Painter.Hex("#EF4444")));
            p.Line(-half * 0.1f, 0, half * 0.1f, 0, 1.3f, new Color(1f, 1f, 1f, 0.8f));
            p.Line(0, -half * 0.1f, 0, half * 0.1f, 1.3f, new Color(1f, 1f, 1f, 0.8f));
        }

        /// <summary>A white plate with a golden rim, so the chef's vegetables are not taken for the field's food.</summary>
        public static void DrawPlate(Painter p, float s = 1f)
        {
            p.Outlined(PlaceholderArt.Ink, 1.4f, () => p.Ellipse(0, 0, 15f * s, 10f * s, Painter.Hex("#F5B301")));
            p.Ellipse(0, 0, 13f * s, 8.3f * s, Painter.Hex("#FFFDF5"));
            p.Ellipse(0, 0.6f * s, 9f * s, 5.4f * s, Painter.Hex("#EFE6D2"));
        }

        /// <summary>A tin bucket standing upside down, with a red band.</summary>
        public static void DrawBucket(Painter p, float s = 1f)
        {
            Color tin = Painter.Hex("#B9C4CE"), light = Painter.Hex("#E3EAF0"), dark = Painter.Hex("#8D9AA6"), red = Painter.Hex("#D9483B");
            Vector2 A(float x, float y) => new Vector2(x, y) * s;
            p.Outlined(PlaceholderArt.Ink, 1.7f, () =>
            {
                p.Polygon(tin, A(-12, -15), A(12, -15), A(16, 13), A(-16, 13));
                p.Ellipse(0, -15 * s, 12 * s, 3.6f * s, light);
                p.RoundRect(-18 * s, 11 * s, 36 * s, 6 * s, 3 * s, light);
            });
            p.Polygon(red, A(-13.7f, -3), A(13.7f, -3), A(14.9f, 5), A(-14.9f, 5));
            p.Polygon(light, A(-9.5f, -12), A(-5.5f, -12), A(-7f, 10), A(-12f, 10));
            p.Polygon(dark, A(8.5f, -11), A(11f, -11), A(14.4f, 10), A(11, 10));
            p.Polygon(Painter.Hex("#EE7A66"), A(-10.6f, -3), A(-6.2f, -3), A(-6.7f, 5), A(-11.3f, 5));
            p.Ellipse(0, -15.4f * s, 8 * s, 1.9f * s, dark);
        }

        static void DrawPhoto(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 1.3f, () => p.RoundRect(-9, -10, 18, 21, 1.5f, Color.white));
            p.Rectangle(-7, -8, 14, 13, Painter.Hex("#9BD8F5"));
            p.Rectangle(-7, 1, 14, 4, Painter.Hex("#7CC35A"));
            p.Circle(0, -1, 4.6f, Painter.Hex("#F6A5B5"));
            p.Triangle(new Vector2(-4.4f, -3.4f), new Vector2(-1.4f, -5.2f), new Vector2(-4.6f, -7), Painter.Hex("#EE7F98"));
            p.Triangle(new Vector2(4.4f, -3.4f), new Vector2(1.4f, -5.2f), new Vector2(4.6f, -7), Painter.Hex("#EE7F98"));
            p.Ellipse(0, 0.2f, 2.1f, 1.5f, Painter.Hex("#DF6C88"));
            p.Circle(-1.9f, -2.2f, 0.7f, PlaceholderArt.Ink);
            p.Circle(1.9f, -2.2f, 0.7f, PlaceholderArt.Ink);
        }

        /// <summary>The chef's card, with room for three vegetables and a tail pointing down at the chef.</summary>
        static void DrawCard(Painter p)
        {
            p.Outlined(PlaceholderArt.Ink, 2f, () =>
            {
                p.RoundRect(-52, -18, 104, 36, 9, Painter.Hex("#FFFDF5"));
                p.Triangle(new Vector2(-6, 16), new Vector2(6, 16), new Vector2(0, 26), Painter.Hex("#FFFDF5"));
            });
            p.RoundRect(-4.5f, 14, 9, 5, 1, Painter.Hex("#FFFDF5"));
            foreach (float x in new[] { -16f, 16f }) p.Triangle(new Vector2(x - 2f, -4f), new Vector2(x + 2.4f, 0), new Vector2(x - 2f, 4f), Painter.Hex("#E59A2E"));
        }

        public static Sprite Frame(float half) => frame != null ? frame : frame = Paint(half + 6f, p => DrawFrame(p, half));
        public static Sprite Flash(float half) => flash != null ? flash : flash = Paint(half + 2f, p => p.RoundRect(-half, -half, half * 2f, half * 2f, 4f, Color.white));
        public static Sprite Photo() => photo != null ? photo : photo = Paint(14, DrawPhoto);
        public static Sprite Card() => card != null ? card : card = Paint(56, DrawCard);
        public static Sprite Plate() => plate != null ? plate : plate = Paint(18, p => DrawPlate(p));
        public static Sprite Bucket() => bucket != null ? bucket : bucket = Paint(21, p => DrawBucket(p));
        public static Sprite Robot() => robot != null ? robot : robot = Paint(19, p => DrawRobot(p, 1.1f));
        public static Sprite Flag() => flag != null ? flag : flag = Paint(18, DrawFlag);
        public static Sprite Vote() => vote != null ? vote : vote = Paint(13, DrawVote);
        public static Sprite Eye(bool open) => open ? eyeOpen != null ? eyeOpen : eyeOpen = Paint(13, p => DrawEye(p, true)) : eyeShut != null ? eyeShut : eyeShut = Paint(13, p => DrawEye(p, false));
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
