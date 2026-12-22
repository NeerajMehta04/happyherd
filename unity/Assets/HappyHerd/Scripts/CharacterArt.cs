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

        static Sprite Make(Texture2D texture, float height, float feet) =>
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, feet / height),
                texture.height * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);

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
            var source = Resources.Load<Texture2D>("Characters/sow-calm");
            if (source == null || !source.isReadable) return null;
            const float skinLight = 0.74f;   // brightness of the sow's plain pink
            var pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                bool skin = c.a > 0f && c.r > 0.55f && c.r - c.g > 0.05f && c.b > c.g * 0.82f;
                if (!skin) continue;
                float light = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / skinLight;
                pixels[i] = new Color(coat.r * light, coat.g * light, coat.b * light, c.a);
            }
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return Make(texture, height, feet);
        }
    }
}
