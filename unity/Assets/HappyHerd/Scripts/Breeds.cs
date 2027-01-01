using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The markings painted over a freed pig's coat.</summary>
    public enum CoatPattern
    {
        /// <summary>One colour all over.</summary>
        Plain = 0,
        /// <summary>A few clear round spots (Gloucestershire Old Spots).</summary>
        Spots = 1,
        /// <summary>Big patches (Kunekune).</summary>
        Patches = 2,
        /// <summary>Broad, hairy streaks down her body and a grizzled face (Ossabaw Island Hog).</summary>
        Brindled = 3,
        /// <summary>A band over the shoulders and front legs (British Saddleback, Hampshire).</summary>
        Band = 4,
        /// <summary>A face of the other colour (Hereford).</summary>
        Face = 6,
        /// <summary>Small flecks on her belly only (Red Wattle).</summary>
        BellyFlecks = 7,
    }

    /// <summary>Parts of a pig that can have a colour of their own.</summary>
    [System.Flags]
    public enum PigParts
    {
        None = 0,
        Snout = 1,
        /// <summary>All four feet.</summary>
        Feet = 2,
        /// <summary>The back feet only.</summary>
        HindFeet = 4,
        TailTip = 8,
        /// <summary>A stripe down the middle of her face.</summary>
        Blaze = 16,
        EyeRims = 32,
        Belly = 64,
    }

    /// <summary>The places on a pig a spot or patch can sit. Each drawn pose says where it shows them (<see cref="PigLayout.places"/>).</summary>
    public enum PigPlace
    {
        /// <summary>Anywhere on her head but the ears: the spot says where, as seen when she stands.</summary>
        Head = -1,
        LeftEar = 0, RightEar, Shoulder, Foreleg, Back, Loin, Flank, Rump, Haunch,
    }

    /// <summary>One spot or patch of a pig. It belongs to a place on her body, so it stays there whatever she does.</summary>
    public readonly struct PigSpot
    {
        public readonly PigPlace place;
        /// <summary>On her head: where, in the standing picture.</summary>
        public readonly Vector2 at;
        /// <summary>Of the standing picture's height.</summary>
        public readonly float radius;
        /// <summary>In the second colour of her markings.</summary>
        public readonly bool second;
        public PigSpot(float x, float y, float radius, bool second = false) { place = PigPlace.Head; at = new Vector2(x, y); this.radius = radius; this.second = second; }
        public PigSpot(PigPlace place, float radius, bool second = false) { this.place = place; at = default; this.radius = radius; this.second = second; }
    }

    /// <summary>
    /// Each of the 20 pigs is a real breed, so she looks like herself in her crate, on the field and in the
    /// Sanctuary, and the journal can say a line about her kind. They all share the sow's drawing: only the colours
    /// are the breed's own. Never the sow's pink.
    /// </summary>
    public static class Breeds
    {
        /// <summary>A breed's colours. Clear (or empty) means she has none of that.</summary>
        public class Breed
        {
            public string name, note, coat, marks = White, marks2, partColour = White, skin;
            public CoatPattern pattern;
            public PigParts parts;
            /// <summary>How strongly the bare skin shows at her snout, ears and cheeks.</summary>
            public float skinShare;
            public float size = 1f;
        }

        const string Black = "#2B2A2F", White = "#F6F1E9", PinkSkin = "#EFA79E";

        /// <summary>By quest id.</summary>
        public static readonly IReadOnlyDictionary<string, Breed> Defaults = new Dictionary<string, Breed>
        {
            ["child-bond"] = new Breed { name = "Red Wattle", note = "Red Wattles have a little tassel of skin, a wattle, on each side of the neck.",
                coat = "#BC4E30", pattern = CoatPattern.BellyFlecks, marks = "#3A211C" },
            ["photographer"] = new Breed { name = "Berkshire", note = "One of the oldest English breeds: black, with white feet, snout and tail tip.",
                coat = Black, parts = PigParts.Snout | PigParts.Feet | PigParts.TailTip },
            ["investigator"] = new Breed { name = "Gloucestershire Old Spots", note = "Once called the orchard pig: they grazed under apple trees and ate the windfalls.",
                coat = "#F5EBE1", pattern = CoatPattern.Spots, marks = Black, skin = PinkSkin, skinShare = 0.5f },
            ["scientist"] = new Breed { name = "Vietnamese Pot-bellied", note = "Small and round, with a dipped back and a big belly.",
                coat = "#666B78", parts = PigParts.Belly | PigParts.Feet, partColour = "#A9ACB4", size = 0.9f },
            ["journalist"] = new Breed { name = "British Saddleback", note = "Black with a white band over the shoulders and front legs. A rare breed.",
                coat = Black, pattern = CoatPattern.Band, parts = PigParts.Snout | PigParts.HindFeet | PigParts.TailTip },
            ["kind-vet"] = new Breed { name = "Tamworth", note = "The ginger pig: one of the oldest breeds, and good at finding food in woods.",
                coat = "#BC6E3E" },
            ["chef"] = new Breed { name = "Mangalica", note = "Grows a thick curly coat, like a sheep's. The skin under it is dark.",
                coat = "#E9CF97", parts = PigParts.Snout | PigParts.EyeRims | PigParts.TailTip, partColour = "#4B4145" },
            ["filmmaker"] = new Breed { name = "Hereford", note = "Red with a white face and white legs, like Hereford cattle.",
                coat = "#9A3D25", pattern = CoatPattern.Face, parts = PigParts.Feet, skin = PinkSkin, skinShare = 0.25f },
            ["tech-founder"] = new Breed { name = "Göttingen Minipig", note = "A small breed, about the size of a big dog.",
                coat = "#F3D2B8", skin = PinkSkin, skinShare = 0.5f, size = 0.85f },
            ["whistleblower"] = new Breed { name = "Duroc", note = "Deep red, with ears that tip forward. Known for being calm and gentle.",
                coat = "#7B2D1D" },
            ["schoolteacher"] = new Breed { name = "Kunekune", note = "From New Zealand: its name means fat and round. Loves to graze grass.",
                coat = "#EFDDBC", pattern = CoatPattern.Patches, marks = Black, marks2 = "#BF6F30", size = 0.9f },
            ["lawyer"] = new Breed { name = "Ossabaw Island Hog", note = "Black and golden tan. Lived wild on an island off Georgia, in America, for hundreds of years.",
                coat = "#2C292A", pattern = CoatPattern.Brindled, marks = "#BE8C56", marks2 = "#A8978A",
                parts = PigParts.Snout, partColour = "#75686A" },
            ["ballot-organizer"] = new Breed { name = "Large White", note = "A big white pig with ears that stand up, and pink skin under the white.",
                coat = "#FAF1EE", skin = "#F0958F", skinShare = 0.8f },
            ["sanctuary-founder"] = new Breed { name = "British Landrace", note = "White and long, with ears that flop over its eyes.",
                coat = "#ECE8E4", skin = "#DDB9B4", skinShare = 0.35f },
            ["env-lawyer"] = new Breed { name = "Meishan", note = "From China, with deep wrinkles and huge floppy ears.",
                coat = "#4F474D", parts = PigParts.Feet, skin = "#8F5F6C", skinShare = 0.6f },
            ["author"] = new Breed { name = "Hampshire", note = "Black with a white belt round its shoulders and front legs.",
                coat = Black, pattern = CoatPattern.Band },
            ["corp-ethics"] = new Breed { name = "Poland China", note = "Black with white markings on the face, feet and tail.",
                coat = Black, parts = PigParts.Blaze | PigParts.Snout | PigParts.Feet | PigParts.TailTip },
            ["politician"] = new Breed { name = "Guinea Hog", note = "A small black pig once kept on farms in the American South.",
                coat = "#3A2D2B", size = 0.85f },
            ["butcher-redemption"] = new Breed { name = "Large Black", note = "Britain's only all-black pig, with long ears over its eyes. A rare breed.",
                coat = "#262A35" },
            ["news-crew"] = new Breed { name = "Chester White", note = "A white breed from Chester County, Pennsylvania.",
                coat = "#F4E5C6", skin = "#E8B08F", skinShare = 0.4f },
        };

        /// <summary>
        /// The spotted pigs' own spots, by quest id: the same ones in every picture of her. What her head hides when
        /// she stands facing us (shoulder, back, loin) shows from the side.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, PigSpot[]> Spots = new Dictionary<string, PigSpot[]>
        {
            ["investigator"] = new[]
            {
                new PigSpot(0.307f, 0.202f, 0.037f), new PigSpot(0.445f, 0.222f, 0.029f), new PigSpot(0.733f, 0.272f, 0.044f), new PigSpot(0.190f, 0.557f, 0.027f),
                new PigSpot(0.744f, 0.545f, 0.031f), new PigSpot(0.635f, 0.624f, 0.025f), new PigSpot(0.479f, 0.659f, 0.020f),
                new PigSpot(PigPlace.Flank, 0.028f), new PigSpot(PigPlace.Rump, 0.026f), new PigSpot(PigPlace.Shoulder, 0.033f), new PigSpot(PigPlace.Back, 0.040f), new PigSpot(PigPlace.Loin, 0.031f),
            },
            ["schoolteacher"] = new[]
            {
                new PigSpot(PigPlace.LeftEar, 0.072f), new PigSpot(PigPlace.RightEar, 0.080f, true), new PigSpot(0.199f, 0.567f, 0.062f), new PigSpot(0.395f, 0.675f, 0.064f, true),
                new PigSpot(PigPlace.Haunch, 0.072f, true), new PigSpot(PigPlace.Foreleg, 0.046f), new PigSpot(PigPlace.Back, 0.085f),
            },
        };

        /// <summary>Gives a quest its default breed, if it has none yet (a quest book saved before breeds).</summary>
        public static void Apply(Quest quest, bool overwrite = false)
        {
            if (!overwrite && !string.IsNullOrEmpty(quest.breed)) return;
            if (!Defaults.TryGetValue(quest.id, out var b)) return;
            quest.breed = b.name;
            quest.breedNote = b.note;
            quest.coat = Painter.Hex(b.coat);
            quest.pattern = b.pattern;
            quest.marks = Painter.Hex(b.marks);
            quest.marks2 = b.marks2 == null ? Color.clear : Painter.Hex(b.marks2);
            quest.parts = b.parts;
            quest.partColour = Painter.Hex(b.partColour);
            var skin = b.skin == null ? Color.clear : Painter.Hex(b.skin);
            quest.skin = new Color(skin.r, skin.g, skin.b, b.skinShare);
            quest.size = b.size;
        }
    }

    /// <summary>
    /// Finds each freed pig's breed by name, for the views that only know her name (the field, the Sanctuary).
    /// The game hands it the quest book; without one, a pig gets a plain cream coat.
    /// </summary>
    public static class PigCoats
    {
        static readonly Dictionary<string, Quest> byName = new Dictionary<string, Quest>();
        static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> painted = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> laughing = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D[]> walks = new Dictionary<string, Texture2D[]>();
        static readonly Quest Unknown = new Quest { coat = Painter.Hex("#FFF2D8"), marks = Color.white, size = 1f };

        public static void Use(QuestBook book)
        {
            byName.Clear();
            pictures.Clear();
            painted.Clear();
            walks.Clear();
            laughing.Clear();
            crated.Clear();
            if (book == null) return;
            foreach (var quest in book.quests)
                if (!string.IsNullOrEmpty(quest.pigName)) byName[quest.pigName] = quest;
        }

        /// <summary>The quest that frees the pig called <paramref name="name"/> (her coat, pattern and breed).</summary>
        public static Quest Of(string name) => name != null && byName.TryGetValue(name, out var quest) ? quest : Unknown;

        /// <summary>The sow's calm drawing, cut out at twice the size so the breeds' markings can be painted finely.</summary>
        public static Texture2D Drawing => Resources.Load<Texture2D>("Characters/sow-calm-large") ?? Resources.Load<Texture2D>("Characters/sow-calm");

        /// <summary>
        /// The drawing in her breed's coat, painted the first time it is asked for. The game asks ahead, one pig at a
        /// time, so a crowd (the Sanctuary) doesn't have to wait for its paint.
        /// </summary>
        public static Texture2D Painted(string name)
        {
            var quest = Of(name);
            string key = quest.id ?? "";
            if (!painted.TryGetValue(key, out var texture))
                painted[key] = texture = CharacterArt.Recoat(Drawing, quest, PigLayout.Standing, quest.id);
            return texture;
        }

        /// <summary>Her drawn standing picture in her breed's coat (cached), or null when the sow's picture is missing.</summary>
        public static Sprite Standing(string name, float height, float feet)
        {
            var quest = Of(name);
            height *= quest.size > 0f ? quest.size : 1f;
            string key = name + "@" + height + "/" + feet;
            if (pictures.TryGetValue(key, out var sprite)) return sprite;
            var texture = Painted(name);
            sprite = texture == null ? null : CharacterArt.Sized(texture, height, feet);
            pictures[key] = sprite;
            return sprite;
        }

        /// <summary>Her, laughing with her eyes shut, in her breed's coat, for her rescue; null without the picture.</summary>
        public static Sprite Laughing(string name)
        {
            var quest = Of(name);
            string id = quest.id ?? "";
            if (!laughing.TryGetValue(id, out var texture) || texture == null)
                laughing[id] = texture = CoatArt.Paint(Laugh, quest, PigLayout.Laughing, quest.id, false);
            return texture == null ? null : CharacterArt.Sized(texture, 51f, 14f);
        }

        static Texture2D Laugh => Resources.Load<Texture2D>("Characters/sow-happy-large");

        /// <summary>
        /// Her two walking pictures in her breed's coat, sized like <see cref="Standing"/>: the same pig with her legs
        /// stepping. Null without the pictures. Painted when first asked for: only pigs on the field walk.
        /// </summary>
        public static Sprite[] Walking(string name, float height, float feet)
        {
            var quest = Of(name);
            string id = quest.id ?? "";
            if (!walks.TryGetValue(id, out var steps))
                walks[id] = steps = CoatArt.Walk(Drawing, Steps(), WalkLine, quest, PigLayout.Standing, quest.id);
            if (steps == null) return null;
            height *= quest.size > 0f ? quest.size : 1f;
            return new[] { CharacterArt.Sized(steps[0], height, feet), CharacterArt.Sized(steps[1], height, feet) };
        }

        /// <summary>
        /// Paints her standing and walking a little each frame, while her visitor is on the field, so nothing stops for
        /// it when she is freed. Whatever is asked for sooner is painted at once instead.
        /// </summary>
        public static System.Collections.IEnumerator PaintAhead(string name)
        {
            var quest = Of(name);
            string id = quest.id ?? "";
            if (!walks.ContainsKey(id))
            {
                var walk = CoatArt.WalkSlowly(Drawing, Steps(), WalkLine, quest, PigLayout.Standing, quest.id, false, (standing, steps) =>
                {
                    if (!painted.ContainsKey(id)) painted[id] = standing();
                    if (!walks.ContainsKey(id)) walks[id] = steps;
                });
                while (walk.MoveNext()) yield return null;
            }
            if (laughing.ContainsKey(id)) yield break;
            // The same way for her laughing picture: with no legs to step, only the whole of it is painted.
            var laugh = CoatArt.WalkSlowly(Laugh, new Texture2D[0], 0f, quest, PigLayout.Laughing, quest.id, false, (whole, _) =>
            {
                if (!laughing.ContainsKey(id)) laughing[id] = whole();
            });
            while (laugh.MoveNext()) yield return null;
        }

        static readonly Dictionary<string, Texture2D[]> crated = new Dictionary<string, Texture2D[]>();

        /// <summary>Her in her crate in her breed's coat: lying, blinking, looking up. Null until <see cref="PaintCrates"/> has painted her.</summary>
        public static Texture2D[] Crated(Quest quest) => crated.TryGetValue(quest.id ?? "", out var pictures) ? pictures : null;

        /// <summary>
        /// Paints these pigs in their crates one row of a picture at a time. Four of them all at once would stop the
        /// game for seconds, so it is done little by little long before she is taken to them.
        /// </summary>
        public static System.Collections.IEnumerator PaintCrates(PlaceSettings place, IEnumerable<Quest> quests)
        {
            Texture2D lying = PlaceArt.Picture(place, "crate-sow"), blink = PlaceArt.Picture(place, "crate-sow-blink"), up = PlaceArt.Picture(place, "crate-sow-up");
            if (lying == null) yield break;
            foreach (var quest in new List<Quest>(quests))
            {
                string id = quest.id ?? "";
                if (crated.ContainsKey(id)) continue;
                var made = new Texture2D[3];
                (Color32[], Color32[]) twin = default;
                var work = CoatArt.PaintSlowly(lying, quest, PigLayout.Lying, id, default, (t, drawn, painted) => { made[0] = t; twin = (drawn, painted); });
                while (work.MoveNext()) yield return null;
                work = CoatArt.PaintSlowly(blink, quest, PigLayout.Lying, id, twin, (t, _, __) => made[1] = t);
                while (work.MoveNext()) yield return null;
                work = CoatArt.PaintSlowly(up, quest, PigLayout.LookingUp, id, default, (t, _, __) => made[2] = t);
                while (work.MoveNext()) yield return null;
                made[0] ??= lying;
                crated[id] = new[] { made[0], made[1] ?? made[0], made[2] ?? made[0] };
            }
        }

        /// <summary>For the small pictures of the Sanctuary (the editor paints them): her standing and her two steps, readable.</summary>
        public static Texture2D[] ForSheet(Quest quest)
        {
            var steps = CoatArt.Walk(Drawing, Steps(), WalkLine, quest, PigLayout.Standing, quest.id, true);
            var standing = CoatArt.Paint(Drawing, quest, PigLayout.Standing, quest.id, true);
            return steps == null || standing == null ? null : new[] { standing, steps[0], steps[1] };
        }

        static Texture2D[] Steps() => new[] { Resources.Load<Texture2D>("Characters/sow-walk-1-large"), Resources.Load<Texture2D>("Characters/sow-walk-2-large") };

        /// <summary>Above this share of the height the walking pictures are the standing one.</summary>
        const float WalkLine = 0.26f;
    }

    /// <summary>
    /// Where the parts of a drawn pig picture are, from its top-left corner as fractions (y down; sizes are
    /// fractions of the picture's height), so a marking lands on her face, shoulders or feet.
    /// </summary>
    public struct PigLayout
    {
        /// <summary>The middle and half-size of an oval; no size means the picture doesn't show that part.</summary>
        public struct Oval
        {
            public Vector2 middle, half;
            public Oval(float x, float y, float across, float down) { middle = new Vector2(x, y); half = new Vector2(across, down); }
        }

        public Oval head, face, snout, belly, leftEye, rightEye;
        /// <summary>An open mouth: its red inside and her tongue keep the drawing's colours.</summary>
        public Oval mouth;
        /// <summary>Below this line are her feet; right of <see cref="hind"/> (a fraction of the width) the back ones.</summary>
        public float feet, hind;
        /// <summary>Her feet one by one, where no single line has them all below it; null: everything under <see cref="feet"/>.</summary>
        public Oval[] hooves;
        /// <summary>The band over the shoulders and front legs (her head stays in front of it).</summary>
        public Rect band;
        public Vector2 tail; public float tailRadius;
        /// <summary>An ear that hangs in front of the band.</summary>
        public Oval ear;
        /// <summary>Round her head and ears, along the drawing's own line: her head's marks stay inside it and her body's outside.</summary>
        public Vector2[] headLine;
        /// <summary>The band where no upright one fits: her shoulders and front legs in this pose. It may run under her head.</summary>
        public Vector2[] belt;
        /// <summary>Where this picture shows each <see cref="PigPlace"/>; (0, 0): hidden.</summary>
        public Vector2[] places;
        /// <summary>Her body from the side: the top of her shoulders, the root of her tail and the middle of her belly. None: seen from the front.</summary>
        public Vector2[] side;
        /// <summary>How big her body is beside the standing picture's.</summary>
        public float bodyScale;
        /// <summary>
        /// Where her snout would be if she faced us as she does standing, when her head is turned another way or bent
        /// down: the marks of her cheeks and brow go by this. None: where it is.
        /// </summary>
        public Vector2 turned;
        /// <summary>Her head is where it is in the standing picture.</summary>
        public bool upright;
        /// <summary>
        /// The outline of the piglets beside her, if the picture has any. Each has the family's coat for itself: their
        /// own small belts (between the heights <see cref="youngBelt"/>) or spots, never hers running on over them.
        /// </summary>
        public Vector2[] young;
        public Vector2 youngBelt;
        /// <summary>Round everything that is pig, so rust on the crate keeps its colour. None: the picture is only her.</summary>
        public Vector2[] pigs;

        /// <summary><c>sow-calm</c>: facing us, a big head over a small body, the tail on the right.</summary>
        public static readonly PigLayout Standing = new PigLayout
        {
            upright = true,
            head = new Oval(0.468f, 0.404f, 0.350f, 0.319f),
            face = new Oval(0.430f, 0.430f, 0.250f, 0.270f),
            snout = new Oval(0.379f, 0.458f, 0.113f, 0.088f),
            leftEye = new Oval(0.274f, 0.325f, 0.058f, 0.063f),
            rightEye = new Oval(0.595f, 0.328f, 0.066f, 0.064f),
            belly = new Oval(0.560f, 0.830f, 0.170f, 0.075f),
            feet = 0.875f, hind = 0.600f,
            band = new Rect(0.285f, 0.60f, 0.305f, 0.45f),
            tail = new Vector2(0.83f, 0.64f), tailRadius = 0.05f,
            bodyScale = 1.00f, places = new[]
            {
                new Vector2(0.164f, 0.117f), new Vector2(0.763f, 0.114f), new Vector2(0.000f, 0.000f), new Vector2(0.553f, 0.915f), new Vector2(0.000f, 0.000f), new Vector2(0.000f, 0.000f),
                new Vector2(0.663f, 0.751f), new Vector2(0.778f, 0.695f), new Vector2(0.759f, 0.775f),
            },
            headLine = new[]
            {
                new Vector2(0.052f, 0.248f), new Vector2(0.060f, 0.211f), new Vector2(0.062f, 0.131f), new Vector2(0.074f, 0.114f), new Vector2(0.159f, 0.069f), new Vector2(0.210f, 0.035f),
                new Vector2(0.229f, 0.029f), new Vector2(0.280f, 0.050f), new Vector2(0.335f, 0.095f), new Vector2(0.427f, 0.062f), new Vector2(0.470f, 0.042f), new Vector2(0.493f, 0.043f),
                new Vector2(0.535f, 0.064f), new Vector2(0.645f, 0.096f), new Vector2(0.684f, 0.055f), new Vector2(0.740f, 0.035f), new Vector2(0.764f, 0.043f), new Vector2(0.808f, 0.072f),
                new Vector2(0.901f, 0.115f), new Vector2(0.915f, 0.160f), new Vector2(0.900f, 0.225f), new Vector2(0.898f, 0.269f), new Vector2(0.881f, 0.279f), new Vector2(0.860f, 0.280f),
                new Vector2(0.821f, 0.265f), new Vector2(0.800f, 0.269f), new Vector2(0.785f, 0.280f), new Vector2(0.800f, 0.360f), new Vector2(0.823f, 0.430f), new Vector2(0.820f, 0.510f),
                new Vector2(0.788f, 0.579f), new Vector2(0.746f, 0.626f), new Vector2(0.667f, 0.673f), new Vector2(0.580f, 0.708f), new Vector2(0.493f, 0.720f), new Vector2(0.410f, 0.721f),
                new Vector2(0.331f, 0.703f), new Vector2(0.273f, 0.680f), new Vector2(0.187f, 0.623f), new Vector2(0.156f, 0.586f), new Vector2(0.129f, 0.546f), new Vector2(0.109f, 0.470f),
                new Vector2(0.125f, 0.402f), new Vector2(0.160f, 0.348f), new Vector2(0.190f, 0.260f), new Vector2(0.150f, 0.230f), new Vector2(0.069f, 0.254f),
            },
        };

        /// <summary><c>sow-happy</c>: the same pose, her eyes shut and her mouth open.</summary>
        public static readonly PigLayout Laughing = new PigLayout
        {
            upright = true, headLine = Standing.headLine, places = Standing.places, bodyScale = Standing.bodyScale,
            head = Standing.head, face = Standing.face, belly = Standing.belly, band = Standing.band, tail = Standing.tail, tailRadius = Standing.tailRadius,
            feet = Standing.feet, hind = Standing.hind,
            snout = new Oval(0.379f, 0.460f, 0.113f, 0.088f),
            leftEye = new Oval(0.268f, 0.347f, 0.052f, 0.026f),
            rightEye = new Oval(0.603f, 0.354f, 0.064f, 0.030f),
            mouth = new Oval(0.426f, 0.600f, 0.098f, 0.050f),
        };

        /// <summary><c>pig-asleep</c>: lying on her belly with her eyes shut.</summary>
        public static readonly PigLayout Asleep = new PigLayout
        {
            head = new Oval(0.362f, 0.540f, 0.422f, 0.409f), face = new Oval(0.308f, 0.564f, 0.295f, 0.314f), snout = new Oval(0.295f, 0.676f, 0.145f, 0.114f),
            leftEye = new Oval(0.191f, 0.595f, 0.083f, 0.035f), rightEye = new Oval(0.423f, 0.466f, 0.098f, 0.047f),
            belly = new Oval(0.700f, 0.850f, 0.080f, 0.085f), ear = new Oval(0.512f, 0.167f, 0.181f, 0.153f),
            hooves = new[] { new Oval(0.139f, 0.906f, 0.090f, 0.067f), new Oval(0.463f, 0.933f, 0.122f, 0.079f), new Oval(0.777f, 0.902f, 0.114f, 0.075f) },
            feet = 0.82f, hind = 0.62f,
            tail = new Vector2(0.955f, 0.440f), tailRadius = 0.079f,
            bodyScale = 1.25f, places = new[]
            {
                new Vector2(0.085f, 0.330f), new Vector2(0.505f, 0.110f), new Vector2(0.635f, 0.670f), new Vector2(0.520f, 0.895f), new Vector2(0.665f, 0.430f), new Vector2(0.780f, 0.420f),
                new Vector2(0.735f, 0.660f), new Vector2(0.880f, 0.560f), new Vector2(0.840f, 0.610f),
            },
            headLine = new[]
            {
                new Vector2(0.010f, 0.370f), new Vector2(0.063f, 0.277f), new Vector2(0.082f, 0.225f), new Vector2(0.100f, 0.210f), new Vector2(0.120f, 0.204f), new Vector2(0.190f, 0.244f),
                new Vector2(0.261f, 0.149f), new Vector2(0.310f, 0.130f), new Vector2(0.400f, 0.129f), new Vector2(0.421f, 0.061f), new Vector2(0.460f, 0.011f), new Vector2(0.477f, 0.016f),
                new Vector2(0.541f, 0.048f), new Vector2(0.589f, 0.061f), new Vector2(0.604f, 0.111f), new Vector2(0.607f, 0.201f), new Vector2(0.614f, 0.259f), new Vector2(0.580f, 0.275f),
                new Vector2(0.555f, 0.274f), new Vector2(0.535f, 0.300f), new Vector2(0.590f, 0.461f), new Vector2(0.600f, 0.500f), new Vector2(0.608f, 0.570f), new Vector2(0.598f, 0.659f),
                new Vector2(0.576f, 0.725f), new Vector2(0.557f, 0.765f), new Vector2(0.521f, 0.813f), new Vector2(0.472f, 0.839f), new Vector2(0.444f, 0.868f), new Vector2(0.412f, 0.921f),
                new Vector2(0.356f, 0.938f), new Vector2(0.300f, 0.944f), new Vector2(0.250f, 0.933f), new Vector2(0.201f, 0.916f), new Vector2(0.168f, 0.878f), new Vector2(0.136f, 0.835f),
                new Vector2(0.119f, 0.780f), new Vector2(0.110f, 0.720f), new Vector2(0.127f, 0.599f), new Vector2(0.125f, 0.470f), new Vector2(0.080f, 0.489f), new Vector2(0.051f, 0.534f),
                new Vector2(0.035f, 0.549f), new Vector2(0.023f, 0.516f), new Vector2(0.008f, 0.399f),
            },
            side = new[] { new Vector2(0.570f, 0.350f), new Vector2(0.920f, 0.480f), new Vector2(0.730f, 0.920f) },
            belt = new[]
            {
                new Vector2(0.500f, 0.250f), new Vector2(0.690f, 0.250f), new Vector2(0.700f, 0.500f), new Vector2(0.675f, 0.750f), new Vector2(0.645f, 0.870f), new Vector2(0.630f, 1.030f),
                new Vector2(0.050f, 1.030f), new Vector2(0.050f, 0.800f), new Vector2(0.450f, 0.800f),
            },
        };

        /// <summary><c>pig-digging</c>: her snout down in the soil.</summary>
        public static readonly PigLayout Digging = new PigLayout
        {
            head = new Oval(0.344f, 0.624f, 0.363f, 0.360f), face = new Oval(0.282f, 0.633f, 0.269f, 0.295f), snout = new Oval(0.243f, 0.891f, 0.127f, 0.096f),
            leftEye = new Oval(0.175f, 0.692f, 0.055f, 0.070f), rightEye = new Oval(0.392f, 0.662f, 0.077f, 0.085f),
            belly = new Oval(0.787f, 0.716f, 0.133f, 0.063f), ear = new Oval(0.559f, 0.365f, 0.107f, 0.148f),
            hooves = new[] { new Oval(0.565f, 0.928f, 0.107f, 0.077f), new Oval(0.752f, 0.836f, 0.070f, 0.059f), new Oval(0.908f, 0.858f, 0.077f, 0.074f) },
            feet = 0.77f, hind = 0.68f,
            tail = new Vector2(0.937f, 0.083f), tailRadius = 0.081f,
            turned = new Vector2(0.243f, 0.800f),
            bodyScale = 1.35f, places = new[]
            {
                new Vector2(0.085f, 0.400f), new Vector2(0.525f, 0.330f), new Vector2(0.625f, 0.620f), new Vector2(0.585f, 0.860f), new Vector2(0.660f, 0.190f), new Vector2(0.790f, 0.170f),
                new Vector2(0.740f, 0.450f), new Vector2(0.890f, 0.260f), new Vector2(0.890f, 0.420f),
            },
            headLine = new[]
            {
                new Vector2(0.008f, 0.419f), new Vector2(0.021f, 0.395f), new Vector2(0.069f, 0.338f), new Vector2(0.092f, 0.298f), new Vector2(0.120f, 0.285f), new Vector2(0.138f, 0.293f),
                new Vector2(0.190f, 0.333f), new Vector2(0.235f, 0.310f), new Vector2(0.275f, 0.275f), new Vector2(0.338f, 0.262f), new Vector2(0.410f, 0.275f), new Vector2(0.458f, 0.224f),
                new Vector2(0.475f, 0.215f), new Vector2(0.492f, 0.220f), new Vector2(0.543f, 0.261f), new Vector2(0.601f, 0.283f), new Vector2(0.620f, 0.330f), new Vector2(0.608f, 0.495f),
                new Vector2(0.580f, 0.500f), new Vector2(0.545f, 0.480f), new Vector2(0.548f, 0.510f), new Vector2(0.573f, 0.581f), new Vector2(0.574f, 0.609f), new Vector2(0.583f, 0.660f),
                new Vector2(0.582f, 0.731f), new Vector2(0.565f, 0.795f), new Vector2(0.534f, 0.858f), new Vector2(0.491f, 0.905f), new Vector2(0.458f, 0.930f), new Vector2(0.363f, 0.973f),
                new Vector2(0.320f, 0.972f), new Vector2(0.283f, 0.983f), new Vector2(0.182f, 0.975f), new Vector2(0.127f, 0.888f), new Vector2(0.115f, 0.864f), new Vector2(0.107f, 0.834f),
                new Vector2(0.102f, 0.770f), new Vector2(0.120f, 0.688f), new Vector2(0.121f, 0.659f), new Vector2(0.116f, 0.527f), new Vector2(0.100f, 0.538f), new Vector2(0.063f, 0.535f),
                new Vector2(0.032f, 0.564f), new Vector2(0.014f, 0.571f), new Vector2(0.007f, 0.446f),
            },
            side = new[] { new Vector2(0.500f, 0.170f), new Vector2(0.900f, 0.130f), new Vector2(0.680f, 0.820f) },
            belt = new[]
            {
                new Vector2(0.470f, -0.050f), new Vector2(0.625f, -0.050f), new Vector2(0.655f, 0.350f), new Vector2(0.690f, 0.620f), new Vector2(0.705f, 0.820f), new Vector2(0.640f, 1.020f),
                new Vector2(0.480f, 1.020f), new Vector2(0.500f, 0.860f), new Vector2(0.530f, 0.600f), new Vector2(0.500f, 0.300f),
            },
        };

        /// <summary><c>pig-swimming</c>: paddling, her mouth open in a laugh.</summary>
        public static readonly PigLayout Swimming = new PigLayout
        {
            head = new Oval(0.283f, 0.389f, 0.351f, 0.329f), face = new Oval(0.239f, 0.398f, 0.250f, 0.266f), snout = new Oval(0.184f, 0.459f, 0.116f, 0.090f),
            leftEye = new Oval(0.145f, 0.323f, 0.057f, 0.060f), rightEye = new Oval(0.353f, 0.343f, 0.073f, 0.070f), mouth = new Oval(0.246f, 0.574f, 0.097f, 0.057f),
            belly = new Oval(0.628f, 0.814f, 0.200f, 0.067f), ear = new Oval(0.539f, 0.173f, 0.100f, 0.123f),
            hooves = new[] { new Oval(0.154f, 0.855f, 0.077f, 0.057f), new Oval(0.329f, 0.937f, 0.093f, 0.070f), new Oval(0.810f, 0.908f, 0.070f, 0.063f), new Oval(0.958f, 0.822f, 0.077f, 0.070f) },
            feet = 0.74f, hind = 0.70f,
            tail = new Vector2(0.855f, 0.411f), tailRadius = 0.073f,
            bodyScale = 1.05f, places = new[]
            {
                new Vector2(0.095f, 0.100f), new Vector2(0.505f, 0.120f), new Vector2(0.560f, 0.580f), new Vector2(0.385f, 0.850f), new Vector2(0.620f, 0.450f), new Vector2(0.715f, 0.460f),
                new Vector2(0.660f, 0.680f), new Vector2(0.805f, 0.570f), new Vector2(0.790f, 0.660f),
            },
            headLine = new[]
            {
                new Vector2(0.008f, 0.212f), new Vector2(0.026f, 0.096f), new Vector2(0.042f, 0.079f), new Vector2(0.080f, 0.059f), new Vector2(0.111f, 0.028f), new Vector2(0.140f, 0.016f),
                new Vector2(0.162f, 0.028f), new Vector2(0.181f, 0.048f), new Vector2(0.205f, 0.085f), new Vector2(0.287f, 0.052f), new Vector2(0.326f, 0.054f), new Vector2(0.378f, 0.077f),
                new Vector2(0.410f, 0.099f), new Vector2(0.442f, 0.060f), new Vector2(0.480f, 0.038f), new Vector2(0.501f, 0.048f), new Vector2(0.537f, 0.081f), new Vector2(0.586f, 0.106f),
                new Vector2(0.598f, 0.125f), new Vector2(0.605f, 0.150f), new Vector2(0.596f, 0.227f), new Vector2(0.594f, 0.279f), new Vector2(0.578f, 0.282f), new Vector2(0.540f, 0.271f),
                new Vector2(0.507f, 0.292f), new Vector2(0.517f, 0.359f), new Vector2(0.527f, 0.440f), new Vector2(0.523f, 0.519f), new Vector2(0.501f, 0.586f), new Vector2(0.467f, 0.634f),
                new Vector2(0.420f, 0.675f), new Vector2(0.380f, 0.700f), new Vector2(0.300f, 0.725f), new Vector2(0.220f, 0.717f), new Vector2(0.155f, 0.682f), new Vector2(0.108f, 0.639f),
                new Vector2(0.078f, 0.602f), new Vector2(0.043f, 0.521f), new Vector2(0.038f, 0.450f), new Vector2(0.043f, 0.423f), new Vector2(0.080f, 0.323f), new Vector2(0.100f, 0.242f),
                new Vector2(0.070f, 0.200f), new Vector2(0.029f, 0.218f),
            },
            side = new[] { new Vector2(0.530f, 0.390f), new Vector2(0.820f, 0.450f), new Vector2(0.660f, 0.870f) },
            belt = new[]
            {
                new Vector2(0.480f, 0.300f), new Vector2(0.650f, 0.300f), new Vector2(0.650f, 0.500f), new Vector2(0.610f, 0.680f), new Vector2(0.560f, 0.800f), new Vector2(0.500f, 0.920f),
                new Vector2(0.400f, 1.020f), new Vector2(0.050f, 1.020f), new Vector2(0.050f, 0.740f), new Vector2(0.200f, 0.680f), new Vector2(0.450f, 0.600f),
            },
        };

        /// <summary><c>pig-rolling</c>: on her back, laughing, her feet in the air.</summary>
        public static readonly PigLayout Rolling = new PigLayout
        {
            head = new Oval(0.340f, 0.520f, 0.325f, 0.335f), face = new Oval(0.345f, 0.460f, 0.240f, 0.260f), snout = new Oval(0.398f, 0.445f, 0.097f, 0.101f),
            leftEye = new Oval(0.265f, 0.530f, 0.070f, 0.060f), rightEye = new Oval(0.395f, 0.300f, 0.055f, 0.060f), mouth = new Oval(0.415f, 0.580f, 0.095f, 0.050f),
            belly = new Oval(0.680f, 0.500f, 0.200f, 0.130f), ear = new Oval(0.360f, 0.130f, 0.110f, 0.120f),
            hooves = new[] { new Oval(0.620f, 0.250f, 0.075f, 0.095f), new Oval(0.840f, 0.215f, 0.070f, 0.100f), new Oval(0.625f, 0.648f, 0.052f, 0.060f), new Oval(0.950f, 0.510f, 0.075f, 0.110f) },
            feet = 0.12f, hind = 0.75f,
            tail = new Vector2(0.945f, 0.770f), tailRadius = 0.075f,
            turned = new Vector2(0.361f, 0.548f),
            bodyScale = 1.25f, places = new[]
            {
                new Vector2(0.075f, 0.570f), new Vector2(0.360f, 0.080f), new Vector2(0.470f, 0.830f), new Vector2(0.560f, 0.690f), new Vector2(0.560f, 0.930f), new Vector2(0.700f, 0.930f),
                new Vector2(0.640f, 0.790f), new Vector2(0.840f, 0.860f), new Vector2(0.790f, 0.740f),
            },
            headLine = new[]
            {
                new Vector2(0.010f, 0.620f), new Vector2(0.031f, 0.564f), new Vector2(0.042f, 0.503f), new Vector2(0.060f, 0.466f), new Vector2(0.135f, 0.452f), new Vector2(0.138f, 0.399f),
                new Vector2(0.180f, 0.265f), new Vector2(0.218f, 0.214f), new Vector2(0.251f, 0.212f), new Vector2(0.281f, 0.196f), new Vector2(0.280f, 0.120f), new Vector2(0.298f, 0.066f),
                new Vector2(0.357f, 0.040f), new Vector2(0.400f, 0.010f), new Vector2(0.468f, 0.080f), new Vector2(0.454f, 0.111f), new Vector2(0.418f, 0.134f), new Vector2(0.430f, 0.245f),
                new Vector2(0.471f, 0.251f), new Vector2(0.493f, 0.270f), new Vector2(0.513f, 0.294f), new Vector2(0.539f, 0.361f), new Vector2(0.546f, 0.440f), new Vector2(0.544f, 0.467f),
                new Vector2(0.515f, 0.685f), new Vector2(0.501f, 0.706f), new Vector2(0.466f, 0.730f), new Vector2(0.380f, 0.820f), new Vector2(0.347f, 0.841f), new Vector2(0.330f, 0.850f),
                new Vector2(0.280f, 0.851f), new Vector2(0.230f, 0.820f), new Vector2(0.204f, 0.776f), new Vector2(0.165f, 0.690f), new Vector2(0.147f, 0.713f), new Vector2(0.130f, 0.724f),
                new Vector2(0.090f, 0.711f), new Vector2(0.060f, 0.770f), new Vector2(0.040f, 0.760f), new Vector2(0.035f, 0.728f), new Vector2(0.007f, 0.648f),
            },
            side = new[] { new Vector2(0.420f, 0.900f), new Vector2(0.900f, 0.800f), new Vector2(0.660f, 0.370f) },
            belt = new[]
            {
                new Vector2(0.500f, 0.100f), new Vector2(0.670f, 0.100f), new Vector2(0.670f, 0.550f), new Vector2(0.645f, 0.720f), new Vector2(0.600f, 0.880f), new Vector2(0.570f, 1.020f),
                new Vector2(0.360f, 1.020f), new Vector2(0.360f, 0.860f), new Vector2(0.450f, 0.700f), new Vector2(0.500f, 0.300f),
            },
        };

        /// <summary><c>pig-leaping</c>: in the middle of a jump, her front feet up.</summary>
        public static readonly PigLayout Leaping = new PigLayout
        {
            head = new Oval(0.310f, 0.410f, 0.356f, 0.330f), face = new Oval(0.255f, 0.440f, 0.260f, 0.270f), snout = new Oval(0.208f, 0.465f, 0.118f, 0.088f),
            leftEye = new Oval(0.155f, 0.345f, 0.055f, 0.062f), rightEye = new Oval(0.378f, 0.355f, 0.072f, 0.070f), mouth = new Oval(0.252f, 0.600f, 0.085f, 0.060f),
            belly = new Oval(0.630f, 0.850f, 0.145f, 0.060f), ear = new Oval(0.580f, 0.165f, 0.125f, 0.150f),
            hooves = new[] { new Oval(0.180f, 0.890f, 0.080f, 0.065f), new Oval(0.350f, 0.940f, 0.095f, 0.070f), new Oval(0.800f, 0.920f, 0.070f, 0.070f), new Oval(0.965f, 0.855f, 0.072f, 0.080f) },
            feet = 0.77f, hind = 0.70f,
            tail = new Vector2(0.885f, 0.385f), tailRadius = 0.068f,
            bodyScale = 1.05f, places = new[]
            {
                new Vector2(0.110f, 0.110f), new Vector2(0.575f, 0.130f), new Vector2(0.610f, 0.570f), new Vector2(0.400f, 0.860f), new Vector2(0.680f, 0.450f), new Vector2(0.785f, 0.475f),
                new Vector2(0.725f, 0.660f), new Vector2(0.850f, 0.600f), new Vector2(0.830f, 0.640f),
            },
            headLine = new[]
            {
                new Vector2(0.007f, 0.075f), new Vector2(0.022f, 0.059f), new Vector2(0.080f, 0.060f), new Vector2(0.140f, 0.029f), new Vector2(0.179f, 0.043f), new Vector2(0.219f, 0.098f),
                new Vector2(0.290f, 0.089f), new Vector2(0.325f, 0.073f), new Vector2(0.360f, 0.072f), new Vector2(0.435f, 0.111f), new Vector2(0.456f, 0.098f), new Vector2(0.489f, 0.060f),
                new Vector2(0.521f, 0.038f), new Vector2(0.601f, 0.037f), new Vector2(0.665f, 0.011f), new Vector2(0.679f, 0.031f), new Vector2(0.658f, 0.119f), new Vector2(0.650f, 0.200f),
                new Vector2(0.632f, 0.249f), new Vector2(0.621f, 0.271f), new Vector2(0.581f, 0.307f), new Vector2(0.544f, 0.308f), new Vector2(0.565f, 0.445f), new Vector2(0.568f, 0.470f),
                new Vector2(0.567f, 0.495f), new Vector2(0.555f, 0.568f), new Vector2(0.523f, 0.631f), new Vector2(0.468f, 0.685f), new Vector2(0.400f, 0.735f), new Vector2(0.300f, 0.745f),
                new Vector2(0.220f, 0.730f), new Vector2(0.186f, 0.710f), new Vector2(0.136f, 0.676f), new Vector2(0.108f, 0.644f), new Vector2(0.071f, 0.588f), new Vector2(0.053f, 0.530f),
                new Vector2(0.047f, 0.501f), new Vector2(0.053f, 0.450f), new Vector2(0.067f, 0.403f), new Vector2(0.089f, 0.360f), new Vector2(0.107f, 0.269f), new Vector2(0.070f, 0.230f),
                new Vector2(0.050f, 0.124f), new Vector2(0.016f, 0.095f),
            },
            side = new[] { new Vector2(0.580f, 0.380f), new Vector2(0.860f, 0.450f), new Vector2(0.710f, 0.870f) },
            belt = new[]
            {
                new Vector2(0.500f, 0.280f), new Vector2(0.690f, 0.280f), new Vector2(0.690f, 0.500f), new Vector2(0.655f, 0.680f), new Vector2(0.600f, 0.800f), new Vector2(0.530f, 0.920f),
                new Vector2(0.420f, 1.020f), new Vector2(0.080f, 1.020f), new Vector2(0.080f, 0.760f), new Vector2(0.250f, 0.700f), new Vector2(0.450f, 0.600f),
            },
        };

        /// <summary><c>shed-crate-sow</c>: lying on her side in the crate, head on the left.</summary>
        public static readonly PigLayout Lying = new PigLayout
        {
            head = new Oval(0.323f, 0.525f, 0.233f, 0.250f),
            face = new Oval(0.310f, 0.545f, 0.200f, 0.210f),
            ear = new Oval(0.382f, 0.288f, 0.120f, 0.110f),
            snout = new Oval(0.284f, 0.627f, 0.080f, 0.068f),
            leftEye = new Oval(0.253f, 0.549f, 0.042f, 0.046f),
            rightEye = new Oval(0.326f, 0.475f, 0.042f, 0.040f),
            feet = 0.73f, hind = 0.74f,
            band = new Rect(0.355f, 0.10f, 0.160f, 0.95f),
            tail = new Vector2(0.801f, 0.280f), tailRadius = 0.064f,
            pigs = Family(), young = Litter(), youngBelt = new Vector2(0.725f, 0.835f),
            bodyScale = 0.85f, places = new[]
            {
                new Vector2(0.215f, 0.450f), new Vector2(0.380f, 0.270f), new Vector2(0.435f, 0.500f), new Vector2(0.425f, 0.720f), new Vector2(0.530f, 0.290f), new Vector2(0.650f, 0.270f),
                new Vector2(0.545f, 0.460f), new Vector2(0.745f, 0.330f), new Vector2(0.745f, 0.480f),
            },
            headLine = new[]
            {
                new Vector2(0.182f, 0.518f), new Vector2(0.180f, 0.467f), new Vector2(0.187f, 0.415f), new Vector2(0.201f, 0.384f), new Vector2(0.249f, 0.357f), new Vector2(0.266f, 0.303f),
                new Vector2(0.281f, 0.283f), new Vector2(0.297f, 0.282f), new Vector2(0.328f, 0.261f), new Vector2(0.344f, 0.213f), new Vector2(0.360f, 0.203f), new Vector2(0.409f, 0.238f),
                new Vector2(0.414f, 0.360f), new Vector2(0.392f, 0.375f), new Vector2(0.407f, 0.421f), new Vector2(0.418f, 0.520f), new Vector2(0.416f, 0.570f), new Vector2(0.389f, 0.707f),
                new Vector2(0.360f, 0.755f), new Vector2(0.310f, 0.774f), new Vector2(0.269f, 0.757f), new Vector2(0.250f, 0.728f), new Vector2(0.235f, 0.688f), new Vector2(0.224f, 0.585f),
                new Vector2(0.198f, 0.552f), new Vector2(0.180f, 0.588f),
            },
            side = new[] { new Vector2(0.440f, 0.240f), new Vector2(0.780f, 0.330f), new Vector2(0.580f, 0.620f) },
        };

        /// <summary><c>shed-crate-sow-up</c>: the same sow with her head raised, looking at her rescuer.</summary>
        public static readonly PigLayout LookingUp = Raised();

        static PigLayout Raised()
        {
            var up = Lying;
            up.head = new Oval(0.332f, 0.506f, 0.233f, 0.250f);
            up.headLine = new[]
            {
                new Vector2(0.172f, 0.347f), new Vector2(0.210f, 0.324f), new Vector2(0.229f, 0.324f), new Vector2(0.250f, 0.338f), new Vector2(0.270f, 0.302f), new Vector2(0.286f, 0.254f),
                new Vector2(0.304f, 0.265f), new Vector2(0.341f, 0.265f), new Vector2(0.359f, 0.197f), new Vector2(0.409f, 0.116f), new Vector2(0.425f, 0.249f), new Vector2(0.425f, 0.299f),
                new Vector2(0.407f, 0.355f), new Vector2(0.416f, 0.420f), new Vector2(0.425f, 0.520f), new Vector2(0.424f, 0.624f), new Vector2(0.417f, 0.674f), new Vector2(0.405f, 0.715f),
                new Vector2(0.361f, 0.753f), new Vector2(0.344f, 0.754f), new Vector2(0.310f, 0.750f), new Vector2(0.290f, 0.737f), new Vector2(0.270f, 0.720f), new Vector2(0.253f, 0.684f),
                new Vector2(0.241f, 0.634f), new Vector2(0.240f, 0.530f), new Vector2(0.192f, 0.447f), new Vector2(0.183f, 0.397f),
            };
            up.places = new[]
            {
                new Vector2(0.215f, 0.390f), new Vector2(0.405f, 0.220f), new Vector2(0.450f, 0.500f), new Vector2(0.425f, 0.720f), new Vector2(0.530f, 0.290f), new Vector2(0.650f, 0.270f),
                new Vector2(0.545f, 0.460f), new Vector2(0.745f, 0.330f), new Vector2(0.745f, 0.480f),
            };
            up.ear = new Oval(0.388f, 0.235f, 0.120f, 0.146f);
            up.snout = new Oval(0.313f, 0.578f, 0.085f, 0.071f);
            up.leftEye = new Oval(0.268f, 0.506f, 0.044f, 0.048f);
            up.rightEye = new Oval(0.354f, 0.436f, 0.048f, 0.051f);
            return up;
        }

        /// <summary>Round the piglets, traced on the crate picture's 644 by 257 pixels.</summary>
        static Vector2[] Litter() => Traced(new[]
        {
            new Vector2(303f, 201f), new Vector2(312f, 185f), new Vector2(314f, 181f), new Vector2(307f, 175f), new Vector2(308f, 170f), new Vector2(318f, 168f),
            new Vector2(326f, 164f), new Vector2(333f, 163f), new Vector2(336f, 159f), new Vector2(343f, 160f), new Vector2(346f, 167f), new Vector2(347f, 175f),
            new Vector2(350f, 173f), new Vector2(354f, 166f), new Vector2(357f, 160f), new Vector2(369f, 160f), new Vector2(371f, 167f), new Vector2(376f, 171f),
            new Vector2(384f, 163f), new Vector2(388f, 159f), new Vector2(394f, 160f), new Vector2(398f, 168f), new Vector2(403f, 173f), new Vector2(408f, 172f),
            new Vector2(408f, 163f), new Vector2(413f, 158f), new Vector2(421f, 160f), new Vector2(425f, 164f), new Vector2(431f, 165f), new Vector2(433f, 162f),
            new Vector2(434f, 157f), new Vector2(440f, 153f), new Vector2(444f, 156f), new Vector2(458f, 156f), new Vector2(472f, 161f), new Vector2(472f, 173f),
            new Vector2(480f, 186f), new Vector2(488f, 200f), new Vector2(492f, 218f), new Vector2(480f, 224f), new Vector2(455f, 239f), new Vector2(296f, 239f),
            new Vector2(296f, 214f),
        });

        /// <summary>Loosely round the sow and her piglets, head down or raised.</summary>
        static Vector2[] Family() => Traced(new[]
        {
            new Vector2(104f, 84f), new Vector2(140f, 78f), new Vector2(165f, 64f), new Vector2(183f, 59f), new Vector2(205f, 63f), new Vector2(220f, 48f),
            new Vector2(236f, 30f), new Vector2(255f, 22f), new Vector2(269f, 24f), new Vector2(276f, 50f), new Vector2(300f, 52f), new Vector2(390f, 38f),
            new Vector2(440f, 42f), new Vector2(470f, 52f), new Vector2(492f, 68f), new Vector2(498f, 58f), new Vector2(530f, 56f), new Vector2(533f, 84f),
            new Vector2(514f, 94f), new Vector2(520f, 145f), new Vector2(532f, 155f), new Vector2(541f, 200f), new Vector2(538f, 217f), new Vector2(470f, 226f),
            new Vector2(455f, 242f), new Vector2(262f, 242f), new Vector2(236f, 250f), new Vector2(224f, 204f), new Vector2(200f, 203f), new Vector2(165f, 194f),
            new Vector2(145f, 168f), new Vector2(141f, 142f), new Vector2(122f, 150f), new Vector2(104f, 128f),
        });

        static Vector2[] Traced(Vector2[] outline)
        {
            for (int i = 0; i < outline.Length; i++) outline[i] = new Vector2(outline[i].x / 644f, outline[i].y / 257f);
            return outline;
        }

        /// <summary>Whether a point is on one of the piglets.</summary>
        public bool OnYoung(Vector2 p) => young != null && p.y > 0.59f && Within(young, p);

        /// <summary>Whether a point can be on a pig at all (always, in a picture of nothing else).</summary>
        public bool OnPigs(Vector2 p) => pigs == null || Within(pigs, p);

        /// <summary>Whether a point is on her head or ears.</summary>
        public bool OnHead(Vector2 p) => headLine != null && Within(headLine, p);

        /// <summary>
        /// The point of the standing picture's head that lies at <paramref name="p"/> here: her eyes and her snout say how
        /// her head is turned. What is painted by this stays where it is on her face in every pose.
        /// </summary>
        /// <param name="toSnout">For a mark that ends at her snout, wherever her head is turned.</param>
        public Vector2 OnStandingHead(Vector2 p, bool toSnout = false) => upright ? p
            : Carried(p, leftEye.middle, rightEye.middle, toSnout || turned == Vector2.zero ? snout.middle : turned, Standing.leftEye.middle, Standing.rightEye.middle, Standing.snout.middle);

        /// <summary>The same for her body: how far along her back and down her side a point is, in the standing picture's heights.</summary>
        public Vector2 OnSide(Vector2 p) => Carried(p, side[0], side[1], side[2], new Vector2(0.60f, 0.45f), new Vector2(1.12f, 0.47f), new Vector2(0.84f, 0.92f));

        /// <summary>Moves a point the way that takes a, b, c to a2, b2, c2.</summary>
        static Vector2 Carried(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 a2, Vector2 b2, Vector2 c2)
        {
            Vector2 u = b - a, v = c - a, d = p - a;
            float area = u.x * v.y - u.y * v.x, s = (d.x * v.y - d.y * v.x) / area, t = (u.x * d.y - u.y * d.x) / area;
            return a2 + (b2 - a2) * s + (c2 - a2) * t;
        }

        /// <summary>How far inside an outline a point is (of the picture's height; negative outside).</summary>
        public static float Depth(Vector2[] outline, Vector2 p, float aspect)
        {
            float near = float.MaxValue;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = new Vector2((outline[j].x - p.x) * aspect, outline[j].y - p.y), b = new Vector2((outline[i].x - p.x) * aspect, outline[i].y - p.y), line = b - a;
                float t = Mathf.Clamp01(-Vector2.Dot(a, line) / Mathf.Max(line.sqrMagnitude, 1e-9f));
                near = Mathf.Min(near, (a + line * t).sqrMagnitude);
            }
            return Mathf.Sqrt(near) * (Within(outline, p) ? 1f : -1f);
        }

        static bool Within(Vector2[] outline, Vector2 p)
        {
            bool within = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                if (outline[i].y > p.y != outline[j].y > p.y
                    && p.x < (outline[j].x - outline[i].x) * (p.y - outline[i].y) / (outline[j].y - outline[i].y) + outline[i].x) within = !within;
            return within;
        }
    }
}
