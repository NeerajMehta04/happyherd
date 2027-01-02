using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// A standing pig on a page (the title, the road map, a rescue) who breathes, blinks, twitches her ears and walks on
    /// the same bones as the pigs on the field: her drawing lies on a net that the shader "Pig Picture" bends the way her
    /// <see cref="PigMotion"/> says. Without the shader she is simply her picture.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PigPicture : MaskableGraphic
    {
        // Enough for her eyes to shut and her legs to bend, and light enough for a page with seven pigs.
        const int Columns = 34, Rows = 32;

        static Shader shader;
        static readonly int Cell = Shader.PropertyToID("_Cell"), Across = Shader.PropertyToID("_Across"), Up = Shader.PropertyToID("_Up"),
            LegsId = Shader.PropertyToID("_Legs"), EarsId = Shader.PropertyToID("_Ears"), HeadId = Shader.PropertyToID("_Head"), LowId = Shader.PropertyToID("_Low");

        Sprite sprite;
        Material bones;
        bool stands = true;

        public PigMotion Motion { get; private set; } = new PigMotion();
        /// <summary>She walks, and how far she is in her steps: a foot comes down at each whole pi.</summary>
        public bool Walking { get; set; }
        public float Phase { get; set; }

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        /// <param name="own">Gives her a rhythm of her own, so that they don't all blink at once.</param>
        public static PigPicture Make(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, float own = 0f)
        {
            var pig = UiKit.Node(name, parent, x, y, w, h).gameObject.AddComponent<PigPicture>();
            pig.raycastTarget = false;
            pig.sprite = sprite;
            pig.Motion = new PigMotion(own);
            if (shader == null) shader = Resources.Load<Shader>("Shaders/PigPicture");
            if (shader != null) pig.material = pig.bones = new Material(shader) { hideFlags = HideFlags.DontSave };
            pig.Step(0f);
            return pig;
        }

        /// <param name="standing">It is the standing drawing, which has the bones; any other is shown as it is.</param>
        public void Show(Sprite picture, bool standing = true)
        {
            if (sprite == picture && stands == standing) return;
            sprite = picture;
            stands = standing;
            SetAllDirty();
        }

        void Update() => Step(Mathf.Min(Time.unscaledDeltaTime, 0.05f));

        public void Step(float dt)
        {
            Motion.Update(dt, Walking, Phase);
            if (bones == null || sprite == null) return;
            var area = sprite.rect;
            float w = sprite.texture.width, h = sprite.texture.height, tall = Fitted().height;
            bones.SetVector(Cell, new Vector4(area.center.x / w, area.y / h, w / area.height, h / area.height));
            // The canvas moves its pictures' points into its own space before the shader sees them.
            var page = canvas;
            Vector3 across = transform.TransformVector(tall, 0f, 0f), up = transform.TransformVector(0f, tall, 0f);
            bones.SetVector(Across, page != null ? page.transform.InverseTransformVector(across) : across);
            bones.SetVector(Up, page != null ? page.transform.InverseTransformVector(up) : up);
            bones.SetVector(LegsId, stands ? Motion.Legs : Vector4.zero);
            bones.SetVector(EarsId, stands ? Motion.Ears : Vector4.zero);
            bones.SetVector(HeadId, stands ? Motion.Head : Vector4.zero);
            bones.SetVector(LowId, Vector4.zero);
        }

        /// <summary>Her picture in its own shape, in the middle of her node.</summary>
        Rect Fitted()
        {
            var room = rectTransform.rect;
            float size = Mathf.Min(room.width / sprite.rect.width, room.height / sprite.rect.height);
            var fits = new Vector2(sprite.rect.width, sprite.rect.height) * size;
            return new Rect(room.center - fits / 2f, fits);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (sprite == null) return;
            Rect at = Fitted(), from = sprite.rect;
            float w = sprite.texture.width, h = sprite.texture.height;
            Color32 colour = color;
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Columns; x++)
                {
                    // Closer together below, where her legs are.
                    float u = x / (float)Columns, v = Mathf.Pow(y / (float)Rows, 1.35f);
                    mesh.AddVert(new Vector3(at.x + u * at.width, at.y + v * at.height), colour, new Vector2((from.x + u * from.width) / w, (from.y + v * from.height) / h));
                }
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * (Columns + 1) + x, b = a + Columns + 1;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (bones == null) return;
            if (Application.isPlaying) Destroy(bones); else DestroyImmediate(bones);
        }
    }
}
