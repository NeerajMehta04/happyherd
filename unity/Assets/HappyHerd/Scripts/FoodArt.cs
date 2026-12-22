using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The drawn food, from Resources/Food (apple, carrot, golden, berries, mushroom, corn), centred where it
    /// lies. A missing picture is null, and the painted one is used instead.
    /// </summary>
    public static class FoodArt
    {
        /// <summary>The longer side of a picture, in food radii. The golden one is a little bigger for its sparkles.</summary>
        public const float Size = 2.7f, GoldenSize = 3.1f;

        public static Sprite Drawn(string name, float radius, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Food/" + name);
            if (texture == null) return null;
            float size = radius * (name == "golden" ? GoldenSize : Size);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                Mathf.Max(texture.width, texture.height) / (size / ppu));
        }

        /// <summary>A soft golden glow behind the drawn golden food (the picture has none, so it keeps a clean edge).</summary>
        public static Sprite Glow(float radius, float ppu)
        {
            float reach = radius + 10f;
            var p = new Painter(new Rect(-reach, -reach, reach * 2f, reach * 2f));
            p.Circle(0, 0, reach, Painter.Hex("#FFF3A0", 0.22f));
            p.Circle(0, 0, radius + 5f, Painter.Hex("#FFE27A", 0.3f));
            return p.ToSprite(ppu);
        }
    }
}
