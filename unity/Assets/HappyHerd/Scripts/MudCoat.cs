using UnityEngine;

namespace HappyHerd
{
    /// <summary>Mud on someone's legs and belly, with a few dabs higher up, so that her face and her own colour stay.</summary>
    public static class MudCoat
    {
        static Material muddy;
        static MaterialPropertyBlock block;
        static readonly int Body = Shader.PropertyToID("_Body"), Mud = Shader.PropertyToID("_Mud");

        /// <param name="plain">What the picture is drawn with while it is clean.</param>
        public static void Show(SpriteRenderer picture, Material plain, float amount)
        {
            if (muddy == null && amount > 0f)
            {
                var shader = Resources.Load<Shader>("Shaders/Muddy");
                if (shader == null) return;
                muddy = new Material(shader);
            }
            bool on = amount > 0.01f && picture.sprite != null;
            if (!on)
            {
                if (muddy != null && picture.sharedMaterial == muddy) { picture.SetPropertyBlock(null); picture.sharedMaterial = plain; }
                return;
            }
            picture.sharedMaterial = muddy;
            block ??= new MaterialPropertyBlock();
            picture.GetPropertyBlock(block);
            var b = picture.bounds;
            // Mirrored with her, so the dabs stay on the same places of her body.
            float way = picture.transform.lossyScale.x < 0f != picture.flipX ? -1f : 1f;
            block.SetVector(Body, new Vector4(b.center.x, b.min.y, b.size.x * way, b.size.y));
            block.SetFloat(Mud, amount);
            picture.SetPropertyBlock(block);
        }
    }
}
