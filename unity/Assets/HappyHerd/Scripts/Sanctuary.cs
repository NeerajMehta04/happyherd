using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What the big button does where she stands.</summary>
    public enum Deed { None, Oink, Nuzzle, LookUp, Rest, Splash, Roll, Munch, Dig, Pull, Road, Push, Pick }

    /// <summary>
    /// The Sanctuary at the end of the road, as a place to live in and come back to: a wide land seen from above, where
    /// every freed pig has her home. Nothing hunts, nothing runs out and nothing can be lost. Each friend who comes home
    /// turns her own piece of the land green. She walks, calls, rests, swims, rolls in mud, digs for treats and shares
    /// apples. Points are in units of the land, y down.
    /// </summary>
    public class Sanctuary
    {
        public const float Width = 2800f, Height = 2600f;

        public class Friend
        {
            public Home home;
            public string name;
            public Vector2 at, to;
            public float size = 1f, side = 1f, step, wait, hop, eating, called, phase, strolled;
            public bool moving, strolling;
            public Apple apple;
            /// <summary>She is where she loves to be, doing what she does there.</summary>
            public bool Settled => !moving && (at - home.spot).sqrMagnitude < 200f;
        }

        public class Apple
        {
            public Vector2 at;
            /// <summary>How long it still falls.</summary>
            public float fall;
        }

        /// <summary>A fallen log: she hops onto it and walks along it, and pushes it over with her snout.</summary>
        public class Log
        {
            public HomeThing thing;
            /// <summary>How far it has been rolled from where it lay, y down.</summary>
            public float shift;
            public float from, to, rolling;
            public float Y => thing.y + shift;
            public float Half => thing.height * LogLong / 2f;
            /// <summary>The middle of the ground it lies on.</summary>
            public float Middle => Y - thing.height * 0.35f;
        }

        /// <summary>A log's length, as a share of its thickness.</summary>
        public const float LogLong = 520f / 109f;
        const float LogDeep = 26f, LogStep = 48f, LogFar = 60f;
        public readonly List<Log> Logs = new List<Log>();
        readonly Dictionary<HomeThing, float> pulled = new Dictionary<HomeThing, float>();
        bool hopped, toldOfLogs;

        /// <summary>A name on the far view, and where she goes when it is tapped.</summary>
        public struct Place
        {
            public string name;
            public Vector2 sign, spot;
        }

        readonly SanctuaryBook book;
        readonly Func<float> random;
        readonly Dictionary<string, float> sizes;
        readonly Queue<Home> coming = new Queue<Home>();
        readonly List<(float at, Action what)> later = new List<(float, Action)>();
        float clock, nextArrival, sniff;
        bool used;
        Deed zone;

        public readonly List<Friend> Friends = new List<Friend>();
        public readonly List<Apple> Apples = new List<Apple>();
        /// <summary>Everything that stands on the land now, without the woods round it.</summary>
        public readonly List<HomeThing> Things = new List<HomeThing>();
        /// <summary>The trees and bushes round the edge.</summary>
        public readonly List<HomeThing> Woods = new List<HomeThing>();
        public readonly List<Vector2> Treats = new List<Vector2>();

        public Vector2 Her { get; private set; }
        public float Side { get; private set; } = -1f;
        public float StepPhase { get; private set; }
        public bool Moving { get; private set; }
        public bool Muddy { get; private set; }
        /// <summary>Seconds left of her leap onto a log, over it or down from it.</summary>
        public float Leap { get; private set; }
        public const float LeapSeconds = 0.36f;
        bool onLog;
        /// <summary>What she is doing, and for how many seconds still.</summary>
        public Deed Doing { get; private set; }
        public float DoingLeft { get; private set; }
        /// <summary>What the button offers here.</summary>
        public Deed Offer { get; private set; } = Deed.Oink;
        public Friend Near { get; private set; }
        /// <summary>The bush or mushroom she can eat from here; null for none.</summary>
        public HomeThing Snack { get; private set; }
        /// <summary>The apple tree she shakes.</summary>
        public HomeThing Shaken { get; private set; }
        /// <summary>The friend who has just come home, and the seconds since.</summary>
        public Friend Growing { get; private set; }
        public float Grown { get; private set; }
        public int Pigs { get; }
        /// <summary>Everyone is home: the whole land is green.</summary>
        public bool Whole => Friends.Count >= Pigs && Growing == null;
        Vector2? goal;
        float goalFor;

        /// <summary>The sanctuary founder says this.</summary>
        public event Action<string> Said;
        public event Action<string, PopKind, Vector2?> Popped;
        public event Action<Deed> Did;
        /// <summary>A friend has come home.</summary>
        public event Action<Friend> CameHome;
        /// <summary>Something worth a look: where, for how long and how near.</summary>
        public event Action<Vector2, float, float> Look;
        /// <summary>A treat or a carrot came out of the ground (its picture).</summary>
        public event Action<Vector2, string> Found;
        /// <summary>Something was eaten: where, and its picture.</summary>
        public event Action<Vector2, string> Munched;
        public event Action Washed;
        /// <summary>She stands at the truck and wants to go out again.</summary>
        public event Action RoadAsked;

        /// <param name="freed">The freed pigs' names and how big each breed is.</param>
        /// <param name="welcomed">Those who were home at the last visit; null on the very first.</param>
        public Sanctuary(SanctuaryBook book, IReadOnlyList<(string name, float size)> freed, ICollection<string> welcomed, int pigs, Func<float> random = null)
        {
            this.book = book;
            this.random = random ?? (() => UnityEngine.Random.value);
            Pigs = pigs;
            sizes = new Dictionary<string, float>();
            foreach (var (name, size) in freed) sizes[name] = size > 0f ? size : 1f;
            Her = book.start;
            Things.AddRange(book.always);
            Edge();
            var news = new List<Home>();
            foreach (var home in book.homes)
            {
                if (!sizes.ContainsKey(home.pig)) continue;
                if (welcomed != null && !welcomed.Contains(home.pig)) news.Add(home);
                else MoveIn(home);
            }
            // Only a few arrive one after another; waiting for ten would be no fun.
            for (int i = 0; i < news.Count; i++)
                if (i < news.Count - book.arrivalMost) MoveIn(news[i]);
                else coming.Enqueue(news[i]);
            for (int i = 0; i < book.treats; i++) Treats.Add(Hide());
            nextArrival = 2.4f;
        }

        public int Coming => coming.Count;

        Friend MoveIn(Home home)
        {
            int i = Friends.Count;
            var friend = new Friend { home = home, name = home.pig, at = home.spot, to = home.spot, size = sizes[home.pig], side = i % 2 == 0 ? -1f : 1f, phase = i * 1.7f, wait = 2f + i % 6 };
            Friends.Add(friend);
            Things.AddRange(home.things);
            foreach (var thing in home.things) if (thing.picture == SanctuaryBook.Log) Logs.Add(new Log { thing = thing });
            return friend;
        }

        /// <summary>Trees all round, with a gap for the water and for the path.</summary>
        void Edge()
        {
            var seed = new System.Random(77);
            float R() => (float)seed.NextDouble();
            void Tree(float x, float y)
            {
                float size = R(), turned = R();
                if (IsWater(new Vector2(x, y - 20f), 60f) || y > 2400f && Mathf.Abs(x - 1540f) < 80f) return;
                // Along the near edge only low bushes, so nobody stands hidden behind a tree there.
                Woods.Add(y > 2560f ? new HomeThing(SanctuaryBook.Hedge, x, y, 125f + size * 35f, turned < 0.5f) : new HomeThing(SanctuaryBook.Oak, x, y, 270f + size * 70f, turned < 0.5f));
            }
            for (float x = -20f; x < Width + 40f; x += 118f) { Tree(x + R() * 50f, 90f + R() * 70f); Tree(x + R() * 50f, 2600f + R() * 30f); }
            for (float y = 230f; y < 2560f; y += 104f) { Tree(10f + R() * 55f, y + R() * 40f); Tree(Width - 10f - R() * 55f, y + R() * 40f); }
        }

        // ---- The land ----

        static readonly Vector2 PondMiddle = new Vector2(640f, 1690f);
        static Vector2[] river;

        static Vector2[] River()
        {
            if (river != null) return river;
            var p = new[] { new Vector2(-90, 1290), new Vector2(250, 1420), new Vector2(560, 1640), new Vector2(860, 1880), new Vector2(960, 2160), new Vector2(860, 2420), new Vector2(900, 2720) };
            Vector2 At(int i) => i < 0 ? 2f * p[0] - p[1] : i >= p.Length ? 2f * p[p.Length - 1] - p[p.Length - 2] : p[i];
            var all = new List<Vector2>();
            for (int i = 0; i < p.Length - 1; i++)
                for (int k = 0; k < 10; k++)
                {
                    float t = k / 10f;
                    Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                    all.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            return river = all.ToArray();
        }

        /// <summary>The foot of the bridge over the river; one walks over it between its rails.</summary>
        public static readonly Vector2 Bridge = new Vector2(955f, 2228f);

        /// <summary>How high the bridge carries someone at this point; 0 off it.</summary>
        public static float BridgeLift(Vector2 p)
        {
            float x = (p.x - Bridge.x) / 140f, y = Bridge.y - p.y;
            return y < 24f || y > 108f || x * x >= 1f ? 0f : 17f * (1f - x * x);
        }

        /// <summary>The log under someone's feet, and how high it carries her; a small leap at its edges.</summary>
        public Log LogUnder(Vector2 p, out float lift)
        {
            lift = 0f;
            foreach (var log in Logs)
            {
                float s = Mathf.Min((LogDeep - Mathf.Abs(p.y - log.Middle)) / 14f, (log.Half - Mathf.Abs(p.x - log.thing.x)) / 16f);
                if (s <= 0f || log.rolling > 0f) continue;
                s = Mathf.Min(1f, s);
                lift = log.thing.height * 0.5f * Mathf.SmoothStep(0f, 1f, s) + 11f * Mathf.Sin(s * Mathf.PI);
                return log;
            }
            return null;
        }

        /// <summary>The log she stands beside, near enough to push.</summary>
        Log LogBeside(Vector2 p) => Logs.Find(log => Mathf.Abs(p.x - log.thing.x) < log.Half + 6f && Mathf.Abs(p.y - log.Middle) >= LogDeep && Mathf.Abs(p.y - log.Middle) < LogDeep + 44f);

        /// <summary>How big a carrot, a mushroom or a bush's berries are: what was eaten is gone for a while and grows again. Nothing runs out.</summary>
        public float Size(HomeThing thing) => !pulled.TryGetValue(thing, out float at) || clock < at ? 1f : Mathf.Clamp01((clock - at - 10f) / 8f);

        /// <summary>Whether a point is in the pond or the river, or within <paramref name="pad"/> of them.</summary>
        public static bool IsWater(Vector2 p, float pad = 0f)
        {
            if (pad <= 0f && BridgeLift(p) > 0f) return false;
            float y = (p.y - PondMiddle.y) * 1.45f, x = p.x - PondMiddle.x, angle = Mathf.Atan2(y, x);
            if (Mathf.Sqrt(x * x + y * y) < 259f + 26f * Mathf.Sin(angle * 3f + 1f) + 17f * Mathf.Sin(angle * 5f) + pad) return true;
            float near = (52f + pad) * (52f + pad);
            foreach (var point in River()) if ((point - p).sqrMagnitude < near) return true;
            return false;
        }

        /// <summary>Whether a point is on a flat thing (mud, soil, the garden), within a share of its picture.</summary>
        static bool On(HomeThing thing, Vector2 p, float across, float down)
        {
            float w = (thing.width > 0f ? thing.width : thing.height * 1.7f) / 2f * across, h = thing.height / 2f * down;
            float dx = (p.x - thing.x) / w, dy = (p.y - (thing.y - thing.height / 2f)) / h;
            return dx * dx + dy * dy < 1f;
        }

        HomeThing Find(string picture) => Things.Find(t => t.picture == picture);

        public bool IsMud(Vector2 p)
        {
            foreach (var thing in Things) if (thing.picture == SanctuaryBook.Mud && On(thing, p, 0.84f, 0.78f)) return true;
            return false;
        }

        bool IsSoil(Vector2 p) => Find(SanctuaryBook.Soil) is HomeThing soil && On(soil, p, 1f, 0.9f);

        /// <summary>How thick something is at its foot; 0: one walks past it.</summary>
        static float Thickness(HomeThing thing) => thing.picture switch
        {
            SanctuaryBook.FriendshipTree => 46f * thing.height / 500f,
            SanctuaryBook.Oak => 20f * thing.height / 270f,
            SanctuaryBook.AppleTree => 18f * thing.height / 270f,
            SanctuaryBook.Truck => 88f,
            _ => 0f,
        };

        /// <summary>The nearest free spot: not in a tree, the truck or the barn, and on the land.</summary>
        public Vector2 Free(Vector2 p, float round = 16f)
        {
            foreach (var list in new[] { Things, Woods })
                foreach (var thing in list)
                {
                    float least = Thickness(thing);
                    if (least <= 0f) continue;
                    least += round;
                    float dx = p.x - thing.x, dy = (p.y - (thing.y - 8f)) * 1.5f, far = Mathf.Sqrt(dx * dx + dy * dy);
                    if (far >= least || far < 0.1f) continue;
                    p = new Vector2(thing.x + dx / far * least, thing.y - 8f + dy / far * least / 1.5f);
                }
            if (Find(SanctuaryBook.Barn) is HomeThing barn) p = Beside(p, barn, -205f, 205f, 150f, -6f);
            if (Find(SanctuaryBook.Shelter) is HomeThing shelter)
            {
                // Its side walls; the front is open.
                p = Beside(p, shelter, -150f, 165f, 190f, 78f);
                p = Beside(p, shelter, 42f, 165f, 160f, -4f);
            }
            if (Find(SanctuaryBook.Bridge) is HomeThing bridge)
            {
                p = Beside(p, bridge, -118f, 118f, 116f, 96f);
                p = Beside(p, bridge, -118f, 118f, 36f, 12f);
            }
            return new Vector2(Mathf.Clamp(p.x, 70f, Width - 70f), Mathf.Clamp(p.y, 150f, Height - 70f));
        }

        /// <summary>Out of a block by the shortest way; it lies from <paramref name="left"/> to <paramref name="right"/> of a thing's foot, and from <paramref name="high"/> to <paramref name="low"/> above it.</summary>
        static Vector2 Beside(Vector2 p, HomeThing thing, float left, float right, float high, float low)
        {
            float l = p.x - thing.x - left, r = thing.x + right - p.x, d = thing.y - low - p.y, u = p.y - (thing.y - high), least = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
            if (least <= 0f) return p;
            if (least == d) p.y = thing.y - low;
            else if (least == l) p.x = thing.x + left;
            else if (least == r) p.x = thing.x + right;
            else p.y = thing.y - high;
            return p;
        }

        Vector2 Hide()
        {
            float angle = random() * Mathf.PI * 2f, far = Mathf.Sqrt(random()) * 0.82f;
            return new Vector2(620f + Mathf.Cos(angle) * 190f * far, 800f + Mathf.Sin(angle) * 92f * far);
        }

        /// <summary>The names on the far view: what is always there, and the places her friends have brought.</summary>
        public List<Place> Places()
        {
            var places = new List<Place>
            {
                new Place { name = "Friendship Tree", sign = new Vector2(1400f, 1400f), spot = new Vector2(1400f, 1425f) },
                new Place { name = "Barn", sign = new Vector2(1400f, 850f), spot = new Vector2(1240f, 915f) },
                new Place { name = "The road", sign = new Vector2(1050f, 1720f), spot = new Vector2(1160f, 1690f) },
            };
            foreach (var friend in Friends)
                if (!string.IsNullOrEmpty(friend.home.place))
                    places.Add(new Place { name = friend.home.place, sign = friend.home.sign, spot = friend.home.spot + new Vector2(70f, 40f) });
            return places;
        }

        /// <summary>The green land, as circles: round the tree from the first day, and one for each friend.</summary>
        public static readonly Vector3[] Heart = { new Vector3(1400f, 1160f, 640f), new Vector3(1070f, 1600f, 250f) };

        // ---- What she does ----

        public static string Word(Deed deed) => deed switch
        {
            Deed.Nuzzle => "Nuzzle", Deed.LookUp => "Look up!", Deed.Rest => "Rest", Deed.Splash => "Splash!", Deed.Roll => "Roll!",
            Deed.Munch => "Munch!", Deed.Dig => "Dig!", Deed.Pull => "Pull!", Deed.Road => "Hop in!", Deed.Push => "Push!", Deed.Pick => "Munch!", _ => "Oink!",
        };

        /// <summary>Walks there by herself; any push of the stick takes over.</summary>
        public void WalkTo(Vector2 to) { goal = Free(to); goalFor = 0f; }

        /// <summary>At once in another place (a tap on the far view).</summary>
        public void GoTo(Place place)
        {
            goal = null;
            Doing = Deed.None;
            Her = Free(place.spot);
            Said?.Invoke(place.name switch
            {
                "Friendship Tree" => "This is the heart of the Sanctuary.",
                "Straw house" => "Room for everyone. Shall we rest a while?",
                "Barn" => "The door is always open. They come and go as they like.",
                "The road" => RoadLine(),
                "Woodland" => "Something is hidden in the soil. Follow her nose!",
                "Pond" => "The river keeps the pond fresh.",
                "Mud pool" => "The mud is just right today.",
                "Orchard" => "The apples are ripe. Give a tree a shake!",
                "Berries" => "The blackberries are ripe. Help yourself!",
                "Mushrooms" => "Dolly's mushroom ring. These are good to eat!",
                _ => Friends.Find(f => f.home.place == place.name)?.home.line ?? "",
            });
        }

        string RoadLine() => Friends.Count + coming.Count >= Pigs ? "Everyone is home. The vet still loves a drive!"
            : $"{Waiting(Pigs - Friends.Count - coming.Count)} out there. Shall we go and help?";

        static string Waiting(int n) => n == 1 ? "1 friend still waits" : $"{n} friends still wait";

        Deed ZoneHere()
        {
            Vector2 d = Her - new Vector2(1400f, 1390f);
            if (new Vector2(d.x, d.y * 1.3f).magnitude < 150f) return Deed.LookUp;
            if ((Her - new Vector2(1210f, 905f)).magnitude < 90f) return Deed.Rest;
            if (Find(SanctuaryBook.Shelter) is HomeThing shelter && (Her - shelter.Foot - new Vector2(-43f, -25f)).magnitude < 95f) return Deed.Rest;
            var truck = Find(SanctuaryBook.Truck);
            if (truck != null && new Vector2(Her.x - truck.x, (Her.y - truck.y) * 1.3f).magnitude < 165f) return Deed.Road;
            if (IsWater(Her)) return Deed.Splash;
            if (IsMud(Her)) return Deed.Roll;
            if (IsSoil(Her)) return Deed.Dig;
            foreach (var thing in Things)
            {
                if (thing.picture == SanctuaryBook.AppleTree && new Vector2(Her.x - thing.x, (Her.y - thing.y) * 1.2f).magnitude < 125f) return Deed.Munch;
                if (thing.picture == SanctuaryBook.Garden && On(thing, Her, 1.15f, 1.3f)) return Deed.Pull;
            }
            if (Snack != null) return Deed.Pick;
            if (LogBeside(Her) != null) return Deed.Push;
            return Deed.None;
        }

        /// <summary>The nearest ripe berries or mushroom in reach of her snout.</summary>
        HomeThing SnackHere()
        {
            HomeThing nearest = null;
            float best = 1f;
            foreach (var thing in Things)
            {
                if (SanctuaryBook.FoodOf(thing.picture) == null || Size(thing) < 1f) continue;
                float far = new Vector2(Her.x - thing.x, (Her.y - thing.y) * 1.3f).magnitude / (thing.picture == SanctuaryBook.Berries ? 100f : 74f);
                if (far >= best) continue;
                best = far;
                nearest = thing;
            }
            return nearest;
        }

        /// <summary>It is eaten, and begins to grow again.</summary>
        void Eat(Vector2 at, string food, string word = "Munch!")
        {
            Munched?.Invoke(at, food);
            Popped?.Invoke(word, PopKind.Good, null);
        }

        void Pick(HomeThing snack)
        {
            if (snack == null) { Doing = Deed.None; return; }
            bool berries = snack.picture == SanctuaryBook.Berries;
            DoingLeft = 1.1f;
            pulled[snack] = clock + 0.45f;
            if (Mathf.Abs(snack.x - Her.x) > 6f) Side = Mathf.Sign(snack.x - Her.x);
            Later(0.45f, () => Eat(snack.Foot - new Vector2(0f, snack.height * 0.4f), SanctuaryBook.FoodOf(snack.picture)));
            Said?.Invoke(berries ? "Pigs love berries, and carry the seeds to new places." : "These are safe. Only eat ones a grown-up has checked!");
        }

        public void Act()
        {
            if (Doing != Deed.None) return;
            var deed = Offer;
            goal = null;
            if (deed == Deed.Road) { RoadAsked?.Invoke(); return; }
            Doing = deed;
            DoingLeft = 2.4f;
            Did?.Invoke(deed);
            switch (deed)
            {
                case Deed.Nuzzle:
                    DoingLeft = 1.5f;
                    Near.hop = 1.4f;
                    Said?.Invoke(Near.home.line);
                    return;
                case Deed.Oink:
                    DoingLeft = 0.9f;
                    int i = 0, heard = 0;
                    foreach (var friend in Friends)
                    {
                        i++;
                        if ((friend.at - Her).magnitude > book.oinkReach) continue;
                        heard++;
                        friend.called = 5f;
                        friend.to = Her + new Vector2(Mathf.Cos(i * 2.4f) * (80f + i * 6f), Mathf.Sin(i * 2.4f) * (60f + i * 4f));
                    }
                    Said?.Invoke(heard > 0 ? "Her friends know her voice. Here they come!" : "No one is close enough to hear her.");
                    return;
                case Deed.LookUp:
                    Look?.Invoke(new Vector2(1400f, 1075f), 2.3f, 0.96f);
                    Popped?.Invoke(Friends.Count == 1 ? "1 friend" : Friends.Count + " friends", PopKind.Good, new Vector2(1400f, 1640f));
                    Said?.Invoke("Every friend who came home has her face on this tree.");
                    break;
                case Deed.Rest:
                    Said?.Invoke("Pigs make a nest to sleep in, and like to lie close together.");
                    for (int z = 0; z < 3; z++) Later(z * 0.55f, () => Popped?.Invoke("z", PopKind.Plain, null));
                    break;
                case Deed.Splash:
                    Popped?.Invoke("Splash!", PopKind.Plain, null);
                    Said?.Invoke("Pigs can swim, and cool off in water on a hot day.");
                    break;
                case Deed.Roll:
                    Popped?.Invoke("Squelch!", PopKind.Plain, null);
                    Said?.Invoke("Pigs can hardly sweat. Mud cools them and guards their skin from the sun.");
                    break;
                case Deed.Pick:
                    Pick(Snack);
                    return;   // there is more to eat beside it
                case Deed.Munch:
                    Shaken = Things.Find(t => t.picture == SanctuaryBook.AppleTree && new Vector2(Her.x - t.x, (Her.y - t.y) * 1.2f).magnitude < 125f);
                    for (int a = 0; a < 5; a++) Drop(Her + new Vector2((random() - 0.5f) * 260f, (random() - 0.5f) * 150f), 1f + a * 0.12f);
                    Said?.Invoke("She shook the tree! Apples for everyone.");
                    break;
                case Deed.Pull:
                    HomeThing carrot = null;
                    float closest = 150f;
                    foreach (var thing in Things)
                    {
                        float far = (thing.Foot - Her - new Vector2(Side * 30f, 0f)).magnitude;
                        if (!SanctuaryBook.IsCarrot(thing.picture) || far >= closest || Size(thing) < 1f) continue;
                        closest = far;
                        carrot = thing;
                    }
                    if (carrot != null)
                    {
                        pulled[carrot] = clock + 0.8f;
                        if (Mathf.Abs(carrot.x - Her.x) > 6f) Side = Mathf.Sign(carrot.x - Her.x);
                    }
                    Later(0.8f, () => { Dug(carrot?.Foot ?? Her, SanctuaryBook.CarrotFood, "A carrot!"); });
                    Said?.Invoke("Eva says you may have one. Just one.");
                    break;
                case Deed.Push:
                    Push(LogBeside(Her));
                    break;
                case Deed.Dig:
                    int treat = Treats.FindIndex(t => Scent(t) < 52f);
                    Later(1.1f, () =>
                    {
                        if (treat < 0)
                        {
                            Popped?.Invoke("Only soil", PopKind.Plain, null);
                            Said?.Invoke("Not here. Follow her nose!");
                            return;
                        }
                        Treats[treat] = Hide();
                        Dug(Her + new Vector2(Side * 44f, 0f), random() < 0.5f ? SanctuaryBook.MushroomFood : SanctuaryBook.CarrotFood, "Found one!");
                        Said?.Invoke("A pig can smell food that is under the ground. Another one is hidden here!");
                    });
                    return;   // she may dig again and again before she nuzzles someone
            }
            used = true;
        }

        /// <summary>Over it goes, away from her, as far as there is room; something good often lies under it.</summary>
        void Push(Log log)
        {
            if (log == null) { Doing = Deed.None; return; }
            float way = Her.y > log.Middle ? -1f : 1f, to = log.shift + way * LogStep;
            var there = new Vector2(log.thing.x, log.thing.y + to);
            if (Mathf.Abs(to) > LogFar || IsWater(there, 12f) || (Free(there) - there).magnitude > 1f)
            {
                DoingLeft = 0.8f;
                Popped?.Invoke("Stuck!", PopKind.Plain, null);
                Said?.Invoke("It won't go any further. Try it from the other side!");
                return;
            }
            DoingLeft = 1.5f;
            log.from = log.shift;
            log.to = to;
            log.rolling = 1f;
            var under = new Vector2(Her.x, log.Y - 4f);
            Said?.Invoke("A pig's snout is strong. What is under there?");
            Later(1.3f, () =>
            {
                if (random() < 0.6f) Dug(under, SanctuaryBook.MushroomFood, "A mushroom!");
                else Popped?.Invoke("Just beetles", PopKind.Plain, null);
            });
        }

        /// <summary>Something good comes up, hangs there for a moment, and then she eats it.</summary>
        void Dug(Vector2 at, string food, string word)
        {
            Found?.Invoke(at, food);
            Popped?.Invoke(word, PopKind.Good, null);
            Later(1.35f, () => Eat(at - new Vector2(0f, 60f), food));
        }

        void Roll(float dt)
        {
            foreach (var log in Logs)
            {
                if (log.rolling <= 0f) continue;
                log.rolling = Mathf.Max(0f, log.rolling - dt / 1.2f);
                log.shift = Mathf.Lerp(log.from, log.to, Mathf.SmoothStep(0f, 1f, 1f - log.rolling));
                // She stays behind it with her snout.
                if (Doing == Deed.Push) Her = new Vector2(Her.x, Mathf.MoveTowards(Her.y, log.Middle - Mathf.Sign(log.to - log.from) * (LogDeep + 8f), dt * 120f));
            }
        }

        void Later(float seconds, Action what) => later.Add((clock + seconds, what));

        float Scent(Vector2 treat) => new Vector2(treat.x - Her.x, (treat.y - Her.y) * 1.2f).magnitude;

        /// <summary>An apple for whoever is quickest; none in the water.</summary>
        public bool Drop(Vector2 at, float fall = 0.5f)
        {
            if (Apples.Count >= book.mostApples || IsWater(at, 20f) || at.x < 80f || at.y < 150f || at.x > Width - 80f || at.y > Height - 60f) return false;
            Apples.Add(new Apple { at = at, fall = fall });
            return true;
        }

        // ---- Time ----

        /// <param name="push">The way she is led, y down, up to 1 long.</param>
        public void Step(float dt, Vector2 push)
        {
            clock += dt;
            for (int i = later.Count - 1; i >= 0; i--)
                if (later[i].at <= clock) { var what = later[i].what; later.RemoveAt(i); what(); }
            Arrive(dt);
            Roll(dt);
            Walk(dt, push);
            if (!hopped && Moving && LogUnder(Her, out _) != null)
            {
                hopped = true;
                Said?.Invoke("Up she goes! Wild pigs leap over fallen logs too.");
            }
            foreach (var apple in Apples) apple.fall = Mathf.Max(0f, apple.fall - dt * 1.6f);
            int bite = Moving ? Apples.FindIndex(a => a.fall <= 0f && (a.at - Her).magnitude < 40f) : -1;
            if (bite >= 0)
            {
                Eat(Apples[bite].at, SanctuaryBook.Apple);
                Apples.RemoveAt(bite);
            }
            // A mushroom right before her feet is eaten as she goes, like an apple.
            if (Moving && Things.Find(t => SanctuaryBook.IsMushroom(t.picture) && (t.Foot - Her).sqrMagnitude < 24f * 24f && Size(t) >= 1f) is HomeThing mushroom)
            {
                pulled[mushroom] = clock - 0.01f;
                Eat(mushroom.Foot, SanctuaryBook.MushroomFood);
            }
            Live(dt);
            Smell(dt);
        }

        void Arrive(float dt)
        {
            if (Growing != null && (Grown += dt) > 2.6f) Growing = null;
            if (coming.Count == 0 || clock < nextArrival || Growing != null || Doing != Deed.None) return;
            nextArrival = clock + book.arrivalSeconds;
            Growing = MoveIn(coming.Dequeue());
            Growing.hop = 2.4f;
            Grown = 0f;
            var home = Growing.home;
            Look?.Invoke(home.reach > 0f ? (home.spot + home.land) / 2f - new Vector2(0f, 30f) : home.spot, 3.6f, 0.78f);
            Said?.Invoke($"{home.pig} is home! She brought {home.gift}.");
            CameHome?.Invoke(Growing);
        }

        void Walk(float dt, Vector2 push)
        {
            if (push.sqrMagnitude > 0.0001f) goal = null;
            else if (goal is Vector2 to)
            {
                goalFor += dt;
                push = to - Her;
                if (push.magnitude < 8f || goalFor > 14f) { goal = null; push = Vector2.zero; }
                else push = push.normalized;
            }
            push = Vector2.ClampMagnitude(push, 1f);
            if (Doing != Deed.None)
            {
                DoingLeft -= dt;
                // A push ends it, but not before it has begun to show.
                if (DoingLeft <= 0f || push.magnitude > 0.3f && DoingLeft < 1.8f && Doing != Deed.Dig) Doing = Deed.None;
            }
            bool water = IsWater(Her), mud = IsMud(Her);
            Moving = Doing == Deed.None && push.magnitude > 0.08f;
            if (Moving)
            {
                var before = Her;
                Her = Free(Her + new Vector2(push.x, push.y * 0.85f) * (book.walkSpeed * (water || mud ? book.wadeShare : 1f) * dt));
                if (Mathf.Abs(push.x) > 0.1f) Side = Mathf.Sign(push.x);
                StepPhase += (Her - before).magnitude / 34f * Mathf.PI;
            }
            else StepPhase = 0f;
            Leap = Mathf.Max(0f, Leap - dt);
            bool up = LogUnder(Her, out _) != null;
            if (up != onLog && Moving) Leap = Mathf.Max(Leap, LeapSeconds * (up ? 1f : 0.6f));
            onLog = up;
            if (mud) Muddy = true;
            if (!water || !Muddy) return;
            Muddy = false;
            Popped?.Invoke("All clean!", PopKind.Good, null);
            Said?.Invoke("The water washes the mud off.");
            Washed?.Invoke();
        }

        void Live(float dt)
        {
            Near = null;
            float best = 105f;
            foreach (var friend in Friends)
            {
                friend.hop = Mathf.Max(0f, friend.hop - dt);
                friend.called = Mathf.Max(0f, friend.called - dt);
                friend.moving = false;
                float far = new Vector2(friend.at.x - Her.x, (friend.at.y - Her.y) * 1.3f).magnitude;
                if (far < best) { best = far; Near = friend; }
            }
            foreach (var friend in Friends) Live(friend, dt);
            if (Near != null && !Near.moving && Near.home.life != HomeLife.Rest) Near.side = Her.x > Near.at.x ? 1f : -1f;

            if (Doing != Deed.Pick) Snack = SnackHere();
            var here = ZoneHere();
            if (here != zone)
            {
                used = false;
                if (here == Deed.Dig) Said?.Invoke("Something is hidden in the soil. Follow her nose!");
                if (here == Deed.Push && !toldOfLogs) Said?.Invoke("An old log! She can walk on it, or push it with her snout.");
                if (here == Deed.Road) Said?.Invoke(RoadLine());
            }
            toldOfLogs |= here == Deed.Push;
            zone = here;
            Offer = Near != null && (here == Deed.None || used) ? Deed.Nuzzle : here == Deed.None ? Deed.Oink : here;
        }

        void Live(Friend friend, float dt)
        {
            if (friend.eating > 0f)
            {
                friend.eating -= dt;
                if (friend.eating > 0f) return;
                friend.hop = 0.9f;
                if (friend.apple != null) { Apples.Remove(friend.apple); Munched?.Invoke(friend.apple.at, SanctuaryBook.Apple); }
                friend.apple = null;
                return;
            }
            if (friend.apple != null && !Apples.Contains(friend.apple)) friend.apple = null;
            if (friend.apple == null)
            {
                float closest = book.appleSmell;
                foreach (var apple in Apples)
                {
                    float far = (apple.at - friend.at).magnitude;
                    if (apple.fall > 0f || far >= closest || Friends.Exists(f => f.apple == apple)) continue;
                    closest = far;
                    friend.apple = apple;
                }
            }
            Vector2 to = friend.to;
            float speed = 62f;
            if (friend.apple != null)
            {
                to = friend.apple.at + new Vector2(friend.at.x < friend.apple.at.x ? -30f : 30f, 0f);
                speed = 190f;
            }
            else if (friend.called > 0f) speed = 170f;
            else if (friend.home.life != HomeLife.Wander) { to = friend.home.spot; speed = 90f; }
            else if (friend == Near) return;   // she stays to say hello
            else
            {
                bool away = (friend.at - friend.home.spot).magnitude >= 260f;
                if (friend.wait > 0f)
                {
                    friend.wait -= dt;
                    if (!away) return;
                    friend.to = friend.home.spot;   // an apple or a call took her far: home first
                }
                else if (!friend.strolling)
                {
                    var next = friend.home.spot + new Vector2((random() - 0.5f) * 240f, (random() - 0.5f) * 130f);
                    friend.to = IsWater(next, 30f) || IsMud(next) ? friend.home.spot : Free(next);
                    friend.strolling = true;
                    friend.strolled = 0f;
                }
                else if ((friend.strolled += dt) > 12f) { friend.strolling = false; friend.wait = 2f; return; }
                to = friend.to;
            }
            var way = to - friend.at;
            if (way.magnitude < 7f)
            {
                friend.step = 0f;
                if (friend.apple != null) { friend.eating = 0.8f; friend.side = friend.apple.at.x > friend.at.x ? 1f : -1f; }
                else if (friend.called <= 0f) { friend.wait = 3f + random() * 6f; friend.strolling = false; }
                return;
            }
            var step = way.normalized * (speed * dt);
            friend.at = friend.home.life == HomeLife.Wander || friend.apple != null || friend.called > 0f ? Free(friend.at + step, 12f) : friend.at + step;
            if (Mathf.Abs(way.x) > 6f) friend.side = Mathf.Sign(way.x);
            friend.step += speed * dt / 30f * Mathf.PI;
            friend.moving = true;
        }

        void Smell(float dt)
        {
            if (zone != Deed.Dig || !Moving || (sniff -= dt) > 0f) return;
            sniff = 0.75f;
            float near = float.MaxValue;
            foreach (var treat in Treats) near = Mathf.Min(near, Scent(treat));
            Popped?.Invoke(near < 52f ? "Here!" : near < 120f ? "Warmer" : "sniff", near < 52f ? PopKind.Good : PopKind.Plain, null);
            if (near < 52f) Said?.Invoke("Right here! Dig!");
        }
    }
}
