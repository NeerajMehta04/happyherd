using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    public enum Mood { Calm, Happy, Scared, Sleepy, Oink, Sneak, Charge }

    /// <summary>
    /// The drawn characters (pictures in Resources/Characters): loading, the sow's moods and the waddle.
    /// A missing picture returns null, and the caller keeps the code-painted sprite.
    /// </summary>
    public static class CharacterArt
    {
        /// <param name="height">How tall she is drawn, in field pixels.</param>
        /// <param name="feet">How far below the character's position the picture's bottom edge sits.</param>
        public static Sprite Load(string name, float height, float feet)
        {
            var texture = Resources.Load<Texture2D>("Characters/" + name);
            return texture == null ? null : Make(texture, height, feet);
        }

        /// <summary>A sprite of a whole picture, <paramref name="height"/> field pixels tall, standing <paramref name="feet"/> above its bottom.</summary>
        public static Sprite Sized(Texture2D texture, float height, float feet) => Make(texture, height, feet);

        static Sprite Make(Texture2D texture, float height, float feet) =>
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, feet / height),
                texture.height * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);

        /// <summary>
        /// A solid silhouette of <paramref name="sprite"/> grown by <paramref name="width"/> field pixels all
        /// round, drawn just behind it as a light outline so she stands out on a busy floor. It lines up with
        /// the picture (same scale and pivot). Null when the picture can't be read.
        /// </summary>
        public static Sprite Rim(Sprite sprite, float width, Color color)
        {
            var source = sprite == null ? null : sprite.texture;
            if (source == null || !source.isReadable || width <= 0f) return null;
            var area = sprite.textureRect;
            int sx = (int)area.x, sy = (int)area.y, sw = (int)area.width, sh = (int)area.height, stride = source.width;
            int r = Mathf.Max(1, Mathf.RoundToInt(width * sprite.pixelsPerUnit / HappyHerdGame.PixelsPerUnit));
            int w = sw + r * 2, h = sh + r * 2;
            var pixels = source.GetPixels32();
            var alpha = new byte[w * h];
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    alpha[(y + r) * w + x + r] = pixels[(sy + y) * stride + sx + x].a;
            // Grown across, then up and down.
            var across = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte most = 0;
                    for (int k = Mathf.Max(0, x - r), end = Mathf.Min(w - 1, x + r); k <= end; k++)
                        if (alpha[y * w + k] > most) most = alpha[y * w + k];
                    across[y * w + x] = most;
                }
            var outline = new Color32[w * h];
            Color32 ink = color;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte most = 0;
                    for (int k = Mathf.Max(0, y - r), end = Mathf.Min(h - 1, y + r); k <= end; k++)
                        if (across[k * w + x] > most) most = across[k * w + x];
                    outline[y * w + x] = new Color32(ink.r, ink.g, ink.b, (byte)(most * ink.a / 255));
                }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(outline);
            texture.Apply(true, true);
            var pivot = new Vector2((sprite.pivot.x + r) / w, (sprite.pivot.y + r) / h);
            return Sprite.Create(texture, new Rect(0, 0, w, h), pivot, sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>
        /// Where her legs begin in the sow pictures, as a share of the picture's height from the bottom: below it a
        /// walk frame's legs are put under any face (the pictures share one crop, so the bodies line up).
        /// </summary>
        public const float SowLegLine = 0.23f;

        /// <summary>
        /// <paramref name="top"/> with the legs of <paramref name="legs"/>: the two pictures blended over a narrow
        /// band at <paramref name="line"/> (a share of the height from the bottom). Same size and pivot as
        /// <paramref name="top"/>, and readable, so it can have an outline too. Null when either can't be read or
        /// they are not the same size.
        /// </summary>
        public static Sprite WithLegs(Sprite top, Sprite legs, float line)
        {
            if (top == null || legs == null || !top.texture.isReadable || !legs.texture.isReadable) return null;
            var a = top.textureRect; var b = legs.textureRect;
            if ((int)a.width != (int)b.width || (int)a.height != (int)b.height) return null;
            int w = (int)a.width, h = (int)a.height, band = Mathf.Max(2, h / 26);
            var upper = top.texture.GetPixels((int)a.x, (int)a.y, w, h);
            var lower = legs.texture.GetPixels((int)b.x, (int)b.y, w, h);
            float seam = line * h;
            for (int y = 0; y < h; y++)
            {
                // 0 at and above the band's top (her body and face), 1 below it (the walk frame's legs).
                float t = Mathf.Clamp01((seam + band / 2f - y) / band);
                if (t <= 0f) continue;
                for (int x = 0; x < w; x++) upper[y * w + x] = Color.Lerp(upper[y * w + x], lower[y * w + x], t);
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(upper);
            texture.Apply(true, false);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(top.pivot.x / w, top.pivot.y / h), top.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>How a drawn body is stretched (x, y) and lifted (field pixels) at one moment.</summary>
        public struct Pose { public float scaleX, scaleY, lift; }

        /// <summary>
        /// A drawn character's body: upright while walking, rising a little mid-stride and settling with a small
        /// squash as each foot comes down (when the walk frames swap); breathing slowly while standing.
        /// </summary>
        /// <param name="step">The walk's phase; 0 when standing.</param>
        /// <param name="time">Seconds, for the breath.</param>
        public static Pose Gait(float step, float time)
        {
            if (step > 0f)
            {
                float stride = Mathf.Abs(Mathf.Sin(step));          // 0 as a foot comes down, 1 mid-stride
                float land = Mathf.Pow(1f - stride, 4f);
                float y = 1f + 0.015f * stride - 0.035f * land;
                return new Pose { scaleX = 1f / Mathf.Sqrt(y), scaleY = y, lift = 1.5f * stride };
            }
            float breath = Mathf.Sin(time * 2.4f);
            return new Pose { scaleX = 1f - 0.006f * breath, scaleY = 1f + 0.012f * breath, lift = 0f };
        }

        /// <summary>Seconds a turn round takes: the body narrows and fills out again instead of flipping at once.</summary>
        public const float TurnSeconds = 0.14f;

        /// <summary>How wide the body is, <paramref name="since"/> seconds after turning round.</summary>
        public static float Turn(float since) =>
            since >= TurnSeconds ? 1f : 0.8f + 0.2f * Mathf.SmoothStep(0f, 1f, since / TurnSeconds);

        /// <summary>Which of two walk frames shows at this point of a step: they swap each time a foot comes down.</summary>
        public static int WalkFrame(float step) => Mathf.Sin(step) >= 0f ? 0 : 1;

        /// <param name="sneaking">Walking in a dark place.</param>
        /// <param name="charging">Walking while the door can be broken.</param>
        public static Mood SowMood(bool oinking, bool threatened, bool pleased, bool tired, bool sneaking = false, bool charging = false) =>
            oinking ? Mood.Oink : charging ? Mood.Charge : threatened ? Mood.Scared : pleased ? Mood.Happy
            : sneaking ? Mood.Sneak : tired ? Mood.Sleepy : Mood.Calm;

        /// <summary>Which super-pig picture to show: middle, up, middle, down, six a second, so the cape flutters.</summary>
        public static int Flutter(float seconds) => FlutterOrder[(int)(seconds * 6f) % FlutterOrder.Length];

        static readonly int[] FlutterOrder = { 0, 1, 0, 2 };

        /// <summary>The step of a waddle, advanced by the distance walked; standing still resets it.</summary>
        public static float Step(float phase, float distance, float dt) =>
            distance > 0.02f ? phase + Mathf.Min(distance * 0.3f, dt * 16f) : 0f;

        /// <summary>
        /// The calm sow repainted in a friend's coat: the pink skin takes the coat colour and keeps its shading;
        /// eyes, hooves and outline stay as they are.
        /// </summary>
        public static Sprite Coat(Color coat, float height, float feet)
        {
            var texture = Recoat(Resources.Load<Texture2D>("Characters/sow-calm"), coat);
            return texture == null ? null : Make(texture, height, feet);
        }

        /// <summary>
        /// A copy of a drawn pig picture with her pink skin turned to <paramref name="coat"/>, keeping its light and shade.
        /// Null when the picture is missing or can't be read.
        /// </summary>
        public static Texture2D Recoat(Texture2D source, Color coat, bool readable = false) =>
            Recoat(source, new Quest { coat = coat, pattern = CoatPattern.Plain }, PigLayout.Standing, "", readable);

        /// <summary>True for the sow's pink skin in a drawn picture (not her outline, eyes, hooves or the crate).</summary>
        public static bool IsSkin(Color c) => c.a > 0f && c.r > 0.55f && c.r - c.g > 0.05f && c.b > c.g * 0.82f;

        /// <summary>
        /// A copy of a drawn pig picture in a freed pig's breed: her pink skin turned to its coat, with its markings
        /// (spots, a band, white points or face) painted where <paramref name="layout"/> says her parts are, keeping the
        /// picture's light and shade. <paramref name="seed"/> (her name) places her spots, the same every time.
        /// </summary>
        public static Texture2D Recoat(Texture2D source, Quest pig, PigLayout layout, string seed, bool readable = false)
        {
            if (source == null || !source.isReadable) return null;
            const float skinLight = 0.74f;   // brightness of the sow's plain pink
            int w = source.width, h = source.height;
            float aspect = (float)w / h;
            var spots = Spots(pig.pattern, seed);
            var pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                if (!IsSkin(c)) continue;
                float light = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / skinLight;
                var point = new Vector2((i % w + 0.5f) / w, 1f - (i / w + 0.5f) / h);
                var colour = Marked(pig.pattern, layout, point, aspect, spots) ? pig.marks : pig.coat;
                pixels[i] = new Color(Mathf.Clamp01(colour.r * light), Mathf.Clamp01(colour.g * light), Mathf.Clamp01(colour.b * light), c.a);
            }
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, !readable);
            return texture;
        }

        /// <summary>Distance in picture heights, from fractions of the picture (x stretched by its aspect).</summary>
        static float Apart(Vector2 a, Vector2 b, float aspect) => new Vector2((a.x - b.x) * aspect, a.y - b.y).magnitude;

        static bool Marked(CoatPattern pattern, PigLayout layout, Vector2 point, float aspect, List<Vector3> spots)
        {
            switch (pattern)
            {
                case CoatPattern.Band: return layout.band.Contains(point);
                case CoatPattern.Points:
                    return point.y > layout.feet || Apart(point, layout.snout, aspect) < layout.snoutRadius
                        || Apart(point, layout.tail, aspect) < layout.tailRadius;
                case CoatPattern.Face: return Apart(point, layout.face, aspect) < layout.faceRadius;
                case CoatPattern.Spots: case CoatPattern.Patches: case CoatPattern.Speckled:
                    // Her eyes and snout stay clear.
                    if (Apart(point, layout.face, aspect) < layout.faceRadius * 0.6f) return false;
                    foreach (var s in spots)
                        if (Apart(point, new Vector2(s.x, s.y), aspect) < s.z) return true;
                    return false;
                default: return false;
            }
        }

        /// <summary>The spots of a spotted coat: x, y (fractions of the picture) and radius (of its height).</summary>
        static List<Vector3> Spots(CoatPattern pattern, string seed)
        {
            var spots = new List<Vector3>();
            int count = pattern == CoatPattern.Spots ? 14 : pattern == CoatPattern.Patches ? 6 : pattern == CoatPattern.Speckled ? 90 : 0;
            float small = pattern == CoatPattern.Spots ? 0.045f : pattern == CoatPattern.Patches ? 0.10f : 0.012f;
            float big = pattern == CoatPattern.Spots ? 0.075f : pattern == CoatPattern.Patches ? 0.15f : 0.022f;
            int hash = 17;
            foreach (char c in seed ?? "") hash = hash * 31 + c;
            var random = new System.Random(hash);
            for (int i = 0; i < count; i++)
                spots.Add(new Vector3((float)random.NextDouble(), (float)random.NextDouble(), Mathf.Lerp(small, big, (float)random.NextDouble())));
            return spots;
        }
    }
}
