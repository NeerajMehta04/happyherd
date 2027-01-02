using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What a friend does most of the day at the Sanctuary.</summary>
    public enum HomeLife { Wander, Rest, Dig, Mud, Swim }

    /// <summary>Something that stands at the Sanctuary: a picture (in Resources), where its foot is and how tall it is.</summary>
    [Serializable]
    public class HomeThing
    {
        public string picture;
        public float x, y, height;
        [Tooltip("0: as wide as the picture is drawn.")]
        public float width;
        public bool flipped;

        public HomeThing() { }
        public HomeThing(string picture, float x, float y, float height, bool flipped = false, float width = 0f)
        {
            this.picture = picture; this.x = x; this.y = y; this.height = height; this.flipped = flipped; this.width = width;
        }

        public Vector2 Foot => new Vector2(x, y);
    }

    /// <summary>One friend's life at the Sanctuary: her favourite spot, and the piece of land that turns green when she comes home.</summary>
    [Serializable]
    public class Home
    {
        [Tooltip("Her name, as in the QuestBook.")]
        public string pig;
        public Vector2 spot;
        public HomeLife life;
        [TextArea] public string line;
        [Tooltip("What she brings: \"Clara is home! She brought ...\"")]
        public string gift;
        [Tooltip("The land that turns green with her: its middle and how far it reaches.")]
        public Vector2 land;
        public float reach;
        [Tooltip("Her place's name on the far view, and where it is written; empty for none.")]
        public string place;
        public Vector2 sign;
        public List<HomeThing> things = new List<HomeThing>();
    }

    /// <summary>
    /// The Sanctuary's own settings and its 20 homes, editable in the Inspector (Resources/SanctuaryBook). Its land is
    /// 2800 by 2600 units with y down; the paths, the pond and the river are painted by tools/paint-sanctuary.py.
    /// </summary>
    [CreateAssetMenu(menuName = "Happy Herd/Sanctuary Book")]
    public class SanctuaryBook : ScriptableObject
    {
        [Header("Her")]
        public Vector2 start = new Vector2(1470f, 1465f);
        [Tooltip("Units a second; the window is about 690 units wide.")]
        public float walkSpeed = 210f;
        [Tooltip("Seconds she, her friends, the carer and the vet take to get going and to stop.")]
        public float startSeconds = 0.22f, stopSeconds = 0.16f;
        [Tooltip("How fast she is in water and mud, as a share.")]
        public float wadeShare = 0.6f;
        public float sowHeight = 114f, friendHeight = 104f;
        [Tooltip("How many units of the land the window shows from side to side.")]
        public float across = 690f;

        [Header("The carer")]
        public Vector2 carerStart = new Vector2(1625f, 1450f);
        public float carerSpeed = 190f, carerHeight = 135f;
        [Tooltip("Where the vet begins; he walks as fast and is as tall.")]
        public Vector2 vetStart = new Vector2(1660f, 1000f);
        [Tooltip("Seconds until a pig who had her dinner would like another one.")]
        public float hungryAgain = 240f;

        [Header("Play")]
        public int mostApples = 28;
        [Tooltip("How many rocks lie on the open grass. Everyone goes round them.")]
        public int rocks = 26;
        [Tooltip("How far a friend smells an apple, and how far an Oink calls.")]
        public float appleSmell = 640f, oinkReach = 520f;
        public int treats = 3;
        [Tooltip("Seconds between two friends who come home one after another.")]
        public float arrivalSeconds = 5f;
        [Tooltip("At most so many friends arrive one by one; the others are home already.")]
        public int arrivalMost = 3;

        [Header("The land")]
        [Tooltip("What is there from the first day.")]
        public List<HomeThing> always = new List<HomeThing>();
        public List<Home> homes = new List<Home>();

        void Reset() => ApplyDefaults();
        void OnEnable() { if (homes.Count == 0) ApplyDefaults(); }

        static SanctuaryBook loaded;
        public static SanctuaryBook Load()
        {
            if (loaded == null) loaded = Resources.Load<SanctuaryBook>("SanctuaryBook");
            if (loaded == null) loaded = CreateInstance<SanctuaryBook>();
            return loaded;
        }

        public const string Oak = "Places/map-forest-tree", AppleTree = "Places/map-farm-tree", Hedge = "Places/map-town-hedge", FriendshipTree = "Places/sanctuary-tree", Shelter = "Places/sanctuary-shelter", Bridge = "Places/sanctuary-bridge",
            Barn = "Places/farm-barn-open", Straw = "Places/farm-hay", Bale = "Places/getaway-bale", Log = "Places/sanctuary-log", Truck = "Places/sanctuary-truck", Fern = "Places/forest-fern",
            Berries = "Places/sanctuary-berries", Bramble = "Places/sanctuary-bramble", Sunflower = "Places/sanctuary-sunflower", Soil = "Places/sanctuary-soil", Garden = "Places/sanctuary-garden", SunflowerBed = "Places/sanctuary-sunflower-bed", Carrot = "Places/sanctuary-carrot", Fence = "Places/sanctuary-fence",
            Mud = "Places/farm-mud", Apple = "Food/apple", Mushroom = "Places/sanctuary-mushroom", BareBush = "Places/sanctuary-bush", BerryFood = "Food/berries", MushroomFood = "Food/mushroom-brown", CarrotFood = "Food/carrot", Founder = "Characters/carer-stand", Vet = "Characters/vet-stand", Child = "Characters/child", Deer = "Characters/deer-graze", Jay = "Characters/jay";

        public const string Rock = "Places/sanctuary-rock", BareTree = "Places/sanctuary-apple-tree", TreeApples = "Places/sanctuary-tree-apples";
        public static bool IsRock(string picture) => picture.StartsWith(Rock);
        public static bool IsCarrot(string picture) => picture.StartsWith(Carrot);
        public static bool IsMushroom(string picture) => picture.StartsWith(Mushroom);
        /// <summary>What there is to eat of something that grows here, as a picture; null for nothing.</summary>
        public static string FoodOf(string picture) => picture == Berries ? BerryFood : IsMushroom(picture) ? MushroomFood : null;
        public static bool IsSunflower(string picture) => picture.StartsWith(Sunflower) && picture != SunflowerBed;

        [ContextMenu("Apply the default homes")]
        public void ApplyDefaults()
        {
            HomeThing T(string picture, float x, float y, float height, bool flipped = false, float width = 0f) => new HomeThing(picture, x, y, height, flipped, width);
            always = new List<HomeThing> { T(FriendshipTree, 1400, 1290, 500), T(Barn, 1400, 800, 430), T(Truck, 1050, 1650, 200), T(Bridge, Sanctuary.Bridge.x, Sanctuary.Bridge.y, 157) };
            homes.Clear();
            void Add(string pig, float x, float y, HomeLife life, string line, string gift, float lx, float ly, float reach, string place, float sx, float sy, params HomeThing[] things) =>
                homes.Add(new Home { pig = pig, spot = new Vector2(x, y), life = life, line = line, gift = gift, land = new Vector2(lx, ly), reach = reach, place = place, sign = new Vector2(sx, sy), things = new List<HomeThing>(things) });

            Add("Bella", 1215, 1330, HomeLife.Wander, "Bella, a Red Wattle. She loves to play near the child.", "her best friend, the child", 1215, 1330, 0, "", 0, 0, T(Child, 1130, 1290, 108));
            Add("Maya", 2250, 1230, HomeLife.Wander, "Maya, an Old Spots. Her kind was once called the orchard pig.", "an orchard full of apples", 2290, 1150, 430, "Orchard", 2330, 1390,
                T(AppleTree, 2110, 1040, 240), T(AppleTree, 2320, 985, 255), T(AppleTree, 2530, 1080, 245, true), T(AppleTree, 2420, 1290, 240));
            Add("Hazel", 560, 815, HomeLife.Dig, "Hazel, a Tamworth. Tamworths are good at finding food in woods.", "a wood full of hidden treats", 600, 690, 500, "Woodland", 600, 930,
                T(Soil, 622, 911, 221), T(Oak, 260, 560, 300), T(Oak, 450, 450, 290, true), T(Oak, 690, 420, 310), T(Oak, 900, 590, 290), T(Oak, 250, 830, 280, true), T(Oak, 350, 1010, 290),
                T(Fern, 820, 690, 80), T(Fern, 500, 600, 76), T(Log, 770, 985, 52), T(Fern, 180, 960, 70));
            Add("Nina", 1975, 1890, HomeLife.Mud, "Nina, a Berkshire. She is always first in the mud.", "a big cool mud pool", 2060, 1890, 390, "Mud pool", 2060, 2070,
                T(Mud, 2060, 2025, 250, false, 430), T(Hedge, 2330, 1985, 115), T(Hedge, 1830, 2060, 110, true));
            Add("Ruby", 1800, 1480, HomeLife.Wander, "Ruby, a Hereford. She sleeps beside the flowering bushes.", "bushes full of flowers", 1790, 1420, 340, "", 0, 0,
                T(Hedge, 1700, 1560, 120), T(Hedge, 1960, 1480, 135, true), T(Hedge, 1900, 1370, 100));
            Add("Tina", 1085, 945, HomeLife.Rest, "Tina, a small Minipig. She naps in the straw most of the day.", "soft straw for a nap", 1060, 930, 300, "", 0, 0,
                T(Straw, 1030, 880, 120), T(Bale, 975, 925, 48));
            Add("Sara", 350, 1190, HomeLife.Wander, "Sara, an Ossabaw Island Hog. Her family lived wild on an island.", "bushes full of berries", 330, 1150, 330, "Berries", 340, 1310,
                T(Berries, 210, 1160, 120), T(Berries, 390, 1110, 105, true), T(Berries, 480, 1230, 112));
            Add("Kate", 560, 1700, HomeLife.Swim, "Kate, a Large Black. She swims every morning.", "a clean pond to swim in", 670, 1690, 480, "Pond", 640, 1800,
                T(Fern, 380, 1560, 72), T(Hedge, 300, 1880, 120));
            Add("Grace", 1690, 975, HomeLife.Rest, "Grace, a Landrace. She likes the quiet side of the barn.", "a quiet corner by the barn", 1740, 930, 330, "", 0, 0,
                T(Bale, 1760, 905, 52), T(Bale, 1850, 930, 52), T(Bale, 1805, 868, 52));
            Add("Jane", 760, 1745, HomeLife.Swim, "Jane, a Pot-bellied pig. She cools off in the pond.", "a log by the water, and a jay", 760, 1900, 360, "", 0, 0,
                T(Log, 1000, 1760, 50), T(Jay, 985, 1722, 42));
            Add("Zoe", 1560, 1700, HomeLife.Wander, "Zoe, a Hampshire. She walks the whole path every evening.", "a long green path to walk", 1560, 1680, 380, "", 0, 0, T(Hedge, 1380, 1740, 110));
            Add("Clara", 1887, 704, HomeLife.Rest, "Clara, a Duroc. Pigs carry straw in their mouths to make a bed.", "a straw house with room for everyone", 1900, 640, 380, "Straw house", 1900, 800,
                T(Shelter, 1930, 735, 300), T(Straw, 1710, 655, 110, true), T(Bale, 1735, 745, 52), T(Bale, 1680, 712, 52));
            Add("Lola", 1290, 1950, HomeLife.Wander, "Lola, a Kunekune. They love to graze in the grass.", "a whole meadow of flowers", 1290, 1960, 390, "Meadow", 1290, 2130, T(Hedge, 1050, 2000, 105));
            Add("Pearl", 1735, 2375, HomeLife.Mud, "Pearl, a Large White. Pale pigs need mud against the sun.", "a mud pool of her own", 1750, 2370, 390, "", 0, 0,
                T(Mud, 1750, 2475, 190, false, 330), T(Hedge, 1960, 2460, 125), T(Oak, 2050, 2330, 260));
            var hollow = new List<HomeThing> { T(Oak, 940, 300, 290), T(Oak, 1180, 290, 300, true), T(Oak, 1290, 470, 280), T(Fern, 980, 420, 84), T(Fern, 1150, 520, 80), T(Fern, 1060, 330, 76), T(Fern, 1220, 380, 70) };
            Add("Asha", 1060, 440, HomeLife.Wander, "Asha, a Meishan. She keeps cool under the trees.", "a cool hollow of ferns", 1060, 380, 410, "Ferns", 1090, 590, hollow.ToArray());
            Add("Rosie", 2465, 1665, HomeLife.Wander, "Rosie, a British Saddleback. She waits under the trees for apples.", "more apple trees", 2450, 1600, 420, "", 0, 0,
                T(AppleTree, 2300, 1560, 240), T(AppleTree, 2560, 1520, 250, true), T(AppleTree, 2620, 1720, 245), T(AppleTree, 2285, 1850, 235, true));
            // The trees stand clear of the ring. Brown mushrooms, good to eat: alone, by twos and by threes, never quite even.
            var ring = new List<HomeThing> { T(Oak, 150, 2080, 290), T(Oak, 590, 2090, 300, true), T(Oak, 110, 2500, 300), T(Oak, 735, 2490, 290) };
            for (int i = 0; i < 11; i++)
            {
                float turn = (i + (i * 5 % 4 - 1.5f) * 0.11f) / 11f * Mathf.PI * 2f, far = 1f + (i * 7 % 5 - 2) * 0.03f;
                int kind = i * 2 % 3;
                ring.Add(T(kind == 0 ? Mushroom : Mushroom + "-" + (kind + 1), 430 + Mathf.Cos(turn) * 172f * far, 2312 + Mathf.Sin(turn) * 104f * far, (kind == 0 ? 54 : kind == 1 ? 62 : 44) + i * 3 % 4 * 3, i % 2 == 1));
            }
            Add("Dolly", 400, 2295, HomeLife.Wander, "Dolly, a Mangalica. Her curly coat keeps her warm.", "a ring of mushrooms", 400, 2260, 460, "Mushrooms", 430, 2470, ring.ToArray());
            // Four rows of carrots on the ridges of their bed, and a fence behind it.
            var carrots = new List<HomeThing> { T(Garden, 2365, 768, 224), T(Fence, 2281, 553, 74), T(Fence, 2448, 553, 74), T(Hedge, 2590, 500, 120), T(Hedge, 2110, 520, 110, true) };
            for (int i = 0; i < 28; i++)
                carrots.Add(T(i * 5 % 3 == 0 ? Carrot + "-2" : Carrot, 2214 + i % 7 * 50 + i * 7 % 5 - 2, 588 + i / 7 * 51, 44 + i * 3 % 4 * 3, i % 4 == 1));
            Add("Eva", 2465, 822, HomeLife.Wander, "Eva, a Poland China. She guards the carrots. Mostly.", "a garden full of carrots", 2340, 620, 440, "Garden", 2340, 850, carrots.ToArray());
            Add("Amy", 2330, 2340, HomeLife.Wander, "Amy, a Guinea Hog. The deer are not shy with her.", "two deer from the woods", 2420, 2240, 440, "Deer glade", 2440, 2500,
                T(Deer, 2480, 2270, 128), T(Deer, 2590, 2390, 118, true), T(Oak, 2250, 2130, 290), T(Oak, 2480, 2080, 300, true), T(Oak, 2660, 2200, 290), T(Fern, 2370, 2440, 80));
            var field = new List<HomeThing> { T(SunflowerBed, 1270, 2470, 217) };
            for (int i = 0; i < 18; i++)
            {
                // Each turns her head a little differently, and no two beside each other are as tall.
                int kind = (i * 2 + i / 6) % 3;
                field.Add(T(kind == 0 ? Sunflower : Sunflower + "-" + (kind + 1), 1092 + i % 6 * 66 + i / 6 % 2 * 30, 2312 + i / 6 * 62, (kind == 0 ? 168 : kind == 1 ? 154 : 126) + i * 7 % 5 * 3, i * 3 % 4 == 1));
            }
            Add("Lucy", 1300, 2468, HomeLife.Wander, "Lucy, a Chester White. She can hide in the sunflowers.", "a field of sunflowers", 1200, 2400, 380, "Sunflowers", 1230, 2550, field.ToArray());
        }
    }
}
