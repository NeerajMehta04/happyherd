using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Getaway seen from the side, painted in the storybook style: sky, rolling hills, the road, the rescuer's
    /// teal pickup, the farmer's brown one, straw bales and the filmmaker's car. Shapes are painted where they
    /// stand on the 480px field (y down), so a sprite placed at the field's corner lands in place.
    /// </summary>
    public static class GetawayArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static readonly Color Ink = PlaceholderArt.Ink;

        /// <summary>Where the truck bed's back edge is, and the floor she stands on.</summary>
        public const float BedBack = 150f, BedFront = 334f, BedFloor = 340f;
        public const float RoadTop = 318f, RoadBottom = 440f;

        /// <summary>The sky, light blue at the top to warm cream at the horizon, with the sun.</summary>
        public static Sprite Sky(float size, float ppu)
        {
            var p = new Painter(new Rect(0, 0, size, RoadTop + 4f));
            Color top = C("#7CC4E8"), bottom = C("#FFE9B8");
            const int bands = 24;
            for (int i = 0; i < bands; i++)
                p.Rectangle(0, i * (RoadTop + 4f) / bands, size, (RoadTop + 4f) / bands + 1f, Color.Lerp(top, bottom, i / (bands - 1f)));
            p.Circle(400f, 86f, 30f, C("#FFF0BD"));
            p.Circle(400f, 86f, 22f, C("#FFF7D9"));
            foreach (var (x, y) in new[] { (90f, 70f), (250f, 46f) })
            {
                p.Outlined(C("#FFFFFF", 0.6f), 2f, () =>
                {
                    p.Ellipse(x, y, 26f, 11f, Color.white);
                    p.Ellipse(x + 18f, y - 6f, 16f, 10f, Color.white);
                    p.Ellipse(x - 16f, y - 3f, 14f, 8f, Color.white);
                });
            }
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// The drawn sky, Resources/Places/getaway-sky: as tall as the painted one (down to the road) and centred,
        /// its sides past the field hidden by the curtains. Null when there is none.
        /// </summary>
        public static Sprite DrawnSky(float size, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/getaway-sky");
            if (texture == null) return null;
            float height = RoadTop + 4f, width = Mathf.Max(size, height * texture.width / texture.height);
            return Drawn("sky", (size - width) / 2f, height, width, ppu);
        }

        /// <summary>How wide one drawn tile of the far and near hills is, and the line they stand on (behind the road).</summary>
        public const float FarHillsWidth = 640f, NearHillsWidth = 720f, HillsBottom = RoadTop + 6f;

        /// <summary>Where the asphalt lies in getaway-road, as shares of the picture's height from the top.</summary>
        public const float RoadPictureTop = 0.078f, RoadPictureBottom = 0.722f;

        /// <summary>One tile of the drawn far or near hills (getaway-hills-far, -near) from x = 0; null when missing.</summary>
        public static Sprite DrawnHills(bool far, float ppu) =>
            Drawn(far ? "hills-far" : "hills-near", 0f, HillsBottom, far ? FarHillsWidth : NearHillsWidth, ppu);

        /// <summary>
        /// One tile of the drawn road (getaway-road) from x = 0, sized so its asphalt lies between RoadTop and
        /// RoadBottom (its grass edge above, the verge below), and how wide it is; null when missing.
        /// </summary>
        public static Sprite DrawnRoad(float ppu, out float width)
        {
            width = 0f;
            var texture = Resources.Load<Texture2D>("Places/getaway-road");
            if (texture == null) return null;
            float height = (RoadBottom - RoadTop) / (RoadPictureBottom - RoadPictureTop);
            width = height * texture.width / texture.height;
            return Drawn("road", 0f, RoadTop - RoadPictureTop * height + height, width, ppu);
        }

        /// <summary>How many tiles a band needs so it still covers the field after sliding one period (two tiles).</summary>
        public static int BandTiles(float tileWidth, float fieldSize) => 2 + Mathf.CeilToInt(fieldSize / tileWidth);

        /// <summary>A band of hills twice the field wide that repeats, so it can scroll by forever.</summary>
        public static Sprite Hills(float size, float baseY, float height, Color colour, int seed, float ppu)
        {
            float wide = size * 2f;
            var p = new Painter(new Rect(0, baseY - height, wide, RoadTop + 6f - (baseY - height)));
            var points = new System.Collections.Generic.List<Vector2>();
            for (float x = 0; x <= wide; x += 8f)
            {
                // Whole numbers of waves across one field width, so the two halves join.
                float t = x / size * Mathf.PI * 2f;
                float y = baseY - height * (0.55f + 0.3f * Mathf.Sin(t * 2f + seed) + 0.15f * Mathf.Sin(t * 3f + seed * 2f));
                points.Add(new Vector2(x, y));
            }
            points.Add(new Vector2(wide, RoadTop + 6f));
            points.Add(new Vector2(0, RoadTop + 6f));
            p.Polygon(colour, points.ToArray());
            var shade = colour * 0.85f;
            shade.a = 1f;
            for (int i = 0; i < 14; i++)
            {
                float x = (i * 67f + seed * 31f) % wide, y = baseY - height * 0.2f + (i % 3) * 8f;
                p.Ellipse(x, y, 10f, 6f, shade);   // bushes
            }
            return p.ToSprite(ppu);
        }

        /// <summary>The road with its verge, and the dashes (two field widths, for scrolling).</summary>
        public static Sprite Road(float size, float ppu)
        {
            var p = new Painter(new Rect(0, RoadTop, size, size - RoadTop));
            p.Rectangle(0, RoadTop, size, RoadBottom - RoadTop, C("#57505A"));
            p.Rectangle(0, RoadTop, size, 4f, C("#4A2A20", 0.5f));
            p.Rectangle(0, RoadBottom, size, size - RoadBottom, C("#D8C3A0"));
            for (int i = 0; i < 30; i++) p.Circle((i * 53f) % size, RoadBottom + 10f + (i % 4) * 7f, 2f, C("#BFA57E"));
            return p.ToSprite(ppu);
        }

        public static Sprite Dashes(float size, float ppu)
        {
            var p = new Painter(new Rect(0, 376f, size * 2f, 8f));
            for (float x = 0; x < size * 2f; x += 80f) p.RoundRect(x, 377f, 44f, 6f, 3f, C("#FFE6A6"));
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// A drawn Getaway picture, Resources/Places/getaway-(name), placed like the painted ones (its origin at
        /// the field's corner): from x = left, standing on y = bottom, width wide. Null when there is none.
        /// </summary>
        public static Sprite Drawn(string name, float left, float bottom, float width, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/getaway-" + name);
            if (texture == null) return null;
            float height = width * texture.height / texture.width;
            var area = new Rect(left, bottom - height, width, height);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(-area.xMin / area.width, 1f + area.yMin / area.height), texture.width / (width / ppu));
        }

        /// <summary>A drawn Getaway picture, centred, width wide; null when there is none.</summary>
        public static Sprite Drawn(string name, float width, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/getaway-" + name);
            return texture == null ? null : Drawn(name, -width / 2f, width * texture.height / texture.width / 2f, width, ppu);
        }

        /// <summary>A straw bale, centred.</summary>
        public static Sprite Bale(float ppu)
        {
            var p = new Painter(new Rect(-21, -15, 42, 30));
            p.Outlined(Ink, 2.5f, () => p.RoundRect(-17, -11, 34, 22, 4f, C("#EEBF4D")));
            for (int i = 0; i < 6; i++) p.Line(-13 + i * 5.5f, -8 + (i % 2) * 3f, -10 + i * 5.5f, 6 - (i % 2) * 3f, 1.3f, C("#C18C28"));
            p.Line(-17, -2, 17, -2, 1.6f, C("#A56B45"));
            p.Line(-17, 4, 17, 4, 1.6f, C("#A56B45"));
            return p.ToSprite(ppu);
        }

        /// <summary>A wheel with a yellow hub and a cross of spokes, centred, to spin.</summary>
        public static Sprite Wheel(float r, float ppu)
        {
            var p = new Painter(new Rect(-r - 3, -r - 3, r * 2 + 6, r * 2 + 6));
            p.Outlined(Ink, 2.5f, () => p.Circle(0, 0, r, C("#2F2A31")));
            p.Outlined(Ink, 2f, () => p.Circle(0, 0, r * 0.48f, C("#FFD34D")));
            p.Line(-r * 0.4f, 0, r * 0.4f, 0, 2.2f, Ink);
            p.Line(0, -r * 0.4f, 0, r * 0.4f, 2.2f, Ink);
            return p.ToSprite(ppu);
        }

        static void Heart(Painter p, float x, float y, float s, Color colour)
        {
            p.Circle(x - 4f * s, y - 2f * s, 4.6f * s, colour);
            p.Circle(x + 4f * s, y - 2f * s, 4.6f * s, colour);
            p.Triangle(new Vector2(x - 8.4f * s, y), new Vector2(x + 8.4f * s, y), new Vector2(x, y + 9f * s), colour);
        }

        /// <summary>The rescuer's pickup, without its wheels: wooden sides on the bed, a teal cab with a heart.</summary>
        public static Sprite Pickup(float ppu)
        {
            var p = new Painter(new Rect(130, 222, 345, 160));
            var teal = C("#1F9A94");
            p.Outlined(Ink, 2.5f, () => p.RoundRect(140, 362, 326, 12, 4f, C("#3E4A50")));   // chassis
            p.Outlined(Ink, 2.5f, () =>
            {
                p.Polygon(teal, new Vector2(BedFront + 2f, 368), new Vector2(BedFront + 2f, 262), new Vector2(350, 236), new Vector2(392, 232),
                    new Vector2(412, 248), new Vector2(422, 282), new Vector2(454, 288), new Vector2(466, 302), new Vector2(466, 368));
            });
            p.Rectangle(BedFront + 3f, 344, 129, 22, C("#17736F"));
            p.Outlined(Ink, 2f, () => p.Polygon(C("#D8F3FA"), new Vector2(350, 284), new Vector2(354, 248), new Vector2(390, 244), new Vector2(406, 284)));
            // The rescuer at the wheel.
            p.Outlined(Ink, 2f, () =>
            {
                p.Circle(378, 268, 12f, C("#F0C3A0"));
                p.Arc(378, 266, 12f, 6f, Mathf.PI, Mathf.PI * 2f, C("#C7682E"));
            });
            p.Circle(382, 266, 1.6f, Ink);
            p.Outlined(Ink, 2f, () => Heart(p, 392, 316, 1.4f, C("#FFD34D")));
            p.Outlined(Ink, 2f, () => p.Circle(459, 312, 7f, C("#FFF3BD")));   // headlight
            // The wooden sides of the bed, in front of whatever is in it.
            p.Outlined(Ink, 2.5f, () =>
            {
                p.Rectangle(BedBack - 4f, 322, BedFront - BedBack + 6f, 21, C("#BF7C4C"));
                p.Rectangle(BedBack - 4f, 343, BedFront - BedBack + 6f, 21, C("#A9683F"));
            });
            foreach (float x in new[] { BedBack - 6f, 240f, BedFront - 8f })
                p.Outlined(Ink, 2f, () => p.Rectangle(x, 314, 12, 54, C("#8A5231")));
            for (int i = 0; i < 6; i++) p.Line(BedBack + 14f + i * 30f, 332 + (i % 2) * 21f, BedBack + 34f + i * 30f, 332 + (i % 2) * 21f, 1.6f, C("#8A5231"));
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// The farmer's brown pickup, its front at x = 0, without wheels or the farmer: open at the top, so the
        /// farmer at the wheel shows over the door, behind a little windscreen.
        /// </summary>
        public static Sprite FarmerPickup(float ppu)
        {
            var p = new Painter(new Rect(-172, 318, 180, 84));
            var brown = C("#8B5A3C");
            p.Outlined(Ink, 2.5f, () => p.Line(-16, 352, -30, 326, 3f, C("#3E4A50")));   // windscreen frame
            p.Outlined(Ink, 2f, () => p.Polygon(C("#BFE6F2", 0.55f), new Vector2(-17, 350), new Vector2(-29, 328), new Vector2(-24, 328), new Vector2(-12, 350)));
            p.Outlined(Ink, 2.5f, () =>
            {
                p.Rectangle(-166, 352, 98, 40, brown);
                p.Polygon(brown, new Vector2(-70, 392), new Vector2(-70, 350), new Vector2(-12, 350), new Vector2(2, 358), new Vector2(2, 392));
            });
            p.Rectangle(-166, 352, 98, 6, C("#6E4430"));
            p.Outlined(Ink, 2f, () => p.Circle(-2, 368, 5f, C("#FFE6A6")));
            p.Line(-160, 374, -76, 374, 1.6f, C("#6E4430"));
            p.Line(-68, 372, -18, 372, 1.6f, C("#6E4430"));   // the door
            return p.ToSprite(ppu);
        }

        /// <summary>The filmmaker's yellow car, its front at x = 0, with her and her camera at the window.</summary>
        public static Sprite FilmCar(float ppu)
        {
            var p = new Painter(new Rect(-118, 286, 128, 64));
            p.Outlined(Ink, 2.5f, () =>
                p.Polygon(C("#E6B84A"), new Vector2(-112, 344), new Vector2(-114, 326), new Vector2(-98, 322), new Vector2(-72, 304),
                    new Vector2(-30, 302), new Vector2(-10, 320), new Vector2(2, 326), new Vector2(2, 344)));
            p.Outlined(Ink, 2f, () => p.Polygon(C("#BFE6F2"), new Vector2(-66, 320), new Vector2(-62, 308), new Vector2(-36, 307), new Vector2(-24, 320)));
            p.Outlined(Ink, 2f, () =>
            {
                p.Circle(-50, 313, 7f, C("#F0C3A0"));
                p.Arc(-50, 312, 7f, 4f, Mathf.PI, Mathf.PI * 2f, C("#2F2A31"));
            });
            // A big camera held out of the window towards the truck.
            p.Outlined(Ink, 2f, () =>
            {
                p.RoundRect(-44, 296, 22, 14, 3f, C("#3E4A50"));
                p.Circle(-20, 303, 6f, C("#8FB2BD"));
            });
            p.Outlined(Ink, 2f, () => p.Circle(-6, 332, 4f, C("#FFE6A6")));
            return p.ToSprite(ppu);
        }

        /// <summary>A small red dot that blinks while she films.</summary>
        public static Sprite Dot(Color colour, float r, float ppu)
        {
            var p = new Painter(new Rect(-r - 2, -r - 2, r * 2 + 4, r * 2 + 4));
            p.Outlined(Ink, 1.5f, () => p.Circle(0, 0, r, colour));
            return p.ToSprite(ppu);
        }

        /// <summary>The time bar's frame, with a little flag at the end (the Town), and its fill, both from the left.</summary>
        public static Sprite BarFrame(float width, float ppu)
        {
            var p = new Painter(new Rect(-4, -4, width + 24, 22));
            p.Outlined(Ink, 2.5f, () => p.RoundRect(0, 0, width, 14, 7f, C("#FFFAF0")));
            p.Line(width + 8f, -2f, width + 8f, 16f, 2f, Ink);
            p.Outlined(Ink, 1.5f, () => p.Triangle(new Vector2(width + 9f, -2f), new Vector2(width + 18f, 2f), new Vector2(width + 9f, 6f), C("#3F9D4B")));
            return p.ToSprite(ppu);
        }

        public static Sprite BarFill(float width, float ppu)
        {
            var p = new Painter(new Rect(0, 0, width, 8));
            p.RoundRect(0, 0, width, 8, 4f, Color.white);
            return p.ToSprite(ppu);
        }
    }
}
