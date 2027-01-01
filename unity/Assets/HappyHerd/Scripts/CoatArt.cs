using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Paints a drawn pig in a breed's real colours. The drawing itself never changes: only her pink skin takes the
    /// coat, its markings and the parts with a colour of their own, keeping the picture's light and shade. Every
    /// pixel is painted for itself, and the edges of the markings are soft and hair-fine.
    /// </summary>
    public static class CoatArt
    {
        /// <summary>Brightness and redness of the sow's plain pink.</summary>
        const float SkinLight = 0.74f, SkinRed = 0.27f;
        /// <summary>Half the width over which a marking fades into the coat (of the picture's height).</summary>
        const float Soft = 0.006f;
        /// <summary>The flecks sit in little squares this wide, one in most of them, each at its own spot.</summary>
        const float FleckCell = 0.030f;

        /// <summary>A copy of <paramref name="source"/> in <paramref name="pig"/>'s colours, or null when it can't be read.</summary>
        public static Texture2D Paint(Texture2D source, Quest pig, PigLayout layout, string seed, bool readable)
        {
            if (source == null || !source.isReadable) return null;
            int w = source.width, h = source.height;
            var pixels = source.GetPixels32();
            Colour(pixels, (Color32[])pixels.Clone(), w, h, 0, h, pig, layout, seed);
            return Finish(pixels, w, h, readable);
        }

        /// <summary>
        /// Her walk: the standing picture <paramref name="source"/> with the legs of each picture in
        /// <paramref name="steps"/> below <paramref name="line"/> (a share of the height from the bottom). Her coat is
        /// painted once and only the legs again, so her markings never move as she steps. Null when the pictures don't match.
        /// </summary>
        public static Texture2D[] Walk(Texture2D source, Texture2D[] steps, float line, Quest pig, PigLayout layout, string seed, bool readable = false)
        {
            Texture2D[] walk = null;
            var work = WalkSlowly(source, steps, line, pig, layout, seed, readable, (_, painted) => walk = painted);
            while (work.MoveNext()) { }
            return walk;
        }

        /// <summary>
        /// <see cref="Walk"/> a few rows at a time, one slice each time it is moved on, so it can be spread over many
        /// frames; <paramref name="done"/> gets a way to make the standing picture, and the walking ones.
        /// </summary>
        public static System.Collections.IEnumerator WalkSlowly(Texture2D source, Texture2D[] steps, float line, Quest pig, PigLayout layout,
            string seed, bool readable, System.Action<System.Func<Texture2D>, Texture2D[]> done)
        {
            if (source == null || !source.isReadable) yield break;
            int w = source.width, h = source.height, rows = Mathf.CeilToInt(line * h);
            foreach (var step in steps) if (step == null || !step.isReadable || step.width != w || step.height != h) yield break;
            var drawn = source.GetPixels32();
            var standing = (Color32[])drawn.Clone();
            for (int y = 0; y < h; y += Slice)
            {
                Colour(standing, drawn, w, h, y, Mathf.Min(h, y + Slice), pig, layout, seed);
                yield return null;
            }
            var walk = new Texture2D[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                var legs = steps[i].GetPixels32();
                for (int y = 0; y < rows; y += Slice)
                {
                    Colour(legs, drawn, w, h, y, Mathf.Min(rows, y + Slice), pig, layout, seed);
                    yield return null;
                }
                System.Array.Copy(standing, rows * w, legs, rows * w, (h - rows) * w);
                walk[i] = Finish(legs, w, h, readable);
                yield return null;
            }
            done(() => Finish(standing, w, h, readable), walk);
        }

        /// <summary>
        /// <see cref="Paint"/> one row at a time, one each time it is moved on. A picture that is mostly the same as one
        /// already painted (<paramref name="twin"/>: its drawing and its paint) takes the rows they share from it.
        /// </summary>
        public static System.Collections.IEnumerator PaintSlowly(Texture2D source, Quest pig, PigLayout layout, string seed,
            (Color32[] drawn, Color32[] painted) twin, System.Action<Texture2D, Color32[], Color32[]> done)
        {
            if (source == null || !source.isReadable) yield break;
            int w = source.width, h = source.height;
            var drawn = source.GetPixels32();
            var pixels = (Color32[])drawn.Clone();
            bool paired = twin.drawn != null && twin.drawn.Length == drawn.Length;
            var places = SpotPlaces(pig, layout, seed, drawn, w, h);
            yield return null;
            for (int y = 0; y < h; y++)
            {
                bool same = paired;
                for (int i = y * w; same && i < (y + 1) * w; i++)
                    same = drawn[i].r == twin.drawn[i].r && drawn[i].g == twin.drawn[i].g && drawn[i].b == twin.drawn[i].b && drawn[i].a == twin.drawn[i].a;
                if (same) { System.Array.Copy(twin.painted, y * w, pixels, y * w, w); continue; }
                Colour(pixels, places, w, h, y, y + 1, pig, layout, seed);
                yield return null;
            }
            done(Finish(pixels, w, h, false), drawn, pixels);
        }

        /// <summary>Where her spots are, and the piglets'.</summary>
        static (List<Vector3> hers, List<Vector3> young) SpotPlaces(Quest pig, PigLayout layout, string seed, Color32[] standing, int w, int h)
        {
            float aspect = (float)w / h;
            int hash = Hash(seed);
            return (Spots(pig.pattern, layout, aspect, hash, standing, w, h, false),
                layout.young == null ? null : Spots(pig.pattern, layout, aspect, hash, standing, w, h, true));
        }

        /// <summary>Rows painted in one go when it is spread over frames.</summary>
        const int Slice = 16;

        static Texture2D Finish(Color32[] pixels, int w, int h, bool readable)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, !readable);
            return texture;
        }

        /// <summary>Paints the rows <paramref name="from"/> (counted from the bottom) up to <paramref name="to"/> of <paramref name="pixels"/>.</summary>
        /// <param name="standing">The drawing that places her spots.</param>
        static void Colour(Color32[] pixels, Color32[] standing, int w, int h, int from, int to, Quest pig, PigLayout layout, string seed) =>
            Colour(pixels, SpotPlaces(pig, layout, seed, standing, w, h), w, h, from, to, pig, layout, seed);

        static void Colour(Color32[] pixels, (List<Vector3> hers, List<Vector3> young) places, int w, int h, int from, int to, Quest pig, PigLayout layout, string seed)
        {
            float aspect = (float)w / h;
            int hash = Hash(seed);
            var (spots, youngSpots) = places;
            bool marked = pig.pattern != CoatPattern.Plain, coloured = marked || pig.parts != PigParts.None;
            // Streaks and her snout, tail and eyes have edges of their own: only the rest needs the wave.
            bool wavy = marked && pig.pattern != CoatPattern.Brindled || (pig.parts & (PigParts.Feet | PigParts.HindFeet | PigParts.Belly | PigParts.Blaze)) != 0;
            // Her feet are the only wavy part of a plain pig: above them there is no wave to work out.
            float wavyFrom = marked || (pig.parts & (PigParts.Belly | PigParts.Blaze)) != 0 ? 0f : layout.feet - 0.04f;
            float eyesTop = Mathf.Min(layout.leftEye.middle.y - layout.leftEye.half.y, layout.rightEye.middle.y - layout.rightEye.half.y) - 0.02f,
                eyesEnd = Mathf.Max(layout.leftEye.middle.y + layout.leftEye.half.y, layout.rightEye.middle.y + layout.rightEye.half.y) + 0.02f;
            float offset = (hash & 1023) * 0.37f, ink = Mathf.Clamp01((0.36f - pig.coat.grayscale) / 0.12f);

            for (int i = from * w; i < to * w; i++)
            {
                Color c = pixels[i];
                if (c.a <= 0f || c.r - c.g <= 0.05f) continue;
                var p = new Vector2((i % w + 0.5f) / w, 1f - (i / w + 0.5f) / h);
                if (!layout.OnPigs(p)) continue;
                // Her eyes stay as they are drawn: their whites (a little pink too), and the brown and the lines inside.
                float eye = p.y < eyesTop || p.y > eyesEnd ? -1f : Mathf.Max(Inside(layout.leftEye, p, aspect), Inside(layout.rightEye, p, aspect));
                if (eye > -0.012f && c.r > 0.5f && c.r - c.g < 0.14f) continue;
                if (eye > 0f && (c.g < 0.22f || c.b < c.g * 0.82f)) continue;
                // Her tongue and the inside of her mouth are redder than any skin.
                float mouth = Inside(layout.mouth, p, aspect);
                if (mouth > 0.02f || mouth > 0f && (c.r - c.g > 0.33f || c.r < 0.62f)) continue;
                // On a black pig the drawing's red-brown lines turn nearly black with her.
                if (ink > 0f && c.b > c.g * 0.6f) c = Color.Lerp(c, new Color(c.r * 0.38f, c.g * 0.75f, c.b * 0.85f, c.a), ink * Mathf.Clamp01((0.6f - c.r) / 0.15f));
                float skin = Skin(pixels[i]);
                if (skin <= 0f) { pixels[i] = c; continue; }
                Color drawn = pixels[i];

                Color colour = pig.coat;
                bool young = layout.OnYoung(p);
                if (coloured)
                {
                    // A slow wave and hair-fine tufts, so no edge is a cut line.
                    float wave = !wavy || p.y < wavyFrom ? 0f : (Mathf.PerlinNoise(p.x * aspect * 13f + offset, p.y * 13f) - 0.5f) * 0.030f
                               + (Mathf.PerlinNoise(p.x * aspect * 95f + offset, p.y * 45f) - 0.5f) * 0.014f;
                    if (marked)
                    {
                        float amount = young
                            ? MarkedYoung(pig.pattern, layout, p, aspect, wave, youngSpots, hash, out bool second)
                            : Marked(pig.pattern, layout, p, aspect, wave, spots, hash, out second);
                        if (amount > 0f) colour = Color.Lerp(colour, second && pig.marks2.a > 0f ? pig.marks2 : pig.marks, amount);
                    }
                    if (pig.parts != PigParts.None && !young)
                    {
                        float amount = Part(pig.parts, layout, p, aspect, wave);
                        if (amount > 0f) colour = Color.Lerp(colour, pig.partColour, amount);
                    }
                }
                // Bare skin where the drawing blushes: her snout, inner ears and cheeks.
                if (pig.skin.a > 0f && colour.grayscale > 0.6f)
                    colour = Color.Lerp(colour, new Color(pig.skin.r, pig.skin.g, pig.skin.b), Mathf.SmoothStep(0f, 1f, (drawn.r - drawn.g - SkinRed) / 0.14f) * pig.skin.a);

                pixels[i] = Color.Lerp(c, Shade(colour, (drawn.r * 0.3f + drawn.g * 0.59f + drawn.b * 0.11f) / SkinLight, c.a), skin);
            }
        }

        /// <summary>How much of a pixel is her skin: all of it, or part where the drawing's lines fade into it.</summary>
        static float Skin(Color c)
        {
            if (c.a <= 0f || c.r - c.g <= 0.05f || c.b <= c.g * 0.82f) return 0f;
            return Mathf.Clamp01((c.r - 0.36f) / 0.19f);
        }

        /// <summary>
        /// A coat in the drawing's light and shade. Dark coats get a little extra light and shade, so her snout and
        /// smile still show; pale ones leave room for their highlights.
        /// </summary>
        static Color Shade(Color coat, float light, float alpha)
        {
            float dark = Mathf.Clamp01(1f - coat.grayscale / 0.45f) * 0.30f * (light - 0.92f);
            float room = 1f / Mathf.Max(1f, Mathf.Max(coat.r, Mathf.Max(coat.g, coat.b)) * 1.06f);
            return new Color(Mathf.Clamp01(coat.r * light * room + dark), Mathf.Clamp01(coat.g * light * room + dark),
                Mathf.Clamp01(coat.b * light * room + dark), alpha);
        }

        /// <summary>1 well inside an edge, 0 outside it, fading over <see cref="Soft"/>.</summary>
        static float Edge(float inside) => Mathf.SmoothStep(0f, 1f, (inside + Soft) / (2f * Soft));

        /// <summary>How far inside an oval a point is (of the picture's height; negative outside).</summary>
        static float Inside(PigLayout.Oval oval, Vector2 p, float aspect)
        {
            if (oval.half.x <= 0f) return -1f;
            float x = (p.x - oval.middle.x) * aspect / oval.half.x, y = (p.y - oval.middle.y) / oval.half.y;
            return (1f - Mathf.Sqrt(x * x + y * y)) * Mathf.Min(oval.half.x, oval.half.y);
        }

        static float Marked(CoatPattern pattern, PigLayout layout, Vector2 p, float aspect, float wave, List<Vector3> spots, int hash, out bool second)
        {
            second = false;
            switch (pattern)
            {
                case CoatPattern.Band:
                    // Its edges bend round her body, and her head is in front of it.
                    float along = Mathf.Clamp01((p.y - layout.band.yMin) / layout.band.height) * 2f - 1f;
                    float bend = 0.035f * (1f - along * along);
                    float inside = Mathf.Min((p.x - layout.band.xMin) * aspect, (layout.band.xMax + bend - p.x) * aspect);
                    inside = Mathf.Min(inside, Mathf.Min(p.y - layout.band.yMin, layout.band.yMax - p.y)) + wave;
                    return Edge(Mathf.Min(inside, -Mathf.Max(Inside(layout.head, p, aspect), Inside(layout.ear, p, aspect))));
                case CoatPattern.Face:
                    return Edge(Inside(layout.face, p, aspect) + wave * 1.4f);
                case CoatPattern.Spots: case CoatPattern.Patches:
                    return Edge(Nearest(spots, p, aspect, out second) + wave * (pattern == CoatPattern.Patches ? 1.8f : 1f));
                case CoatPattern.Brindled: return Streaks(layout, p, aspect, hash, out second);
                case CoatPattern.BellyFlecks: return Fleck(p, aspect, hash, out second) * Edge(Inside(layout.belly, p, aspect) + wave);
                default: return 0f;
            }
        }

        /// <summary>The piglets' markings: the same kind as their mother's, but each their own and small.</summary>
        static float MarkedYoung(CoatPattern pattern, PigLayout layout, Vector2 p, float aspect, float wave, List<Vector3> spots, int hash, out bool second)
        {
            second = false;
            switch (pattern)
            {
                case CoatPattern.Band: return Edge(Mathf.Min(p.y - layout.youngBelt.x, layout.youngBelt.y - p.y) + wave * 0.6f);
                case CoatPattern.Spots: case CoatPattern.Patches: return Edge(Nearest(spots, p, aspect, out second) + wave * 0.5f);
                case CoatPattern.Brindled: return Streaks(layout, p, aspect, hash, out second);
                default: return 0f;
            }
        }

        /// <summary>How far inside the nearest spot a point is, and whether that spot has the second colour.</summary>
        static float Nearest(List<Vector3> spots, Vector2 p, float aspect, out bool second)
        {
            float most = -1f;
            second = false;
            for (int i = 0; i < spots.Count; i++)
            {
                float dx = (p.x - spots[i].x) * aspect, dy = p.y - spots[i].y;
                float d = spots[i].z - Mathf.Sqrt(dx * dx + dy * dy);
                if (d > most) { most = d; second = i % 2 == 1; }
            }
            return most;
        }

        static float Part(PigParts parts, PigLayout layout, Vector2 p, float aspect, float wave)
        {
            float most = 0f;
            void Add(float amount) { if (amount > most) most = amount; }
            // The drawing's own line runs round her snout, so its edge needs no wave.
            if ((parts & PigParts.Snout) != 0) 
            {
                // Egg-shaped: narrower at the top.
                var egg = layout.snout;
                egg.half.x *= 1f + 0.14f * Mathf.Clamp((p.y - egg.middle.y) / Mathf.Max(egg.half.y, 0.001f), -1f, 1f);
                Add(Edge(Inside(egg, p, aspect)));
            }
            if ((parts & PigParts.Feet) != 0 || (parts & PigParts.HindFeet) != 0 && p.x > layout.hind)
            {
                if (layout.hooves == null) Add(Edge(p.y - layout.feet + wave));
                // Her chin may lie as low as her feet, in front of them.
                else foreach (var hoof in layout.hooves) Add(Edge(Mathf.Min(Inside(hoof, p, aspect) + wave, -Inside(layout.head, p, aspect))));
            }
            if ((parts & PigParts.TailTip) != 0) Add(Edge(layout.tailRadius - new Vector2((p.x - layout.tail.x) * aspect, p.y - layout.tail.y).magnitude));
            if ((parts & PigParts.Belly) != 0) Add(Edge(Inside(layout.belly, p, aspect) + wave));
            if ((parts & PigParts.Blaze) != 0 && p.y < layout.snout.middle.y)
            {
                // Narrow between her eyes, wider down to her snout, ending on her brow.
                float top = layout.face.middle.y - layout.face.half.y * 0.95f, down = Mathf.InverseLerp(top, layout.snout.middle.y, p.y);
                float middle = Mathf.Lerp(layout.face.middle.x, layout.snout.middle.x, down * down);
                Add(Edge(Mathf.Min(Mathf.Lerp(0.030f, 0.085f, down * down) * Mathf.Sqrt(Mathf.Clamp01((p.y - top) / 0.09f)) - Mathf.Abs(p.x - middle) * aspect, p.y - top) + wave));
            }
            if ((parts & PigParts.EyeRims) != 0)
                Add(0.7f * Mathf.SmoothStep(0f, 1f, 1f + Mathf.Max(Inside(layout.leftEye, p, aspect), Inside(layout.rightEye, p, aspect)) / 0.016f));
            return most;
        }

        /// <summary>
        /// Broad streaks running down her body with long, hairy edges; <paramref name="second"/> is her grizzled face,
        /// where the two colours mix hair by hair.
        /// </summary>
        static float Streaks(PigLayout layout, Vector2 p, float aspect, int hash, out bool second)
        {
            second = false;
            // Her tail is black, like the rest of her under the streaks.
            if (new Vector2((p.x - layout.tail.x) * aspect, p.y - layout.tail.y).magnitude < layout.tailRadius * 1.1f) return 0f;
            float x = p.x * aspect + (hash & 1023) * 0.37f, y = p.y;
            // Single hairs, long and slanting a little.
            float hair = Mathf.PerlinNoise((x + y * 0.25f) * 110f, y * 16f) - 0.5f;
            float band = Mathf.PerlinNoise((x + 0.05f * Mathf.Sin(y * 9f)) * 8.5f, y * 2.4f + 7f) - 0.52f;
            float streak = Mathf.SmoothStep(0f, 1f, (band + hair * 0.42f + 0.07f) / 0.14f) * 0.95f;
            // Grey hairs in the middle of her face, thinning out towards its edge.
            float grey = Mathf.SmoothStep(0f, 1f, (Inside(layout.face, p, aspect) - 0.02f) / 0.16f + hair * 1.7f - 0.35f) * 0.62f;
            second = grey > streak * 0.5f;
            return second ? grey : streak;
        }

        /// <summary>One small fleck in most squares of a fine grid, each its own size and place.</summary>
        static float Fleck(Vector2 p, float aspect, int hash, out bool second)
        {
            float x = p.x * aspect / FleckCell, y = p.y / FleckCell;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            uint n = (uint)(cx * 73856093 ^ cy * 19349663 ^ hash * 83492791);
            n ^= n >> 13; n *= 0x5bd1e995; n ^= n >> 15;
            second = (n & 7) < 3;
            if ((n >> 3 & 15) > 11) return 0f;
            float radius = 0.10f + 0.17f * (n >> 7 & 255) / 255f;
            float fx = Mathf.Lerp(radius, 1f - radius, (n >> 15 & 255) / 255f), fy = Mathf.Lerp(radius, 1f - radius, (n >> 23 & 255) / 255f);
            float dx = x - cx - fx, dy = (y - cy - fy) * 0.8f;
            return Mathf.SmoothStep(0f, 1f, (radius - Mathf.Sqrt(dx * dx + dy * dy)) / 0.09f);
        }

        /// <summary>
        /// The spots of a spotted coat: x, y (fractions of the picture) and radius (of its height). Each lands on her,
        /// clear of the others, and her snout and eyes stay clean (a patch may lie over an eye).
        /// </summary>
        static List<Vector3> Spots(CoatPattern pattern, PigLayout layout, float aspect, int hash, Color32[] pixels, int w, int h, bool young)
        {
            var spots = new List<Vector3>();
            bool patches = pattern == CoatPattern.Patches;
            if (!patches && pattern != CoatPattern.Spots) return spots;
            int count = patches ? 6 : 9;
            float small = patches ? 0.07f : 0.022f, big = patches ? 0.12f : 0.048f;
            if (young) { count = 9; small = 0.014f; big = 0.026f; }
            var random = new System.Random(young ? hash + 1 : hash);
            for (int tries = 0; tries < (young ? 3000 : 400) && spots.Count < count; tries++)
            {
                var at = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                float radius = Mathf.Lerp(small, big, (float)random.NextDouble());
                if (Skin(pixels[(int)((1f - at.y) * (h - 1)) * w + (int)(at.x * (w - 1))]) < 1f) continue;
                // Hers stay off the piglets, and theirs off her.
                if (layout.young != null && (layout.OnYoung(at) != young || layout.OnYoung(at - new Vector2(0f, radius)) != young || layout.OnYoung(at + new Vector2(0f, radius)) != young)) continue;
                if (Inside(layout.snout, at, aspect) > -radius - 0.02f) continue;
                if (!patches && Mathf.Max(Inside(layout.leftEye, at, aspect), Inside(layout.rightEye, at, aspect)) > -radius - 0.01f) continue;
                bool clear = true;
                foreach (var s in spots)
                    if (new Vector2((s.x - at.x) * aspect, s.y - at.y).magnitude < (s.z + radius) * (patches ? 1.15f : 1.7f)) { clear = false; break; }
                if (clear) spots.Add(new Vector3(at.x, at.y, radius));
            }
            return spots;
        }

        static int Hash(string text)
        {
            int hash = 17;
            foreach (char c in text ?? "") hash = unchecked(hash * 31 + c);
            return hash;
        }
    }
}
