using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace HappyHerd
{
    /// <summary>
    /// Draws a standing pig with bones: the one drawing all moods and coats share lies on a fine net, and the shader
    /// "Pig Body" moves its points the way a <see cref="PigMotion"/> says. The drawing itself is not changed.
    /// </summary>
    public class PigBody
    {
        // Close together where there is something to bend: her legs below and her eyes above.
        const int Columns = 40, Rows = 38;

        static Shader shader;
        static readonly HashSet<EntityId> netted = new HashSet<EntityId>();
        static readonly int Cell = Shader.PropertyToID("_Cell"), Across = Shader.PropertyToID("_Across"), Up = Shader.PropertyToID("_Up"),
            LegsId = Shader.PropertyToID("_Legs"), EarsId = Shader.PropertyToID("_Ears"), HeadId = Shader.PropertyToID("_Head"),
            LowId = Shader.PropertyToID("_Low"), MudId = Shader.PropertyToID("_Mud"), Main = Shader.PropertyToID("_MainTex");

        readonly SpriteRenderer picture;
        readonly Material plain;
        Material bones;

        public PigBody(SpriteRenderer picture)
        {
            this.picture = picture;
            plain = picture.sharedMaterial;
        }

        /// <summary>Shows the picture as it is, perhaps with mud on it: for the poses that have drawings of their own.</summary>
        public void Flat(float mud = 0f)
        {
            if (bones != null && picture.sharedMaterial == bones) { picture.SetPropertyBlock(null); picture.sharedMaterial = plain; }
            MudCoat.Show(picture, plain, mud);
        }

        /// <param name="cut">The share of her, from below, that is missing in this picture (under water or in mud).</param>
        /// <param name="right">How far right of the picture's middle she stands, in heights (the caped pictures are wider).</param>
        /// <param name="blinks">Her eyes are open in this picture, where the calm face has them.</param>
        public void Bend(PigMotion motion, float mud = 0f, float cut = 0f, float right = 0f, bool blinks = true)
        {
            var sprite = picture.sprite;
            if (shader == null) shader = Resources.Load<Shader>("Shaders/PigBody");
            if (shader == null || sprite == null) { Flat(mud); return; }
            Net(sprite);
            // A material each: Unity can mix up sprites that share one of their own.
            if (bones == null) bones = new Material(shader) { hideFlags = HideFlags.DontSave };
            bones.SetTexture(Main, sprite.texture);
            if (picture.sharedMaterial != bones) { picture.SetPropertyBlock(null); picture.sharedMaterial = bones; }

            var area = sprite.rect;
            float whole = area.height / (1f - cut), w = sprite.texture.width, h = sprite.texture.height;
            bones.SetVector(Cell, new Vector4((area.center.x + right * whole) / w, (area.yMax - whole) / h, w / whole, h / whole));
            var at = picture.transform;
            var scale = at.lossyScale;
            float tall = whole / sprite.pixelsPerUnit;
            bones.SetVector(Across, at.right * (tall * scale.x * (picture.flipX ? -1f : 1f)));
            bones.SetVector(Up, at.up * (tall * scale.y));
            bones.SetVector(LegsId, motion.Legs);
            var ears = motion.Ears;
            if (!blinks) ears.w = 0f;
            bones.SetVector(EarsId, ears);
            bones.SetVector(HeadId, motion.Head);
            bones.SetVector(LowId, new Vector4(motion.Low, cut, 0f, 0f));
            bones.SetFloat(MudId, mud);
        }

        /// <summary>Who she belongs to is gone from the field.</summary>
        public void Dispose() { if (bones != null) Object.Destroy(bones); }

        /// <summary>A picture is a flat card of two triangles; this lays a net over it that can bend.</summary>
        static void Net(Sprite sprite)
        {
            if (!netted.Add(sprite.GetEntityId())) return;
            var area = sprite.rect;
            int count = (Columns + 1) * (Rows + 1);
            using var points = new NativeArray<Vector3>(count, Allocator.Temp);
            using var on = new NativeArray<Vector2>(count, Allocator.Temp);
            var places = points; var spots = on;
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Columns; x++)
                {
                    var at = new Vector2(area.width * x / Columns, area.height * Mathf.Pow(y / (float)Rows, 1.35f));
                    places[y * (Columns + 1) + x] = (at - sprite.pivot) / sprite.pixelsPerUnit;
                    spots[y * (Columns + 1) + x] = new Vector2((area.x + at.x) / sprite.texture.width, (area.y + at.y) / sprite.texture.height);
                }
            using var net = new NativeArray<ushort>(Columns * Rows * 6, Allocator.Temp);
            var corners = net;
            int n = 0;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * (Columns + 1) + x, b = a + Columns + 1;
                    corners[n++] = (ushort)a; corners[n++] = (ushort)b; corners[n++] = (ushort)(a + 1);
                    corners[n++] = (ushort)(a + 1); corners[n++] = (ushort)b; corners[n++] = (ushort)(b + 1);
                }
            sprite.SetVertexCount(count);
            sprite.SetVertexAttribute(VertexAttribute.Position, points);
            sprite.SetVertexAttribute(VertexAttribute.TexCoord0, on);
            sprite.SetIndices(net);
        }
    }
}
