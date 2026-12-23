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
        /// The same line for the charging picture (its legs reach forward, so the join is right under her chin) and the
        /// caped one (under the knot and most of the cape).
        /// </summary>
        public const float ChargeLegLine = 0.285f, CapeLegLine = 0.15f;
        /// <summary>
        /// How far right and down (in picture pixels) she stands in the wider caped pictures, and how much of the plain
        /// picture's width holds her legs: beyond it hangs the cape.
        /// </summary>
        public const int CapeLegsRight = 28, CapeLegsDown = 1;
        public const float CapeLegsWidth = 0.83f;

        /// <summary>
        /// <paramref name="top"/> with the legs of <paramref name="legs"/>: the two pictures blended over a narrow
        /// band at <paramref name="line"/> (a share of the height from the bottom). Same size and pivot as
        /// <paramref name="top"/>, and readable, so it can have an outline too. Null when either can't be read or
        /// they are not the same size.
        /// </summary>
        public static Sprite WithLegs(Sprite top, Sprite legs, float line) => WithLegs(top, legs, line, 0, 0, 1f);

        /// <summary>The caped picture with a walk frame's legs; the cape itself is left alone.</summary>
        public static Sprite CapedLegs(Sprite caped, Sprite legs) => WithLegs(caped, legs, CapeLegLine, CapeLegsRight, CapeLegsDown, CapeLegsWidth);

        /// <param name="right">How far right the legs go in <paramref name="top"/>, when it is the wider picture.</param>
        /// <param name="down">How far down.</param>
        /// <param name="width">The share of the legs picture's width that is used.</param>
        static Sprite WithLegs(Sprite top, Sprite legs, float line, int right, int down, float width)
        {
            if (top == null || legs == null || !top.texture.isReadable || !legs.texture.isReadable) return null;
            var a = top.textureRect; var b = legs.textureRect;
            int legsWide = (int)b.width;
            bool fits = right == 0 ? (int)a.width == legsWide : right + legsWide <= (int)a.width;
            if (!fits || (int)a.height != (int)b.height) return null;
            int w = (int)a.width, h = (int)a.height, band = Mathf.Max(2, h / 26);
            var upper = top.texture.GetPixels((int)a.x, (int)a.y, w, h);
            var lower = legs.texture.GetPixels((int)b.x, (int)b.y, legsWide, h);
            float seam = line * h;
            for (int y = 0; y < h; y++)
            {
                // 0 at and above the band's top (her body and face), 1 below it (the walk frame's legs).
                float t = Mathf.Clamp01((seam + band / 2f - y) / band);
                if (t <= 0f) continue;
                int from = y + down;   // rows count from the bottom
                for (int x = 0; x < w; x++)
                {
                    int lx = x - right;
                    if (lx >= legsWide * width) break;
                    var leg = lx < 0 || from >= h ? Color.clear : lower[from * legsWide + lx];
                    upper[y * w + x] = Color.Lerp(upper[y * w + x], leg, t);
                }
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
        /// A copy of a drawn pig picture in a freed pig's breed (see <see cref="CoatArt"/>): the same drawing, in her
        /// real coat colours. <paramref name="seed"/> (her quest) places her spots, the same every time.
        /// </summary>
        public static Texture2D Recoat(Texture2D source, Quest pig, PigLayout layout, string seed, bool readable = false) =>
            CoatArt.Paint(source, pig, layout, seed, readable);
    }
}
