using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the Sanctuary, far away from the field so that neither is in the other's picture, and holds its camera: near
    /// her, over the whole land, panned or zoomed by the fingers, or turned for a moment to something worth a look.
    /// </summary>
    public class SanctuaryView : MonoBehaviour
    {
        /// <summary>Where the land lies, in field pixels: a long way off to the side.</summary>
        public static readonly Vector2 Offset = new Vector2(10000f, 0f);
        public static readonly Color Beyond = Painter.Hex("#4F8A3A");
        const float GrowSeconds = 1.5f;
        // The ground, the flat things on it and the shadows; then everything else by how near it stands. All of it is
        // under the effects' bits (31).
        const int WildOrder = -9000, GreenOrder = -8990, FlatOrder = -8900, ShadowOrder = -8800, StandOrder = -7000;

        class Stand
        {
            public HomeThing thing;
            /// <summary>Whose it is; null for what was always there.</summary>
            public Sanctuary.Friend owner;
            public GameObject root;
            public Transform body, shade;
            public SpriteRenderer picture;
            public Vector3 scale;
            public float sway, half, lean;
            public Sanctuary.Log log;
            public Sprite calm, alert;
            /// <summary>The berries in a bush, each hanging from its stalk.</summary>
            public Transform[] fruits;
            /// <summary>How far its leaves have turned see-through.</summary>
            public float open;
            public Material plain;
        }

        class Pig
        {
            public Sanctuary.Friend friend;
            public Transform body, shade, ring, straw, medal;
            public SpriteRenderer picture, face;
            public float turned = 1f, side, mud;
            public PigBody bones;
            public PigMotion motion;
        }

        Sanctuary land;
        SanctuaryBook book;
        Transform root;
        readonly List<Stand> stands = new List<Stand>();
        readonly List<Pig> pigs = new List<Pig>();
        readonly Dictionary<Sanctuary.Apple, Transform> apples = new Dictionary<Sanctuary.Apple, Transform>();
        Sanctuary.Friend grew;
        bool covered;
        readonly Dictionary<(Sprite, int), Sprite> cuts = new Dictionary<(Sprite, int), Sprite>();
        readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        readonly List<(Transform node, SpriteRenderer picture, Vector2 at, float t)> treasures = new List<(Transform, SpriteRenderer, Vector2, float)>();
        bool whole;
        /// <summary>For the leaves before her: see-through round her, with a soft rim.</summary>
        Material seeThrough, ground;
        MaterialPropertyBlock leaves;
        static readonly int Window = Shader.PropertyToID("_Window"), Open = Shader.PropertyToID("_Open");
        /// <summary>Where the five bunches hang in a bush's picture of 230 by 190, and how tall one is.</summary>
        static readonly Vector2[] Bunches = { new Vector2(65, 40), new Vector2(131, 22), new Vector2(187, 58), new Vector2(91, 104), new Vector2(155, 112) };
        const float Bunch = 54f / 190f;
        /// <summary>Where each apple is in the picture of an apple tree's apples, y down (tools/cut-apple-tree.py).</summary>
        static readonly Rect[] AppleCuts = { Rect.MinMaxRect(118, 202, 157, 246), Rect.MinMaxRect(225, 196, 264, 241), Rect.MinMaxRect(255, 157, 294, 200), Rect.MinMaxRect(74, 153, 115, 195), Rect.MinMaxRect(166, 66, 208, 109) };
        /// <summary>How far round her the leaves are see-through.</summary>
        const float WindowReach = 104f;

        Transform sow, sowShade, sowRing, sowStraw;
        SpriteRenderer sowPicture;
        PigBody sowBones;
        readonly PigMotion sowMotion = new PigMotion();
        Sprite[] moods;
        Transform bowl, bowlFront;
        Person carer, vet;
        readonly List<Transform> inBowl = new List<Transform>();
        Sanctuary.Dinner shownMeal;
        float sowSide = -1f, sowTurned = 1f, mud, time;
        Sprite shade, water, brown, appleSprite;

        static Vector3 World(Vector2 p) => HappyHerdGame.ToWorld(p + Offset, 480f);
        static int Order(float y) => StandOrder + Mathf.RoundToInt(Mathf.Clamp(y, 0f, 2800f) * 2f);

        /// <param name="moods">The sow's faces by Mood, as on the field.</param>
        public void Init(Sprite[] moods) => this.moods = moods;

        public void Begin(Sanctuary land, SanctuaryBook book)
        {
            End();
            this.land = land;
            this.book = book;
            root = new GameObject("Land").transform;
            root.SetParent(transform, false);
            if (shade == null)
            {
                shade = PlaceholderArt.Shadow(50f, 14f, HappyHerdGame.PixelsPerUnit, 0.24f);
                water = WaterLap();
                brown = MudLap();
                appleSprite = Picture(SanctuaryBook.Apple, 33f, 0.05f);
            }
            Ground();
            foreach (var thing in land.Woods) Put(thing, null);
            foreach (var thing in book.always) Put(thing, null);
            foreach (var friend in land.Friends) Add(friend);

            sowShade = Make("Her Shade", shade, ShadowOrder, root);
            sow = Make("Her", moods != null ? moods[0] : PlaceholderArt.Pig(24f, HappyHerdGame.PixelsPerUnit), 0, root);
            sowPicture = sow.GetComponent<SpriteRenderer>();
            sowBones = new PigBody(sowPicture);
            sowRing = Make("Her Ring", water, 0, root);
            sowStraw = Bed(land.Her);
            carer = Put(land.Care, "carer", SanctuaryBook.Founder);
            vet = Put(land.Doctor, "vet", SanctuaryBook.Vet);
            bowl = Make("Bowl", Picture("Places/dinner-bowl", 52f, 0.1f), 0, root);
            bowlFront = Make("Bowl Front", Picture("Places/dinner-bowl-front", 52f, 0.1f), 0, root);
            inBowl.Clear();
            shownMeal = null;
            zoom = 1f;
            Far = false;
            pan = null;
            focus = null;
            at = land.You;
            scale = 0f;
        }

        public void End()
        {
            if (root != null) { if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject); }
            root = null;
            land = null;
            stands.Clear();
            pigs.Clear();
            apples.Clear();
            greens.Clear();
            treasures.Clear();
            whole = false;
        }

        static Transform Make(string name, Sprite sprite, int order, Transform parent) => HappyHerdGame.Make(name, sprite, order, parent);

        /// <summary>The water that closes round someone who swims: it laps up at her with a little foam and runs out into the pond.</summary>
        static Sprite WaterLap()
        {
            Color deep = Painter.Hex("#3F9DC9"), foam = Painter.Hex("#E6F8FF");
            return Repaint(new Painter(new Rect(-60, -20, 120, 36)), (x, y, _) =>
            {
                float side = Mathf.Abs(x) / 57f;
                if (side >= 1f) return Color.clear;
                float round = Mathf.Sqrt(1f - side * side), top = 4.5f * round + 1.3f * Mathf.Sin(x * 0.19f + 0.9f) + 0.8f * Mathf.Sin(x * 0.43f);
                float under = top - y;
                if (under < 0f) return Color.clear;
                float ends = Mathf.Clamp01((1f - side) / 0.3f);
                // The foam along her, and two broken ripples further out.
                float line = Mathf.Clamp01(1.5f - under) * 0.95f;
                foreach (float out_ in new[] { 0.66f, 0.95f })
                {
                    float ripple = Mathf.Abs(Mathf.Sqrt(x * x / (52f * 52f) + y * y / (15f * 15f)) - out_) * 15f;
                    if (y < -1f) line = Mathf.Max(line, 0.6f * Mathf.Clamp01(1.25f - ripple) * Mathf.Clamp01(0.5f + 1.3f * Mathf.Sin(x * 0.16f + out_ * 19f)));
                }
                float water = 0.75f * Mathf.Clamp01(under / 0.5f) * Mathf.Clamp01((y + 13f * round) / 9f);
                var c = Color.Lerp(deep, foam, line);
                c.a = Mathf.Max(water, line) * ends;
                return c;
            });
        }

        /// <summary>
        /// The mud that closes round someone who lies or stands in it: it laps up at her in soft waves and runs out into
        /// the pool's own brown, with no edge of its own.
        /// </summary>
        static Sprite MudLap()
        {
            Color deep = Painter.Hex("#5B3722"), mud = Painter.Hex("#8E603E"), light = Painter.Hex("#B98A62");
            return Repaint(new Painter(new Rect(-60, -20, 120, 36)), (x, y, _) =>
            {
                float side = Mathf.Abs(x) / 54f;
                if (side >= 1f) return Color.clear;
                float round = Mathf.Sqrt(1f - side * side), top = 5.5f * round + 1.5f * Mathf.Sin(x * 0.21f + 0.6f) + 0.9f * Mathf.Sin(x * 0.47f);
                float under = top - y;   // how far below the waves' edge
                if (under < 0f) return Color.clear;
                var c = Color.Lerp(deep, Color.Lerp(light, mud, Mathf.Clamp01((under - 3.4f) / 1.2f)), Mathf.Clamp01((under - 1.5f) / 0.8f));
                // One ripple further out.
                float ripple = Mathf.Abs(Mathf.Sqrt(x * x / (47f * 47f) + y * y / (12.5f * 12.5f)) - 0.92f) * 12.5f;
                if (y < -2f) c = Color.Lerp(c, light, 0.55f * Mathf.Clamp01(1.3f - ripple));
                c.a = Mathf.Clamp01(under / 0.5f) * Mathf.Clamp01((1f - side) / 0.22f) * Mathf.Clamp01((y + 15f * round) / 5f);
                return c;
            });
        }

        /// <summary>A painted picture gone over point by point, in units from its middle with y up.</summary>
        static Sprite Repaint(Painter p, System.Func<float, float, Color, Color> paint)
        {
            var art = p.ToSprite(HappyHerdGame.PixelsPerUnit);
            var texture = art.texture;
            var pixels = texture.GetPixels();
            int w = texture.width, h = texture.height;
            float unit = HappyHerdGame.PixelsPerUnit / art.pixelsPerUnit;
            var middle = art.pivot;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) pixels[y * w + x] = paint((x + 0.5f - middle.x) * unit, (y + 0.5f - middle.y) * unit, pixels[y * w + x]);
            texture.SetPixels(pixels);
            texture.Apply();
            return art;
        }

        /// <summary>A drawn picture, so many units tall, standing on its foot.</summary>
        Sprite Picture(string name, float height, float foot = 0f)
        {
            string key = name + "/" + height;
            if (pictures.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var texture = Resources.Load<Texture2D>(name);
            if (texture == null) return null;
            return pictures[key] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, foot),
                texture.height * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);
        }

        void Ground()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            Transform Piece(string name, float x, float y, float width, int order)
            {
                var texture = Resources.Load<Texture2D>("Places/" + name);
                if (texture == null) return null;
                var piece = Make(name, Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 1f), texture.width * ppu / width, 0, SpriteMeshType.FullRect), order, root);
                piece.position = World(new Vector2(x, y));
                return piece;
            }
            Piece("sanctuary-floor-wild", 0f, 0f, Sanctuary.Width, WildOrder);
            if (ground == null && Resources.Load<Shader>("Shaders/Ground") is Shader grows && grows != null)
            {
                ground = new Material(grows);
                coverPicture = new Texture2D(CoverWide, CoverTall, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                coverPixels = new Color32[CoverWide * CoverTall];
                ground.SetTexture("_Cover", coverPicture);
                Vector3 low = World(new Vector2(0f, CoverTall * CoverCell)), high = World(new Vector2(CoverWide * CoverCell, 0f));
                ground.SetVector("_Area", new Vector4(low.x, low.y, high.x - low.x, high.y - low.y));
            }
            covered = false;
            for (int i = 0; i < 4; i++)
            {
                var piece = Piece("sanctuary-floor-" + (i + 1), i % 2 * Sanctuary.Width / 2f, i / 2 * Sanctuary.Height / 2f, Sanctuary.Width / 2f, GreenOrder + i);   // each its own: pieces that share an order can be given each other's picture
                if (piece == null) continue;
                if (ground == null) continue;
                var picture = piece.GetComponent<SpriteRenderer>();
                picture.sharedMaterial = new Material(ground);
                picture.sharedMaterial.SetTexture("_Ground", picture.sprite.texture);
            }
            foreach (var circle in Sanctuary.Heart) Green(circle, circle.z, null);
            if (seeThrough == null && Resources.Load<Shader>("Shaders/SeeThrough") is Shader shader && shader != null) seeThrough = new Material(shader);
            leaves ??= new MaterialPropertyBlock();
        }

        // ---- How far the green has grown ----

        const int CoverCell = 10;
        static readonly int CoverWide = Mathf.CeilToInt(Sanctuary.Width / CoverCell), CoverTall = Mathf.CeilToInt(Sanctuary.Height / CoverCell);
        /// <summary>Patches of wild grass smaller than this that are left between two friends' pieces turn green too.</summary>
        const int Leftover = 900;
        Texture2D coverPicture;
        float[] cover;
        Color32[] coverPixels;
        readonly List<(Vector2 middle, float reach, Sanctuary.Friend friend)> greens = new List<(Vector2, float, Sanctuary.Friend)>();

        /// <summary>A round patch of green with a brushy edge.</summary>
        static void Grow(float[] on, Vector2 middle, float reach)
        {
            if (reach <= 0f) return;
            float most = reach + 60f;
            int x0 = Mathf.Max(0, (int)((middle.x - most) / CoverCell)), x1 = Mathf.Min(CoverWide - 1, (int)((middle.x + most) / CoverCell));
            int y0 = Mathf.Max(0, (int)((middle.y - most) / CoverCell)), y1 = Mathf.Min(CoverTall - 1, (int)((middle.y + most) / CoverCell));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + 0.5f) * CoverCell, py = (y + 0.5f) * CoverCell;
                    float far = Mathf.Sqrt((px - middle.x) * (px - middle.x) + (py - middle.y) * (py - middle.y));
                    if (far > most) continue;
                    float rough = (Mathf.PerlinNoise(px * 0.011f + 3f, py * 0.011f + 7f) - 0.5f) * 90f + (Mathf.PerlinNoise(px * 0.04f + 31f, py * 0.04f + 11f) - 0.5f) * 44f;
                    int i = y * CoverWide + x;
                    on[i] = Mathf.Max(on[i], Mathf.Clamp01((reach + rough - far) / 34f + 0.5f));
                }
        }

        /// <summary>All the green there is; whoever comes home just now grows hers later.</summary>
        void Cover()
        {
            cover = new float[CoverWide * CoverTall];
            foreach (var (middle, reach, friend) in greens) if (friend == null || friend != land.Growing) Grow(cover, middle, reach);
            // No lost scraps of wild grass in the middle of the green.
            var seen = new bool[cover.Length];
            var patch = new List<int>();
            for (int start = 0; start < cover.Length; start++)
            {
                if (seen[start] || cover[start] >= 0.9f) continue;
                patch.Clear();
                patch.Add(start);
                seen[start] = true;
                for (int n = 0; n < patch.Count; n++)
                {
                    int x = patch[n] % CoverWide, y = patch[n] / CoverWide;
                    foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                    {
                        if (nx < 0 || ny < 0 || nx >= CoverWide || ny >= CoverTall) continue;
                        int next = ny * CoverWide + nx;
                        if (seen[next] || cover[next] >= 0.9f) continue;
                        seen[next] = true;
                        patch.Add(next);
                    }
                }
                if (patch.Count < Leftover) foreach (int i in patch) cover[i] = 1f;
            }
        }

        /// <summary>The picture of it for the ground's shader.</summary>
        void ShowCover()
        {
            var now = cover;
            if (land.Growing != null)
            {
                now = (float[])cover.Clone();
                float t = Mathf.Clamp01(land.Grown / GrowSeconds);
                foreach (var (middle, reach, friend) in greens) if (friend == land.Growing) Grow(now, middle, reach * (1f - Mathf.Pow(1f - t, 3f)));
            }
            bool all = land.Whole;
            for (int y = 0; y < CoverTall; y++)
                for (int x = 0; x < CoverWide; x++)
                    coverPixels[(CoverTall - 1 - y) * CoverWide + x] = new Color32(255, 255, 255, all ? (byte)255 : (byte)(now[y * CoverWide + x] * 255f));
            coverPicture.SetPixels32(coverPixels);
            coverPicture.Apply(false);
        }

        void Green(Vector2 middle, float reach, Sanctuary.Friend friend)
        {
            if (reach > 0f) greens.Add((middle, reach, friend));
        }

        static bool Flat(string picture) => picture == SanctuaryBook.Mud || picture == SanctuaryBook.Soil || picture == SanctuaryBook.Garden || picture == SanctuaryBook.SunflowerBed;
        /// <summary>How far behind its foot someone may stand and still be in front of it: inside the shelter, or on the bridge.</summary>
        static float Depth(HomeThing thing) => thing.picture == SanctuaryBook.Shelter ? 80f : thing.picture == SanctuaryBook.Bridge ? 112f : thing.picture == SanctuaryBook.Truck ? 36f : 0f;
        static bool Tree(string picture) => picture == SanctuaryBook.Oak || picture == SanctuaryBook.AppleTree || picture == SanctuaryBook.FriendshipTree;

        void Put(HomeThing thing, Sanctuary.Friend owner)
        {
            bool log = thing.picture == SanctuaryBook.Log, flat = Flat(thing.picture);
            bool berries = thing.picture == SanctuaryBook.Berries;
            bool fruit = thing.picture == SanctuaryBook.AppleTree && Resources.Load<Texture2D>(SanctuaryBook.BareTree) != null;
            string shown = berries ? SanctuaryBook.BareBush : fruit ? SanctuaryBook.BareTree : thing.picture;
            var texture = Resources.Load<Texture2D>(shown);
            if (texture == null) return;
            var stand = new Stand { thing = thing, owner = owner, root = new GameObject(thing.picture.Substring(thing.picture.IndexOf('/') + 1)) };
            stand.root.transform.SetParent(root, false);
            stand.root.transform.position = World(thing.Foot);
            float wide = thing.height * texture.width / texture.height;
            stand.calm = Picture(shown, thing.height, log ? 0.5f : 0f);
            if (log) stand.log = land.Logs.Find(l => l.thing == thing);
            if (thing.picture == SanctuaryBook.Bridge) Make("Front", Picture(thing.picture + "-front", thing.height), Order(thing.y - 12f), stand.root.transform);
            else if (!flat && !SanctuaryBook.IsCarrot(thing.picture))
            {
                stand.shade = Make("Shade", shade, ShadowOrder, stand.root.transform);
                bool tree = Tree(thing.picture), barn = thing.picture == SanctuaryBook.Barn || thing.picture == SanctuaryBook.Shelter;
                float across = tree ? wide * 0.76f : wide * 1.02f, deep = tree ? thing.height * 0.2f : barn ? thing.height * 0.38f : Mathf.Min(thing.height * 0.3f, wide * 0.34f);
                stand.shade.localScale = new Vector3(across / 100f, deep / 28f, 1f);
                stand.shade.localPosition = new Vector3(thing.height * 0.03f, barn ? 62f : thing.height * 0.04f) / HappyHerdGame.PixelsPerUnit;
            }
            if (thing.picture == SanctuaryBook.Truck)
            {
                // It stands at an angle, and so does its shade.
                stand.shade.localScale = new Vector3(wide * 1.08f / 100f, wide * 0.3f / 28f, 1f);
                stand.shade.localPosition = new Vector3(5f, thing.height * 0.23f) / HappyHerdGame.PixelsPerUnit;
                stand.shade.localRotation = Quaternion.Euler(0f, 0f, thing.flipped ? -24f : 24f);
            }
            stand.body = Make("Body", stand.calm, flat ? FlatOrder : Order(thing.y - Depth(thing)), stand.root.transform);
            stand.picture = stand.body.GetComponent<SpriteRenderer>();
            stand.plain = stand.picture.sharedMaterial;
            if (berries)
            {
                stand.fruits = new Transform[Bunches.Length];
                for (int i = 0; i < Bunches.Length; i++)
                {
                    var bunch = stand.fruits[i] = Make("Berries", Picture(SanctuaryBook.BerryFood, thing.height * Bunch, 1f), Order(thing.y) + 1, stand.root.transform);
                    bunch.localPosition = new Vector3((Bunches[i].x - 115f) * (thing.flipped ? -1f : 1f), 190f - Bunches[i].y) * (thing.height / 190f / HappyHerdGame.PixelsPerUnit);
                }
            }
            if (fruit)
            {
                // Each apple hangs by itself, so that one that falls is gone from the tree.
                stand.fruits = new Transform[Sanctuary.ApplesInTree];
                for (int i = 0; i < stand.fruits.Length; i++)
                {
                    var r = AppleCuts[i];
                    string key = SanctuaryBook.TreeApples + i + "/" + thing.height;
                    if (!pictures.TryGetValue(key, out var apple) || apple == null)
                        // It hangs from its top.
                        pictures[key] = apple = Sprite.Create(Resources.Load<Texture2D>(SanctuaryBook.TreeApples), new Rect(r.x, 356f - r.y - r.height, r.width, r.height), new Vector2(0.5f, 1f), 356f * HappyHerdGame.PixelsPerUnit / thing.height, 0, SpriteMeshType.FullRect);
                    stand.fruits[i] = Make("Apple", apple, Order(thing.y) + 1, stand.body);
                    stand.fruits[i].localPosition = new Vector3(r.center.x - 180f, 356f - r.y) * (thing.height / 356f / HappyHerdGame.PixelsPerUnit);
                }
            }
            stand.scale = new Vector3((thing.flipped ? -1f : 1f) * (thing.width > 0f ? thing.width / wide : 1f), 1f, 1f);
            if (log) stand.body.localPosition = new Vector3(0f, thing.height / 2f / HappyHerdGame.PixelsPerUnit);
            stand.body.localScale = stand.scale;
            stand.sway = SanctuaryBook.IsSunflower(thing.picture) ? 2f : SanctuaryBook.IsCarrot(thing.picture) ? 1.5f : Tree(thing.picture) ? 0.35f : 0f;
            stand.half = wide * (thing.width > 0f ? stand.scale.x : 1f) / 2f;
            if (thing.picture == SanctuaryBook.Deer) stand.alert = Picture("Characters/deer-alert", thing.height * 1.04f);
            stands.Add(stand);
        }

        void Add(Sanctuary.Friend friend)
        {
            Green(friend.home.land, friend.home.reach, friend);
            foreach (var thing in friend.home.things) Put(thing, friend);
            var pig = new Pig { friend = friend, side = friend.side };
            pig.shade = Make("Shade", shade, ShadowOrder, root);
            pig.body = Make(friend.name, null, 0, root);
            pig.picture = pig.body.GetComponent<SpriteRenderer>();
            pig.bones = new PigBody(pig.picture);
            pig.motion = new PigMotion(friend.phase + pigs.Count * 1.7f);
            pig.ring = Make("Ring", water, 0, root);
            if (friend.home.life == HomeLife.Rest && !friend.home.things.Exists(t => t.picture == SanctuaryBook.Shelter)) pig.straw = Bed(friend.home.spot);
            var face = PigSheet.Face(friend.name, 56f);
            if (face != null)
            {
                pig.medal = Make(friend.name + "'s Medal", face, 0, root);
                pig.face = pig.medal.GetComponent<SpriteRenderer>();
            }
            pigs.Add(pig);
        }

        /// <summary>A flat heap of straw to lie on.</summary>
        Transform Bed(Vector2 at)
        {
            var bed = Make("Straw", Picture(SanctuaryBook.Straw, 92f), Order(at.y) - 1, root);
            bed.localScale = new Vector3(1.35f, 0.62f, 1f);
            bed.position = World(at + new Vector2(0f, 16f));
            return bed;
        }

        /// <summary>Where each of the 20 faces hangs in the Friendship Tree, as rows from its top.</summary>
        public static Vector2 MedalAt(int friend, HomeThing tree)
        {
            int i = friend * 7 % 20;
            foreach (var (down, count, apart) in Rows)
            {
                if (i < count)
                {
                    float z = tree.height / 640f;
                    return new Vector2(tree.x + (i - (count - 1) / 2f) * apart * z, tree.y - tree.height * (1f - down) + i % 2 * 8f);
                }
                i -= count;
            }
            return tree.Foot;
        }

        static readonly (float down, int count, float apart)[] Rows = { (0.14f, 4, 104f), (0.275f, 5, 106f), (0.41f, 6, 106f), (0.545f, 5, 110f) };

        /// <summary>Her without the lowest part, for water, mud and straw; her foot is where the cut is.</summary>
        Sprite Cut(Sprite sprite, float share)
        {
            if (sprite == null) return null;
            var key = (sprite, Mathf.RoundToInt(share * 100f));
            if (cuts.TryGetValue(key, out var cut) && cut != null) return cut;
            var r = sprite.rect;
            float off = Mathf.Round(r.height * share);
            return cuts[key] = Sprite.Create(sprite.texture, new Rect(r.x, r.y + off, r.width, r.height - off), new Vector2(0.5f, 0f), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        const float WadeCut = 0.27f, SwimCut = 0.24f, MudCut = 0.1f, RollCut = 0.08f;

        public void Sync(float dt)
        {
            if (land == null) return;
            time += dt;
            while (pigs.Count < land.Friends.Count) Add(land.Friends[pigs.Count]);
            if (ground != null && (!covered || grew != null || land.Growing != null || land.Whole != whole))
            {
                whole = land.Whole;
                if (!covered || grew != land.Growing) Cover();
                covered = true;
                grew = land.Growing;
                ShowCover();
            }
            foreach (var stand in stands) Sync(stand, dt);
            var tree = land.Things.Find(t => t.picture == SanctuaryBook.FriendshipTree);
            for (int i = 0; i < pigs.Count; i++) Sync(pigs[i], i, tree, dt);
            SyncHer(dt);
            Sync(carer, dt);
            Sync(vet, dt);
            SyncMeal();
            SyncApples();
            for (int i = treasures.Count - 1; i >= 0; i--)
            {
                var (node, picture, from, t) = treasures[i];
                t += dt;
                if (t > 1.5f) { Destroy(node.gameObject); treasures.RemoveAt(i); continue; }
                treasures[i] = (node, picture, from, t);
                node.position = World(from - new Vector2(0f, 24f + 92f * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 2f))));
                node.localScale = Vector3.one * (t < 0.2f ? t / 0.2f : Mathf.Clamp01((1.5f - t) / 0.2f));
            }
        }

        /// <summary>A plant leans away from whoever walks through it: her, or a friend.</summary>
        float Lean(HomeThing plant)
        {
            float lean = 0f;
            void Brush(Vector2 p)
            {
                float dx = p.x - plant.x, dy = p.y - plant.y;
                if (Mathf.Abs(dx) < 36f && dy > -34f && dy < 16f) lean += (dx > 0f ? 13f : -13f) * (1f - Mathf.Abs(dx) / 36f);
            }
            if (land.Moving) Brush(land.Her);
            if (land.Care.moving) Brush(land.Care.at);
            if (land.Doctor.moving) Brush(land.Doctor.at);
            foreach (var friend in land.Friends) if (friend.moving) Brush(friend.at);
            return Mathf.Clamp(lean, -15f, 15f);
        }

        /// <summary>A log that is pushed turns over as it goes: the moss under it comes up.</summary>
        void Roll(Stand stand)
        {
            var log = stand.log;
            float way = log.shift / 16f;
            stand.root.transform.position = World(new Vector2(log.thing.x, log.Y));
            stand.picture.flipY = Mathf.FloorToInt(way + 0.5f) % 2 != 0;
            stand.picture.sortingOrder = Order(log.Y);
            stand.body.localScale = Vector3.Scale(stand.scale, new Vector3(1f, log.rolling > 0f ? 1f - 0.12f * Mathf.Abs(Mathf.Sin(way * Mathf.PI)) : 1f, 1f));
            stand.body.localRotation = Quaternion.Euler(0f, 0f, log.rolling > 0f ? 1.6f * Mathf.Sin(way * Mathf.PI) : 0f);
        }

        void Sync(Stand stand, float dt)
        {
            var thing = stand.thing;
            float grown = 1f;
            if (stand.owner != null && stand.owner == land.Growing)
            {
                float t = Mathf.Clamp01((land.Grown - 0.35f - (thing.x * 7f + thing.y * 3f) % 50f / 90f) * 2.2f);
                grown = t <= 0f ? 0f : ButtonFeel.Back(t);
            }
            bool carrot = SanctuaryBook.IsCarrot(thing.picture);
            if (carrot || SanctuaryBook.IsMushroom(thing.picture)) grown *= land.Size(thing);
            if (stand.fruits != null)
                for (int i = 0; i < stand.fruits.Length; i++)
                {
                    // One bunch, or apple, after another ripens.
                    float ripe = Mathf.Clamp01(land.Size(thing) * 1.8f - i * 0.2f);
                    if (thing.picture == SanctuaryBook.AppleTree && land.Hangs(thing, i)) ripe = 1f;
                    stand.fruits[i].localScale = Vector3.one * ripe;
                    stand.fruits[i].localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(time * 1.1f + i * 2f) + (land.Doing == Deed.Pick && land.Snack == thing ? 14f * Mathf.Sin(time * 24f + i) : 0f));
                }
            stand.root.transform.localScale = new Vector3(grown, grown, 1f);
            if (stand.log != null) Roll(stand);
            if (thing.picture == SanctuaryBook.Jay && land.Logs.Find(l => Mathf.Abs(l.thing.x - thing.x) < l.Half && Mathf.Abs(l.thing.y - 38f - thing.y) < 24f) is Sanctuary.Log perch)
                // It flutters up while its log rolls.
                stand.root.transform.position = World(thing.Foot + new Vector2(0f, perch.shift - 46f * Mathf.Sin(perch.rolling * Mathf.PI)));
            if (carrot || SanctuaryBook.IsSunflower(thing.picture)) stand.lean = Mathf.Lerp(stand.lean, Lean(thing), 1f - Mathf.Exp(-dt * 9f));
            if (stand.sway > 0f) stand.body.localRotation = Quaternion.Euler(0f, 0f, stand.lean + stand.sway * Mathf.Sin(time * 0.9f + thing.x * 0.02f)
                + (land.Doing == Deed.Munch && land.Shaken == thing ? 2.6f * Mathf.Sin(time * 26f) * Mathf.Clamp01((land.DoingLeft - 1.4f) / 0.8f) : 0f));
            if (stand.alert != null)
            {
                var sprite = (land.You - thing.Foot).magnitude < 270f ? stand.alert : stand.calm;
                if (stand.picture.sprite != sprite) stand.picture.sprite = sprite;
            }
            // The leaves before her turn see-through round her, and only there.
            if (Tree(thing.picture) || thing.picture == SanctuaryBook.Hedge || stand.fruits != null) SeeThrough(stand, Behind(stand, thing.height > 200f ? 14f : 6f), dt);
            if (thing.picture == SanctuaryBook.Shelter) SeeThrough(stand, Behind(stand, 150f), dt);
        }

        void SeeThrough(Stand stand, bool behind, float dt)
        {
            if (seeThrough == null || stand.open <= 0f && !behind) return;
            stand.open = Mathf.MoveTowards(stand.open, behind ? 1f : 0f, dt * 4f);
            var at = World(land.Shown - new Vector2(0f, land.Role == Role.Pig ? 54f : 66f));
            float reach = WindowReach / HappyHerdGame.PixelsPerUnit;
            var around = new Vector4(at.x, at.y, reach, reach);
            Clear(stand.picture, stand, around);
            if (stand.fruits != null) foreach (var bunch in stand.fruits) Clear(bunch.GetComponent<SpriteRenderer>(), stand, around);
        }

        void Clear(SpriteRenderer picture, Stand stand, Vector4 around)
        {
            bool open = stand.open > 0f;
            var material = open ? seeThrough : stand.plain;
            if (picture.sharedMaterial != material) picture.sharedMaterial = material;
            if (!open) { picture.SetPropertyBlock(null); return; }
            // The sprite's own picture is in the renderer's block too.
            picture.GetPropertyBlock(leaves);
            leaves.SetVector(Window, around);
            leaves.SetFloat(Open, Mathf.SmoothStep(0f, 1f, stand.open) * (stand.thing.height > 200f ? 1f : 0.7f));   // a bush is soon gone altogether
            picture.SetPropertyBlock(leaves);
        }

        bool Behind(Stand stand, float deep) => !Far && land.Shown.y < stand.thing.y - deep && land.Shown.y > stand.thing.y - stand.thing.height * 0.98f && Mathf.Abs(land.Shown.x - stand.thing.x) < stand.half;

        void Sync(Pig pig, int index, HomeThing tree, float dt)
        {
            var f = pig.friend;
            float height = book.friendHeight * f.size;
            bool wet = Sanctuary.IsWater(f.at), muddy = !wet && land.IsMud(f.at), dines = land.Meal != null && land.Meal.diner == f && land.Meal.left > 0f, nest = f.Settled && !dines && f.home.life == HomeLife.Rest;
            bool digs = f.eating > 0f || (dines ? land.Meal.served : f.Settled && f.home.life == HomeLife.Dig), lies = nest || muddy && f.Settled && !dines;
            // In the mud she turns on her back now and then, and always when the sow does.
            bool rolls = f.rubbed > 0f && !wet || lies && muddy && (land.Doing == Deed.Roll || Mathf.Repeat(time + f.phase * 3f, 13f) < 3.5f), runs = f.moving && (f.apple != null || f.called > 0f) && !wet && !muddy;
            var log = land.LogUnder(f.at, out float lift);
            float gallop = Mathf.Abs(Mathf.Sin(f.step * 0.5f));
            bool leaps = f.moving && (log != null || runs && gallop > 0.45f);
            // Whoever lies in the mud is muddy too.
            pig.mud = wet ? 0f : Mathf.MoveTowards(pig.mud, muddy ? 1f : 0f, dt * (muddy ? 2.5f : 0.05f));
            float cut = wet || muddy ? WadeCut : 0f;
            // She gets down to what she does, and up again: the picture comes when her body is there.
            PigPose? wish = wet ? PigPose.Swimming : rolls ? PigPose.Rolling : lies ? PigPose.Asleep : digs && !muddy ? PigPose.Digging : leaps ? PigPose.Leaping : (PigPose?)null;
            if (f.hop > 0f || f.rubbed > 0f) pig.motion.Wag(0.4f);
            if (f.side != pig.side) pig.motion.Turned();
            pig.motion.Update(dt, f.moving && wish == null, f.step, wish, digs && wish == null ? 1f : 0f);
            var posed = pig.motion.Shown is PigPose now ? PigSheet.Pose(f.name, now, height, CutOf(now, muddy)) : null;
            digs &= wish == null || posed != null && pig.motion.Shown == PigPose.Digging;
            rolls &= pig.motion.Shown == PigPose.Rolling;
            var sprite = posed ?? PigSheet.Pig(f.name, 0, height, cut) ?? Cut(PigCoats.Standing(f.name, book.friendHeight, 0f), cut);
            if (pig.picture.sprite != sprite) pig.picture.sprite = sprite;
            if (f.side != pig.side) { pig.side = f.side; pig.turned = 0f; }
            pig.turned += dt;
            var pose = CharacterArt.Gait(f.moving ? f.step : 0f, time + f.phase);
            float hop = f.hop > 0f ? Mathf.Abs(Mathf.Sin(f.hop * 7f)) * 16f : pose.lift * 1.6f, tilt = 0f;
            if (f.eating > 0f || dines && digs) tilt = (posed ? 0f : 6f) + 5f * Mathf.Abs(Mathf.Sin(time * 12f));
            else if (digs) tilt = (posed ? -1f : 7f) + 5f * Mathf.Max(0f, Mathf.Sin(time * 3f + f.phase));
            else if (rolls) tilt = 11f * Mathf.Sin(time * 6f + f.phase);
            else if (runs) hop = 13f * gallop;
            else if (wet) { hop = 2.5f * Mathf.Sin(time * 2.2f + f.phase); tilt = 2f * Mathf.Sin(time * 1.6f + f.phase); }
            if (f.sore && f.moving)
            {
                // Every other step hurts: a quick dip on that side.
                float hurts = Mathf.Max(0f, Mathf.Sin(f.step));
                hop = 7f * Mathf.Max(0f, -Mathf.Sin(f.step));
                tilt = 7f * hurts;
            }
            hop += Sanctuary.BridgeLift(f.at);
            hop += lift;
            int order = log != null ? Order(Mathf.Max(f.at.y, log.Y)) + 1 : Order(f.at.y);
            pig.body.position = World(f.at - new Vector2(0f, hop));
            var shape = pig.motion.Shape;
            pig.body.localScale = new Vector3(-f.side * pose.scaleX * shape.x * CharacterArt.Turn(pig.turned), pose.scaleY * shape.y, 1f);
            pig.body.localRotation = Quaternion.Euler(0f, 0f, -f.side * tilt);
            pig.picture.sortingOrder = order;
            if (posed != null) pig.bones.Flat(pig.mud); else pig.bones.Bend(pig.motion, pig.mud, cut);
            Around(pig.shade, pig.ring, f.at, height, order, wet, muddy, posed, lift > 0f);
            if (pig.medal == null || tree == null) return;
            bool looked = land.Doing == Deed.LookUp;
            float swing = Mathf.Sin(time * 1.3f + index) * (looked ? 3f : 1f);
            pig.medal.position = World(MedalAt(index, tree) + new Vector2(swing, 0f));
            pig.medal.localScale = Vector3.one * (looked ? 1.16f : 1f);
            bool growing = f == land.Growing && land.Grown < 1f;
            pig.face.sortingOrder = Order(tree.y) + 1;
            var shown = stands.Find(s => s.thing == tree);
            pig.face.color = growing ? Color.clear : Color.white;
            // Her medal hangs among the leaves.
            if (shown != null && (shown.open > 0f || pig.face.sharedMaterial == seeThrough))
            {
                var at = World(land.Shown - new Vector2(0f, land.Role == Role.Pig ? 54f : 66f));
                float reach = WindowReach / HappyHerdGame.PixelsPerUnit;
                Clear(pig.face, shown, new Vector4(at.x, at.y, reach, reach));
            }
        }

        /// <summary>What lies round her feet: a shadow, a ring of water or mud, or straw.</summary>
        void Around(Transform shadow, Transform ring, Vector2 at, float height, int order, bool wet, bool muddy, bool lying, bool raised)
        {
            shadow.gameObject.SetActive(!wet && !muddy && !raised && Sanctuary.BridgeLift(at) <= 0f);
            shadow.position = World(at + new Vector2(2f, -2f));
            shadow.localScale = new Vector3(height * (lying ? 0.0125f : 0.0068f), height * 0.0075f, 1f);
            ring.gameObject.SetActive(wet || muddy);
            if (wet || muddy)
            {
                var picture = ring.GetComponent<SpriteRenderer>();
                picture.sprite = muddy ? brown : water;
                picture.sortingOrder = order + 1;
                ring.position = World(at);
                ring.localScale = new Vector3(lying ? wet ? 1.7f : 1.5f : 1f, 1f, 1f) * (height / 130f * (1f + 0.04f * Mathf.Sin(time * 2f + at.x)));
            }
        }

        /// <summary>How much of a drawn pose is under water or in the mud.</summary>
        static float CutOf(PigPose pose, bool muddy) => pose == PigPose.Swimming ? SwimCut : !muddy ? 0f : pose == PigPose.Rolling ? RollCut : pose == PigPose.Asleep ? MudCut : 0f;

        Deed sowDid;

        void SyncHer(float dt)
        {
            bool wet = Sanctuary.IsWater(land.Her), muddy = !wet && land.IsMud(land.Her), rest = land.Doing == Deed.Rest;
            var doing = land.Doing;
            var mood = doing == Deed.Oink ? Mood.Oink : rest ? Mood.Sleepy : doing == Deed.Dig || doing == Deed.Pull ? Mood.Calm : doing != Deed.None ? Mood.Happy : Mood.Calm;
            float cut = wet || muddy ? WadeCut : 0f;
            PigPose? wish = wet ? PigPose.Swimming : rest ? PigPose.Asleep : doing == Deed.Roll ? PigPose.Rolling
                : doing == Deed.Dig || doing == Deed.Pull || doing == Deed.Push || doing == Deed.Eat || doing == Deed.Pick && land.Snack != null && SanctuaryBook.IsMushroom(land.Snack.picture) ? PigPose.Digging
                : land.Leap > 0f ? PigPose.Leaping : (PigPose?)null;
            if (doing == Deed.Nuzzle || doing == Deed.Splash || doing == Deed.Eat || doing == Deed.Munch || land.Self.hop > 0f) sowMotion.Wag(0.5f);
            if (doing == Deed.Oink && sowDid != Deed.Oink) sowMotion.Bump();
            sowDid = doing;
            if (land.Side != sowSide) sowMotion.Turned();
            sowMotion.Update(dt, land.Moving && wish == null, land.StepPhase, wish);
            var posed = sowMotion.Shown is PigPose now ? PigSheet.Hers(now, book.sowHeight, now == PigPose.Asleep ? 0f : CutOf(now, muddy)) : null;
            if (posed != null) sowPicture.sprite = posed;
            else if (moods != null)
            {
                var sprite = moods[(int)mood];
                sprite = Cut(sprite, cut);
                if (sowPicture.sprite != sprite) sowPicture.sprite = sprite;
            }
            if (land.Side != sowSide) { sowSide = land.Side; sowTurned = 0f; }
            sowTurned += dt;
            var pose = CharacterArt.Gait(land.Moving ? land.StepPhase : 0f, time);
            float hop = pose.lift * 1.8f, tilt = land.Moving ? 3f : 0f;
            if (doing == Deed.Dig || doing == Deed.Pull) tilt = (posed ? -2f : 9f) + 7f * Mathf.Abs(Mathf.Sin(time * 9f));
            else if (doing == Deed.Push) tilt = (posed ? 3f : 9f) + 3f * Mathf.Sin(time * 11f);
            else if (doing == Deed.Pick || doing == Deed.Eat) tilt = (posed ? -2f : 4f) + 5f * Mathf.Abs(Mathf.Sin(time * 12f));
            else if (doing == Deed.Roll) tilt = 13f * Mathf.Sin(time * 7f);
            else if (doing == Deed.Splash || doing == Deed.Nuzzle || doing == Deed.Munch) hop = Mathf.Abs(Mathf.Sin(time * 7f)) * 12f;
            if (wet && doing != Deed.Splash) { hop = 2.5f * Mathf.Sin(time * 2.2f); tilt = 2f * Mathf.Sin(time * 1.6f); }
            if (land.Self.hop > 0f) hop = Mathf.Abs(Mathf.Sin(land.Self.hop * 7f)) * 16f;
            hop += Sanctuary.BridgeLift(land.Her);
            var log = land.LogUnder(land.Her, out float lift);
            hop += lift;
            if (land.Leap > 0f && posed != null)
            {
                // Nose up, over, and nose down.
                float t = 1f - land.Leap / Sanctuary.LeapSeconds;
                hop += 16f * Mathf.Sin(t * Mathf.PI);
                tilt = Mathf.Lerp(-9f, 9f, t);
            }
            else if (log != null && doing == Deed.None) tilt += 2.5f * Mathf.Sin(time * 3.4f);   // keeping her balance
            float grow = posed != null || sowPicture.sprite == null || moods == null ? 1f : book.sowHeight / (moods[0].rect.height / moods[0].pixelsPerUnit * HappyHerdGame.PixelsPerUnit);
            sow.position = World(land.Her - new Vector2(0f, hop));
            // The drawing faces left.
            var shape = sowMotion.Shape;
            sow.localScale = new Vector3(-land.Side * grow * pose.scaleX * shape.x * CharacterArt.Turn(sowTurned), grow * pose.scaleY * shape.y, 1f);
            sow.localRotation = Quaternion.Euler(0f, 0f, -land.Side * tilt);
            int order = log != null ? Order(Mathf.Max(land.Her.y, log.Y)) + 2 : Order(land.Her.y);
            sowPicture.sortingOrder = order;
            mud = Mathf.MoveTowards(mud, land.Muddy ? 1f : 0f, dt * 2.5f);
            if (posed != null || moods == null) sowBones.Flat(mud); else sowBones.Bend(sowMotion, mud, cut, 0f, mood == Mood.Calm);
            Around(sowShade, sowRing, land.Her, book.sowHeight, order, wet, muddy, posed, lift > 0f);
            bool indoors = land.Things.Exists(t => t.picture == SanctuaryBook.Shelter && (t.Foot - land.Her).magnitude < 150f);
            sowStraw.gameObject.SetActive(rest && posed != null && !indoors);
            sowStraw.position = World(land.Her + new Vector2(0f, 16f));
            sowStraw.GetComponent<SpriteRenderer>().sortingOrder = order - 1;
        }

        /// <summary>The founder or the vet: on a round, led by the player, or down on the knees at work.</summary>
        class Person
        {
            public Sanctuary.Keeper who;
            public string name, standing;
            public Transform body, shade, ring;
            public SpriteRenderer picture;
            public float side = 1f, turned = 1f;
        }

        Person Put(Sanctuary.Keeper who, string name, string standing)
        {
            var person = new Person { who = who, name = name, standing = standing, side = who.side };
            person.shade = Make(name + "'s Shade", shade, ShadowOrder, root);
            person.body = Make(name, Picture(standing, book.carerHeight), 0, root);
            person.picture = person.body.GetComponent<SpriteRenderer>();
            person.ring = Make(name + "'s Ring", brown, 0, root);
            return person;
        }

        void Sync(Person person, float dt)
        {
            var c = person.who;
            float tall = book.carerHeight;
            bool muddy = land.IsMud(c.at);
            string picture = c.moving ? $"Characters/{person.name}-walk-" + (1 + CharacterArt.WalkFrame(c.step)) : c.Kneels ? $"Characters/{person.name}-kneel" : person.standing;
            var sprite = Cut(Picture(picture, tall) ?? Picture(person.standing, tall), muddy ? 0.06f : 0f);
            if (person.picture.sprite != sprite) person.picture.sprite = sprite;
            if (c.side != person.side) { person.side = c.side; person.turned = 0f; }
            person.turned += dt;
            var pose = CharacterArt.Gait(c.moving ? c.step : 0f, time + 2f);
            land.LogUnder(c.at, out float lift);
            float tilt = c.moving ? 2f : c.Kneels ? 2f + 2.5f * Mathf.Sin(time * 8f) : 0f;
            person.body.position = World(c.at - new Vector2(0f, pose.lift * 1.3f + lift + Sanctuary.BridgeLift(c.at)));
            // Both are drawn looking right.
            person.body.localScale = new Vector3(c.side * pose.scaleX * CharacterArt.Turn(person.turned), pose.scaleY, 1f);
            person.body.localRotation = Quaternion.Euler(0f, 0f, -c.side * tilt);
            int order = Order(c.at.y);
            person.picture.sortingOrder = order;
            Around(person.shade, person.ring, c.at, tall * 0.7f, order, false, muddy, false, lift > 0f);
        }

        /// <summary>A food small enough to lie in the bowl, a wide one too.</summary>
        Sprite Morsel(string name)
        {
            var texture = Resources.Load<Texture2D>(name);
            return texture == null ? null : Picture(name, 34f * Mathf.Min(1f, 1.1f * texture.height / texture.width));
        }

        static readonly Vector2[] Heap = { new Vector2(-15, 9), new Vector2(15, 9), new Vector2(0, 3), new Vector2(-18, 2), new Vector2(18, 2) };

        /// <summary>The bowl, and what is in it: it flies over from the carer's bucket, and goes down as it is eaten.</summary>
        void SyncMeal()
        {
            var meal = land.Meal;
            if (meal != shownMeal)
            {
                foreach (var food in inBowl) Destroy(food.gameObject);
                inBowl.Clear();
                shownMeal = meal;
            }
            bowl.gameObject.SetActive(meal != null);
            bowlFront.gameObject.SetActive(meal != null);
            if (meal == null) return;
            int order = Order(meal.bowl.y) + 2;
            bowl.position = bowlFront.position = World(meal.bowl);
            bowl.GetComponent<SpriteRenderer>().sortingOrder = order;
            bowlFront.GetComponent<SpriteRenderer>().sortingOrder = order + 8;
            float eaten = meal.served ? Mathf.Clamp01(1f - meal.left / Sanctuary.EatSeconds) : 0f;
            for (int i = 0; i < meal.full.Count; i++)
            {
                if (inBowl.Count <= i) inBowl.Add(Make("Food", Morsel(meal.full[i].food.picture), order + 1 + i, root));
                float t = meal.alone ? 1f : Mathf.Clamp01(meal.full[i].since / 0.45f);
                var place = meal.bowl + new Vector2(0f, -19f) + new Vector2(Heap[i % Heap.Length].x, -Heap[i % Heap.Length].y);
                var from = land.Care.at + new Vector2(land.Care.side * -22f, -26f);
                inBowl[i].position = World(Vector2.Lerp(from, place, t) - new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 46f));
                inBowl[i].localScale = Vector3.one * Mathf.Clamp01((1f - eaten) * meal.full.Count - (meal.full.Count - 1 - i) * 0.5f);
                inBowl[i].localRotation = Quaternion.Euler(0f, 0f, (1f - t) * 200f);
            }
        }

        void SyncApples()
        {
            foreach (var apple in land.Apples)
            {
                if (!apples.TryGetValue(apple, out var node))
                {
                    apples[apple] = node = Make("Apple", appleSprite, Order(apple.at.y - 12f), root);
                }
                node.position = World(apple.Now);
                node.localRotation = Quaternion.Euler(0f, 0f, apple.tree == null ? 0f : apple.fall * (apple.number % 2 == 0 ? 220f : -220f));
                node.gameObject.SetActive(apple.tree == null || apple.fall < 1f);   // until then it hangs in the tree
            }
            if (apples.Count == land.Apples.Count) return;
            var gone = new List<Sanctuary.Apple>();
            foreach (var apple in apples.Keys) if (!land.Apples.Contains(apple)) gone.Add(apple);
            foreach (var apple in gone) { Destroy(apples[apple].gameObject); apples.Remove(apple); }
        }

        /// <summary>Something good comes out of the ground and hangs over her for a moment.</summary>
        public void Show(Vector2 from, string picture)
        {
            var node = Make("Treasure", Picture(picture, 50f), Order(2790f), root);
            treasures.Add((node, node.GetComponent<SpriteRenderer>(), from, 0f));
        }

        // ---- The camera ----

        Vector2 at;
        float scale, zoom = 1f, focusLeft, focusNear;
        Vector2? pan, focus;
        bool held;
        Rect window;

        public bool Far { get; private set; }
        /// <summary>Interface units for one unit of the land.</summary>
        public float Scale => scale;

        public void SetFar(bool on) { Far = on; pan = null; focus = null; }

        public void LookAt(Vector2 point, float seconds, float near)
        {
            Far = false;
            pan = null;
            focus = point;
            focusLeft = seconds;
            focusNear = near;
        }

        /// <summary>She is led on: the picture comes back to her.</summary>
        public void Follow() { pan = null; if (Far) Far = false; }

        /// <summary>A finger pushes the land, in interface units.</summary>
        public void Pan(Vector2 by)
        {
            if (Far || scale <= 0f) return;
            focus = null;
            pan = (pan ?? at) - by / scale;
            held = true;
        }

        public void LetGo() => held = false;

        public void Zoom(float by)
        {
            if (Far) { if (by > 1.01f) Far = false; return; }
            zoom = Mathf.Clamp(zoom * by, 0.45f, 1.7f);
        }

        /// <summary>The middle of the picture, kept so that nothing beyond the land shows where that can be helped.</summary>
        public static Vector2 Inside(Vector2 middle, Vector2 window, float scale)
        {
            float halfX = window.x / 2f / scale, halfY = window.y / 2f / scale;
            return new Vector2(halfX * 2f > Sanctuary.Width ? Sanctuary.Width / 2f : Mathf.Clamp(middle.x, halfX, Sanctuary.Width - halfX),
                halfY * 2f > Sanctuary.Height ? Sanctuary.Height / 2f : Mathf.Clamp(middle.y, halfY, Sanctuary.Height - halfY));
        }

        /// <param name="window">Where the land is seen, in interface units from the top-left.</param>
        /// <param name="size">The whole screen in the same units, and how many pixels one is.</param>
        public void Aim(Camera camera, Rect window, Vector2 size, float pixels, float dt)
        {
            if (land == null) return;
            this.window = window;
            float whole = Mathf.Min(window.width / Sanctuary.Width, window.height / Sanctuary.Height), usual = Mathf.Min(window.width, window.height * 1.15f) / book.across;
            float to = Far ? whole : focus != null ? usual * focusNear : usual * zoom;
            bool dinner = land.AtWork && focus == null;
            if (dinner) { to = usual * 1.3f; pan = null; }
            var middle = focus ?? pan ?? (dinner ? land.Shown - new Vector2(0f, 62f) : land.You - new Vector2(0f, 95f));
            if (focus != null && (focusLeft -= dt) < 0f) focus = null;
            middle = Inside(middle, window.size, to);
            if (pan != null && !Far) pan = middle;
            if (scale <= 0f) { scale = to; at = middle; }
            float pace = pan != null && held ? 1f : Mathf.Min(1f, dt * (focus != null ? 3.2f : 6f));
            if ((middle - at).magnitude > 1500f && focus == null && !Far && pan == null) at = middle;
            at += (middle - at) * pace;
            scale += (to - scale) * Mathf.Min(1f, dt * 6f);

            float unit = HappyHerdGame.PixelsPerUnit;
            camera.orthographicSize = size.y / 2f / (scale * unit);
            var off = window.center - size / 2f;
            camera.transform.position = World(at) + new Vector3(-off.x, off.y) / (scale * unit) + new Vector3(0f, 0f, -10f);
        }

        /// <summary>Where a point of the land is in the window, in interface units from the window's top-left, and back.</summary>
        public Vector2 ToWindow(Vector2 point) => (point - at) * scale + window.size / 2f;
        public Vector2 ToLand(Vector2 inWindow) => at + (inWindow - window.size / 2f) / Mathf.Max(0.01f, scale);
    }
}
