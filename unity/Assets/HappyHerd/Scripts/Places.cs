using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>How a place is painted: an open field, a barn inside, town streets or a forest.</summary>
    public enum PlaceLook { Field, Barn, Town, Forest }

    /// <summary>What ended a life, saved so the Life Ended screen can say it.</summary>
    public enum LifeEnd { None, Starved, Struck, Grief, Safe }

    /// <summary>
    /// One stretch of the road out: the Shed, the Farm, the Town, the Forest. Her age moves her on.
    /// The switches say which of the farm's rules apply here.
    /// </summary>
    [Serializable]
    public class PlaceSettings
    {
        public string name = "Farm";
        [Tooltip("Her age when she arrives here, in years.")]
        public float startAge;
        [Tooltip("Not on the road by age: a farmer who catches her takes her here (the Shed), once in a life.")]
        public bool captive;
        [Tooltip("How fast she ages here: 1 as usual, 0.25 a quarter as fast.")]
        public float agePace = 1f;
        [Tooltip("Where the farrowing crate she wakes in stands, in field pixels (y down).")]
        public Vector2 crateSpot;
        [Tooltip("Where she stands to slip through the barn door into the captive place, in field pixels (y down). 0, 0: no barn.")]
        public Vector2 barnDoor;
        [Tooltip("Farmers, who take piglets, can come here.")]
        public bool farmers = true;
        [Tooltip("Butchers can come here.")]
        public bool butchers = true;
        [Tooltip("A hay pile appears when a butcher arrives.")]
        public bool hay = true;
        [Tooltip("The mud wallows are here.")]
        public bool mud = true;
        [Tooltip("20 rows of 20 squares, from the top: . floor, # wall, C crate, D door, F trough, H hiding spot, A barn. Empty: an open field.")]
        [TextArea(4, 22)]
        public string map = "";
        [Tooltip("Floor boards and barn walls instead of grass.")]
        public bool indoor;
        [Tooltip("Dim inside: she, the troughs and the farmer's torch give the only light.")]
        public bool dark;
        [Tooltip("Food only appears at the troughs (F on the map).")]
        public bool foodAtTroughs;
        [Tooltip("Farmers come in through the door and walk a round, chasing her only once they see her.")]
        public bool patrol;
        [Tooltip("The farmer's round in field pixels (y down), walked in order and round again.")]
        public Vector2[] patrolRoute = new Vector2[0];
        [Tooltip("She leaves by breaking the door (D) with an Oink; it gives way by itself if she can't.")]
        public bool breakOut;
        [Tooltip("She leaves in a rescuer's pickup: the Getaway, a short chase on the road.")]
        public bool getaway;
        [Tooltip("How the map is painted.")]
        public PlaceLook look = PlaceLook.Field;
        [Tooltip("Most butchers at once here; 0 means by difficulty and age.")]
        public int maxButchers;
        [Tooltip("Most farmers at once here; 0 means by difficulty.")]
        public int maxFarmers;
        [Tooltip("The shops on this place's street. With shops, butchers only come out of a shop that has sold out.")]
        public ShopSettings[] shops = new ShopSettings[0];
        [Tooltip("When a butcher sees her, posters go up and hunters are faster for a while.")]
        public bool posters;
        [Tooltip("Berries and mushrooms grow only on the bushes (F on the map), each regrowing this many seconds after she eats it (longer in a lean season). 0: food appears anywhere as usual.")]
        public float regrowSeconds;
        [Tooltip("How much of each day is night, 0 to 1; 0 means the usual dusk.")]
        public float nightShare;
        [Tooltip("How dark the night gets, 0 to 1; 0 means the usual.")]
        public float nightDarkness;
        [Tooltip("Hunters sit in the tree stands (S on the map) at dawn and dusk, watching the corn (B), and go home at night.")]
        public bool treeStands;
        [Tooltip("Deer grazing here; they bolt from a hunter in his stand.")]
        public int deer;
        [Tooltip("How bright the drawn floor is, 0.5 to 1: a little dimmer on a busy floor lets her, the food and the hunters stand out.")]
        [Range(0.5f, 1f)]
        public float floorShade = 1f;
        [Tooltip("Rocks that only show in the snow: x and y where each stands on the ground, in field pixels (y down), and z its radius. In winter everyone has to go round them.")]
        public Vector3[] winterRocks = new Vector3[0];
        [Tooltip("The light the sow stands in: her picture is tinted by it, so she sits in the scene (white: as drawn).")]
        public Color sowTint = Color.white;
        [Tooltip("How many of this place's pigs must be free (over all lives) before the road goes on; the Shed's count with the Farm's.")]
        public int gatePigs;
        [Tooltip("Where she stands to leave once the road is open, in field pixels (y down).")]
        public Vector2 roadOut;
        [Tooltip("The age she comes close to but never passes here, however long she stays; 0: the next place's start age. The Farm's is the age from which no farmers come.")]
        public float ageTo;

        public PlaceSettings() { }

        public PlaceSettings(string name, float startAge)
        {
            this.name = name;
            this.startAge = startAge;
        }
    }

    /// <summary>The words for how far a life got, for the Life Ended screen and the banner.</summary>
    public static class Journey
    {
        public const string End = "Sanctuary";

        static string The(string place) => "the " + place;
        /// <summary>"on the Farm", "in the Town".</summary>
        public static string In(PlaceSettings place) => (place.look == PlaceLook.Field ? "on " : "in ") + The(place.name);

        /// <summary>Where the road leads from a place: the next one, or the Sanctuary.</summary>
        public static string Next(GameConfig config, int place)
        {
            if (config.Place(place).captive) place = config.PlaceIndexAt(0f);
            int next = config.NextOnRoad(place);
            return next < config.PlaceCount ? config.Place(next).name : End;
        }

        /// <summary>"The Town, 4 more friends open the road on": shown when she arrives somewhere.</summary>
        /// <param name="toGo">How many more pigs open the road from there.</param>
        /// <param name="back">She has broken out of the Shed and is back here.</param>
        /// <param name="sneaked">She slipped into the Shed by herself.</param>
        public static string Arrival(GameConfig config, int place, int toGo, bool back = false, bool sneaked = false) =>
            Upper(The(config.Place(place).name)) + ", " + (
                config.Place(place).captive ? sneaked ? "sneaking in" : "caught and locked in" :
                back ? "free again" :
                toGo > 0 ? $"{Gate.More(toGo)} open{(toGo == 1 ? "s" : "")} the road on" : "the road is open");

        /// <summary>"She reached the Town. 3 more friends open the way to the Forest."</summary>
        public static string HowFar(GameConfig config, int place, int toGo, bool sanctuary = false)
        {
            if (sanctuary) return $"She reached the {End}.";
            string where = config.Place(place).captive ? $"She was locked in {The(config.Place(place).name)}."
                : place == config.PlaceIndexAt(0f) ? $"She never left {The(config.Place(place).name)}." : $"She reached {The(config.Place(place).name)}.";
            string next = The(Next(config, place));
            return where + (toGo > 0 ? $" {Gate.More(toGo)} open{(toGo == 1 ? "s" : "")} the way to {next}." : $" The way to {next} is open.");
        }

        /// <summary>The pigs not yet freed where she stopped, or failing that in the Shed, or in the next place.</summary>
        public static string StillWaiting(GameConfig config, IEnumerable<Quest> quests, Progress progress, int place)
        {
            var look = new List<int> { place };
            if (config.CaptivePlace >= 0 && config.CaptivePlace != place) look.Add(config.CaptivePlace);
            int from = config.Place(place).captive ? config.PlaceIndexAt(0f) : config.NextOnRoad(place);
            for (int p = from; p < config.PlaceCount; p = config.NextOnRoad(p)) look.Add(p);
            foreach (int p in look)
            {
                var names = new List<string>();
                foreach (var quest in quests)
                    if (config.PlaceOf(quest) == p && !progress.freedPigs.Exists(f => f.name == quest.pigName))
                        names.Add(quest.pigName);
                if (names.Count == 0) continue;
                string where = In(config.Place(p));
                if (names.Count == 1) return $"{names[0]} is still waiting {where}.";
                if (names.Count == 2) return $"{names[0]} and {names[1]} are still waiting {where}.";
                return $"{names[0]}, {names[1]} and {names.Count - 2} more are still waiting {where}.";
            }
            return "";
        }

        /// <summary>Who lives at the Sanctuary with her: the pigs freed so far.</summary>
        public static string LivingHere(List<string> names)
        {
            if (names.Count == 0) return "She is the first of the herd to arrive. Free the others and they will live here too.";
            if (names.Count == 1) return $"{names[0]} lives here with her.";
            if (names.Count <= 4) return $"{string.Join(", ", names.GetRange(0, names.Count - 1))} and {names[names.Count - 1]} live here with her.";
            return $"{names[0]}, {names[1]}, {names[2]} and {names.Count - 3} more live here with her.";
        }

        /// <summary>The first news of a life: born on the Farm, or already some way along the road.</summary>
        public static string Beginning(GameConfig config, int place, int toGo) =>
            (config.Place(place).startAge <= 0f ? $"Born {In(config.Place(place))}." : $"{Years(config.Place(place).startAge)} years old, {In(config.Place(place))}.")
            + (toGo > 0 ? $" {Gate.More(toGo)} open{(toGo == 1 ? "s" : "")} the road to the {Next(config, place)}!" : $" The way to the {Next(config, place)} is open.");

        /// <summary>"Farm · 2 more friends to the Town": the line under her age.</summary>
        public static string Where(GameConfig config, int place, int toGo) =>
            config.Place(place).captive ? $"Locked in {The(config.Place(place).name)}"
            : toGo > 0 ? $"{config.Place(place).name} · {Gate.More(toGo)} to the {Next(config, place)}"
            : $"{config.Place(place).name} · the {Next(config, place)} is open";

        static string Years(float years) => Mathf.RoundToInt(years).ToString();
        static string Upper(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    /// <summary>Where she is on the road out, and how she moves on.</summary>
    public partial class HerdSim
    {
        /// <summary>Which place she is in, counting from 0 (the Shed).</summary>
        public int PlaceIndex { get; private set; }
        public PlaceSettings Place => config.Place(PlaceIndex);
        public int PlaceCount => config.PlaceCount;
        /// <summary>Raised when she comes to another place (not for the first one).</summary>
        public event Action<PlaceSettings> PlaceChanged;
        /// <summary>All the food went at once (she moved on); the new place's food follows.</summary>
        public event Action FoodCleared;

        MapGrid[] maps;

        /// <summary>The walls of the place she is in (none on an open field).</summary>
        public MapGrid Map
        {
            get
            {
                maps ??= new MapGrid[config.PlaceCount];
                int i = Mathf.Clamp(PlaceIndex, 0, maps.Length - 1);
                var map = maps[i] ??= new MapGrid(config.Place(i).map, config.fieldSize);
                // Everyone's feet are below their middle, so that is where they meet a rock (or the truck).
                map.SetRocks(RocksHere(config.Place(i)), config.playerRadius);
                return map;
            }
        }

        float Body => config.bodyRadius;

        /// <summary>The door glows: an Oink near it breaks her out.</summary>
        public bool BreakingOut { get; private set; }
        public float BreakOutLeft { get; private set; }
        /// <summary>The middle of the place's door, in field pixels; null if it has none.</summary>
        public Vector2? Door => Map.DoorCentre;
        public event Action BreakOutStarted;
        /// <summary>Where the door was, and whether her Oink did it (or it gave way by itself).</summary>
        public event Action<Vector2, bool> DoorBroken;
        bool doorOpen;

        /// <summary>Just inside the door, where farmers and visitors come in; null without a door.</summary>
        Vector2? Entrance => Door is Vector2 door ? Map.NearestOpen(door, Body) : (Vector2?)null;

        /// <summary>True while <see cref="PlaceChanged"/> tells of her coming back to the Farm out of the Shed.</summary>
        public bool CameBack { get; private set; }

        void UpdatePlace(float dt)
        {
            int now = !Place.captive ? (leavingFor >= 0 ? leavingFor : PlaceIndex)
                : BreakingOut || doorOpen || DoneInside ? (cameFrom >= 0 ? cameFrom : config.PlaceIndexAt(Age)) : PlaceIndex;
            if (now == PlaceIndex) return;
            // Locked in the crate, she leaves once she is out of it.
            if (CrateStage != CrateStage.None) return;
            // The road ends at the Sanctuary.
            if (now >= config.PlaceCount) { EndLife(Phase.Nirvana, LifeEnd.Safe); return; }
            if (Place.getaway && !tookGetaway)
            {
                if (Getaway == null) StartGetaway();
                return;
            }
            if (Place.breakOut && Door is Vector2 door && !doorOpen)
            {
                if (!BreakingOut)
                {
                    BreakingOut = true;
                    BreakOutLeft = config.breakOutSeconds;
                    BreakOutStarted?.Invoke();
                    Message?.Invoke("She is strong enough now! Oink at the door to break out.", 4.5f);
                }
                BreakOutLeft -= dt;
                if (BreakOutLeft > 0f) return;
                BurstDoor(door, false);
            }
            BreakingOut = false;
            doorOpen = false;
            bool wasInside = Place.captive;
            CameBack = wasInside;
            Arrive(now);
            CameBack = false;
            if (wasInside) BackOutside();
            WelcomeFilmedFriend();
            Greet();
        }

        /// <summary>
        /// A fresh start in the next place: the hunters stay behind, the food is the new place's own, and she
        /// starts in the middle with her friends beside her. Her needs and any taken babies carry on; the road is long,
        /// so she is at least as old as the place asks.
        /// </summary>
        void Arrive(int place)
        {
            PlaceIndex = place;
            Progress.furthestPlace = Mathf.Max(Progress.furthestPlace, place);
            if (!Place.captive)
            {
                Progress.startPlace = place;
                Age = Mathf.Max(Age, Place.startAge);
            }
            ResetRoad();
            farmers.Clear();
            butchers.Clear();
            Hay = null;
            Hidden = false;
            PostersLeft = 0f;
            ArriveInForest();
            ResetShops();
            foods.Clear();
            FoodCleared?.Invoke();
            PlayerPosition = Map.NearestOpen(ArrivesAt, Body);
            for (int i = 0; i < friends.Count; i++)
            {
                var beside = PlayerPosition + new Vector2((i % 2 == 0 ? -1f : 1f) * (36f + 14f * (i / 2)), 28f);
                friends[i].position = friends[i].target = Map.NearestOpen(beside, Body);
                friends[i].pause = 1f;
            }
            if (Visitor != null)
            {
                if (Entrance is Vector2 door) { Visitor.position = door; Visitor.target = VisitorSpot(door); }
                else Visitor.position = Visitor.target = Map.NearestOpen(Visitor.position, Body);
            }
            foreach (var orb in orbs) orb.position = Inside(orb.position, 12f);
            MoveMarks();
            // A moment to look around before anyone new turns up.
            farmerTimer = Mathf.Max(farmerTimer, config.arrivalCalmSeconds);
            butcherTimer = Mathf.Max(butcherTimer, config.arrivalCalmSeconds);
            SpawnFood(Level.foodInit);
            PlaceChanged?.Invoke(Place);
        }

        /// <summary>An Oink near the glowing door breaks it.</summary>
        void OinkAtDoor()
        {
            if (DoorInReach) BurstDoor(Door.Value, true);
        }

        bool DoorInReach => BreakingOut && Door is Vector2 door && (PlayerPosition - door).magnitude <= config.breakOutRange;

        void BurstDoor(Vector2 door, bool byOink)
        {
            if (doorOpen) return;
            doorOpen = true;
            BreakingOut = false;
            DoorBroken?.Invoke(door, byOink);
            Shout(byOink ? "CRASH!" : "The door gave way!", PopKind.Good);
        }

        /// <summary>"Farm · 2 more friends to the Town", for the line under her age.</summary>
        public string WhereLine => Getaway != null
            ? $"On the road to the {config.Place(config.NextOnRoad(PlaceIndex)).name}"
            : BreakingOut && Place.captive ? "Oink at the red door!"
            : Journey.Where(config, PlaceIndex, PigsToGo);
    }
}
