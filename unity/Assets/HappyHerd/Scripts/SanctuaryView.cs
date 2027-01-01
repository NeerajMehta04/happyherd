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
        const float GrowSeconds = 1.5f, BlobReach = 2.56f;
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
            public float turned = 1f, side;
        }

        Sanctuary land;
        SanctuaryBook book;
        Transform root;
        readonly List<Stand> stands = new List<Stand>();
        readonly List<Pig> pigs = new List<Pig>();
        readonly Dictionary<Sanctuary.Apple, Transform> apples = new Dictionary<Sanctuary.Apple, Transform>();
        readonly List<(Transform mask, Sanctuary.Friend friend, float size)> greens = new List<(Transform, Sanctuary.Friend, float)>();
        readonly List<SpriteRenderer> green = new List<SpriteRenderer>();
        readonly Dictionary<(Sprite, int), Sprite> cuts = new Dictionary<(Sprite, int), Sprite>();
        readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        readonly List<(Transform node, SpriteRenderer picture, Vector2 at, float t)> treasures = new List<(Transform, SpriteRenderer, Vector2, float)>();
        bool whole;
        /// <summary>For the leaves before her: see-through round her, with a soft rim.</summary>
        Material seeThrough;
        MaterialPropertyBlock leaves;
        static readonly int Window = Shader.PropertyToID("_Window"), Open = Shader.PropertyToID("_Open");
        /// <summary>Where the five bunches hang in a bush's picture of 230 by 190, and how tall one is.</summary>
        static readonly Vector2[] Bunches = { new Vector2(65, 40), new Vector2(131, 22), new Vector2(187, 58), new Vector2(91, 104), new Vector2(155, 112) };
        const float Bunch = 54f / 190f;
        /// <summary>How far round her the leaves are see-through.</summary>
        const float WindowReach = 104f;

        Transform sow, sowShade, sowRing, sowStraw;
        SpriteRenderer sowPicture;
        Sprite[] moods;
        Sprite[][] walking;
        float sowSide = -1f, sowTurned = 1f, mud, time;
        Sprite shade, water, brown, appleSprite;

        static Vector3 World(Vector2 p) => HappyHerdGame.ToWorld(p + Offset, 480f);
        static int Order(float y) => StandOrder + Mathf.RoundToInt(Mathf.Clamp(y, 0f, 2800f) * 2f);

        /// <param name="moods">The sow's faces by Mood, and her steps under each; as on the field.</param>
        public void Init(Sprite[] moods, Sprite[][] walking)
        {
            this.moods = moods;
            this.walking = walking;
        }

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
                water = Ring(Color.white);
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
            sowRing = Make("Her Ring", water, 0, root);
            sowStraw = Bed(land.Her);
            zoom = 1f;
            Far = false;
            pan = null;
            focus = null;
            at = land.Her;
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
            green.Clear();
            treasures.Clear();
            whole = false;
        }

        static Transform Make(string name, Sprite sprite, int order, Transform parent) => HappyHerdGame.Make(name, sprite, order, parent);

        /// <summary>A ring of water round someone: it is before her and at her sides, never across her.</summary>
        static Sprite Ring(Color edge)
        {
            var p = new Painter(new Rect(-54, -16, 108, 32));
            p.Ellipse(0, 0, 52, 14, edge);
            return Repaint(p, (x, y, c) =>
            {
                float far = Mathf.Sqrt(x * x / (48.5f * 48.5f) + y * y / (11.2f * 11.2f));
                c.a *= Mathf.Clamp01((far - 0.94f) / 0.06f) * (y > 0f ? Mathf.Clamp01((Mathf.Abs(x) - 40f) / 8f) : 1f);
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
            for (int i = 0; i < 4; i++)
            {
                var piece = Piece("sanctuary-floor-" + (i + 1), i % 2 * Sanctuary.Width / 2f, i / 2 * Sanctuary.Height / 2f, Sanctuary.Width / 2f, GreenOrder + i);   // each its own: pieces that share an order can be given each other's picture
                if (piece == null) continue;
                var picture = piece.GetComponent<SpriteRenderer>();
                picture.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                green.Add(picture);
            }
            foreach (var circle in Sanctuary.Heart) Green(circle, circle.z, null);
            if (seeThrough == null && Resources.Load<Shader>("Shaders/SeeThrough") is Shader shader && shader != null) seeThrough = new Material(shader);
            leaves ??= new MaterialPropertyBlock();
        }

        static SpriteMask Mask(string name, Transform parent, Texture2D blob, int from, int to)
        {
            var mask = new GameObject(name).AddComponent<SpriteMask>();
            mask.transform.SetParent(parent, false);
            mask.sprite = Sprite.Create(blob, new Rect(0, 0, blob.width, blob.height), new Vector2(0.5f, 0.5f), blob.width * HappyHerdGame.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            mask.alphaCutoff = 0.5f;
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = from;
            mask.frontSortingOrder = to;
            return mask;
        }

        /// <summary>A brushy patch through which the green land shows.</summary>
        void Green(Vector2 middle, float reach, Sanctuary.Friend friend)
        {
            if (reach <= 0f) return;
            var texture = Resources.Load<Texture2D>("Places/sanctuary-blob");
            if (texture == null) return;
            var mask = Mask("Green", root, texture, WildOrder, FlatOrder - 1);
            mask.transform.position = World(middle);
            greens.Add((mask.transform, friend, reach * BlobReach));
            mask.transform.localScale = Vector3.one * (friend != null && friend == land.Growing ? 0f : reach * BlobReach);
        }

        static bool Flat(string picture) => picture == SanctuaryBook.Mud || picture == SanctuaryBook.Soil || picture == SanctuaryBook.Garden || picture == SanctuaryBook.SunflowerBed;
        /// <summary>How far behind its foot someone may stand and still be in front of it: inside the shelter, or on the bridge.</summary>
        static float Depth(HomeThing thing) => thing.picture == SanctuaryBook.Shelter ? 80f : thing.picture == SanctuaryBook.Bridge ? 112f : 0f;
        static bool Tree(string picture) => picture == SanctuaryBook.Oak || picture == SanctuaryBook.AppleTree || picture == SanctuaryBook.FriendshipTree;

        void Put(HomeThing thing, Sanctuary.Friend owner)
        {
            bool log = thing.picture == SanctuaryBook.Log, flat = Flat(thing.picture);
            bool berries = thing.picture == SanctuaryBook.Berries;
            string shown = berries ? SanctuaryBook.BareBush : thing.picture;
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
            bool all = land.Whole;
            if (all != whole)
            {
                whole = all;
                foreach (var piece in green) piece.maskInteraction = all ? SpriteMaskInteraction.None : SpriteMaskInteraction.VisibleInsideMask;
            }
            foreach (var (mask, friend, size) in greens)
            {
                float t = friend != null && friend == land.Growing ? Mathf.Clamp01(land.Grown / GrowSeconds) : 1f;
                mask.localScale = Vector3.one * (size * (1f - Mathf.Pow(1f - t, 3f)));
            }
            foreach (var stand in stands) Sync(stand, dt);
            var tree = land.Things.Find(t => t.picture == SanctuaryBook.FriendshipTree);
            for (int i = 0; i < pigs.Count; i++) Sync(pigs[i], i, tree, dt);
            SyncHer(dt);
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
                    // One bunch after another ripens.
                    float ripe = Mathf.Clamp01(land.Size(thing) * 1.8f - i * 0.2f);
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
                var sprite = (land.Her - thing.Foot).magnitude < 270f ? stand.alert : stand.calm;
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
            var at = World(land.Her - new Vector2(0f, 54f));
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

        bool Behind(Stand stand, float deep) => !Far && land.Her.y < stand.thing.y - deep && land.Her.y > stand.thing.y - stand.thing.height * 0.98f && Mathf.Abs(land.Her.x - stand.thing.x) < stand.half;

        void Sync(Pig pig, int index, HomeThing tree, float dt)
        {
            var f = pig.friend;
            float height = book.friendHeight * f.size;
            bool wet = Sanctuary.IsWater(f.at), muddy = !wet && land.IsMud(f.at), nest = f.Settled && f.home.life == HomeLife.Rest;
            bool digs = f.eating > 0f || f.Settled && f.home.life == HomeLife.Dig, lies = nest || muddy && f.Settled;
            // In the mud she turns on her back now and then, and always when the sow does.
            bool rolls = lies && muddy && (land.Doing == Deed.Roll || Mathf.Repeat(time + f.phase * 3f, 13f) < 3.5f), runs = f.moving && (f.apple != null || f.called > 0f) && !wet && !muddy;
            var log = land.LogUnder(f.at, out float lift);
            float gallop = Mathf.Abs(Mathf.Sin(f.step * 0.5f));
            bool leaps = f.moving && (log != null || runs && gallop > 0.45f);
            // Whoever lies in the mud is muddy too.
            pig.picture.color = Color.Lerp(pig.picture.color, muddy ? new Color(0.88f, 0.75f, 0.62f) : Color.white, Mathf.Clamp01(dt * 3f));
            float cut = wet || muddy ? WadeCut : 0f;
            int frame = f.moving ? 1 + CharacterArt.WalkFrame(f.step) : 0;
            var posed = wet ? PigSheet.Pose(f.name, PigPose.Swimming, height, SwimCut) : rolls ? PigSheet.Pose(f.name, PigPose.Rolling, height, RollCut) : lies ? PigSheet.Pose(f.name, PigPose.Asleep, height, muddy ? MudCut : 0f)
                : digs && !muddy ? PigSheet.Pose(f.name, PigPose.Digging, height) : leaps ? PigSheet.Pose(f.name, PigPose.Leaping, height) : null;
            var sprite = posed ?? PigSheet.Pig(f.name, frame, height, cut) ?? Cut(PigCoats.Standing(f.name, book.friendHeight, 0f), cut);
            if (pig.picture.sprite != sprite) pig.picture.sprite = sprite;
            if (f.side != pig.side) { pig.side = f.side; pig.turned = 0f; }
            pig.turned += dt;
            var pose = CharacterArt.Gait(f.moving ? f.step : 0f, time + f.phase);
            float hop = f.hop > 0f ? Mathf.Abs(Mathf.Sin(f.hop * 7f)) * 16f : pose.lift * 1.6f, tilt = 0f;
            if (f.eating > 0f) tilt = (posed ? 0f : 6f) + 5f * Mathf.Abs(Mathf.Sin(time * 12f));
            else if (digs) tilt = (posed ? -1f : 7f) + 5f * Mathf.Max(0f, Mathf.Sin(time * 3f + f.phase));
            else if (rolls) tilt = 11f * Mathf.Sin(time * 6f + f.phase);
            else if (runs) hop = 13f * gallop;
            else if (wet) { hop = 2.5f * Mathf.Sin(time * 2.2f + f.phase); tilt = 2f * Mathf.Sin(time * 1.6f + f.phase); }
            hop += Sanctuary.BridgeLift(f.at);
            hop += lift;
            int order = log != null ? Order(Mathf.Max(f.at.y, log.Y)) + 1 : Order(f.at.y);
            pig.body.position = World(f.at - new Vector2(0f, hop));
            pig.body.localScale = new Vector3(-f.side * pose.scaleX * CharacterArt.Turn(pig.turned), pose.scaleY, 1f);
            pig.body.localRotation = Quaternion.Euler(0f, 0f, -f.side * tilt);
            pig.picture.sortingOrder = order;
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
                var at = World(land.Her - new Vector2(0f, 54f));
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
                ring.localScale = new Vector3(lying ? 1.5f : 1f, 1f, 1f) * (height / 130f * (1f + 0.04f * Mathf.Sin(time * 2f + at.x)));
            }
        }

        void SyncHer(float dt)
        {
            bool wet = Sanctuary.IsWater(land.Her), muddy = !wet && land.IsMud(land.Her), rest = land.Doing == Deed.Rest;
            var doing = land.Doing;
            var mood = doing == Deed.Oink ? Mood.Oink : rest ? Mood.Sleepy : doing == Deed.Dig || doing == Deed.Pull ? Mood.Calm : doing != Deed.None ? Mood.Happy : Mood.Calm;
            float cut = wet || muddy ? WadeCut : 0f;
            var posed = wet ? PigSheet.Hers(PigPose.Swimming, book.sowHeight, SwimCut) : rest ? PigSheet.Hers(PigPose.Asleep, book.sowHeight)
                : doing == Deed.Roll ? PigSheet.Hers(PigPose.Rolling, book.sowHeight, RollCut)
                : doing == Deed.Dig || doing == Deed.Pull || doing == Deed.Push || doing == Deed.Pick && land.Snack != null && SanctuaryBook.IsMushroom(land.Snack.picture) ? PigSheet.Hers(PigPose.Digging, book.sowHeight)
                : land.Leap > 0f ? PigSheet.Hers(PigPose.Leaping, book.sowHeight) : null;
            if (posed != null) sowPicture.sprite = posed;
            else if (moods != null)
            {
                var sprite = moods[(int)mood];
                if (land.Moving && walking != null && walking[(int)mood] != null) sprite = walking[(int)mood][CharacterArt.WalkFrame(land.StepPhase)];
                sprite = Cut(sprite, cut);
                if (sowPicture.sprite != sprite) sowPicture.sprite = sprite;
            }
            if (land.Side != sowSide) { sowSide = land.Side; sowTurned = 0f; }
            sowTurned += dt;
            var pose = CharacterArt.Gait(land.Moving ? land.StepPhase : 0f, time);
            float hop = pose.lift * 1.8f, tilt = land.Moving ? 3f : 0f;
            if (doing == Deed.Dig || doing == Deed.Pull) tilt = (posed ? -2f : 9f) + 7f * Mathf.Abs(Mathf.Sin(time * 9f));
            else if (doing == Deed.Push) tilt = (posed ? 3f : 9f) + 3f * Mathf.Sin(time * 11f);
            else if (doing == Deed.Pick) tilt = (posed ? -2f : 4f) + 5f * Mathf.Abs(Mathf.Sin(time * 12f));
            else if (doing == Deed.Roll) tilt = 13f * Mathf.Sin(time * 7f);
            else if (doing == Deed.Splash || doing == Deed.Nuzzle || doing == Deed.Munch) hop = Mathf.Abs(Mathf.Sin(time * 7f)) * 12f;
            if (wet && doing != Deed.Splash) { hop = 2.5f * Mathf.Sin(time * 2.2f); tilt = 2f * Mathf.Sin(time * 1.6f); }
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
            sow.localScale = new Vector3(-land.Side * grow * pose.scaleX * CharacterArt.Turn(sowTurned), grow * pose.scaleY, 1f);
            sow.localRotation = Quaternion.Euler(0f, 0f, -land.Side * tilt);
            int order = log != null ? Order(Mathf.Max(land.Her.y, log.Y)) + 2 : Order(land.Her.y);
            sowPicture.sortingOrder = order;
            mud = Mathf.MoveTowards(mud, land.Muddy ? 1f : 0f, dt * 2.5f);
            sowPicture.color = Color.Lerp(Color.white, new Color(0.78f, 0.6f, 0.45f), mud);
            Around(sowShade, sowRing, land.Her, book.sowHeight, order, wet, muddy, posed, lift > 0f);
            bool indoors = land.Things.Exists(t => t.picture == SanctuaryBook.Shelter && (t.Foot - land.Her).magnitude < 150f);
            sowStraw.gameObject.SetActive(rest && !indoors);
            sowStraw.position = World(land.Her + new Vector2(0f, 16f));
            sowStraw.GetComponent<SpriteRenderer>().sortingOrder = order - 1;
        }

        void SyncApples()
        {
            foreach (var apple in land.Apples)
            {
                if (!apples.TryGetValue(apple, out var node))
                {
                    apples[apple] = node = Make("Apple", appleSprite, Order(apple.at.y - 12f), root);
                }
                node.position = World(apple.at - new Vector2(0f, apple.fall * apple.fall * 260f));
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
            var middle = focus ?? pan ?? land.Her - new Vector2(0f, 95f);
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
