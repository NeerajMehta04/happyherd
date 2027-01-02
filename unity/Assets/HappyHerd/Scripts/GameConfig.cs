using System;
using UnityEngine;

namespace HappyHerd
{
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>Tuning numbers from the web game. Positions and sizes are in field pixels, y down.</summary>
    [CreateAssetMenu(menuName = "Happy Herd/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Serializable]
        public struct DifficultySettings
        {
            public int foodInit;
            public float speedMultiplier;
            [Tooltip("However old she is, a chasing hunter never quite runs at more than this share of her own speed (0.8 is 80%), so she can always get away.")]
            public float chaseMost;
            public float blastCooldown;
            public float respawn;
            public float damage;
            public int maxFarmers;
            public float raidChance;
        }

        /// <summary>How a season changes the farm. 1 is the normal game.</summary>
        [Serializable]
        public struct SeasonSettings
        {
            [Tooltip("More than 1: more food grows and the field is kept fuller.")]
            public float foodPlenty;
            [Tooltip("How fast hunger drains.")]
            public float hungerDrain;
            [Tooltip("How fast butchers and farmers walk.")]
            public float hunterSpeed;
            [Tooltip("How often hunters turn up.")]
            public float hunterRate;
        }

        public Difficulty difficulty = Difficulty.Medium;

        [Header("Field")]
        public float fieldSize = 480f;
        public float fenceMargin = 44f;

        [Header("Pig")]
        public Vector2 playerStart = new Vector2(240f, 240f);
        public float playerSpeed = 115f;
        [Tooltip("Seconds she takes to reach her full speed and to come to a stop. 0: at once, as in the web game.")]
        public float startSeconds = 0.13f, stopSeconds = 0.09f;
        public float playerRadius = 15f;
        [Tooltip("How close the middle of a pig or hunter may come to a wall. Small enough to fit a one-square gap.")]
        public float bodyRadius = 10f;
        public float touchDeadZone = 12f;

        [Header("Food")]
        public float foodRadius = 9f;
        [Tooltip("A light outline round the sow, in field pixels. 0: none (it made her look like a paper sticker).")]
        public float sowRimWidth = 0f;
        [Tooltip("How far the sow travels with each step (px): her walk frames swap once per step, so her feet keep pace with the ground.")]
        public float sowStepLength = 18f;
        public float foodSpawnMargin = 52f;
        public int minFood = 4;

        [Header("Needs")]
        public float hungerDrain = 3.5f;
        public float starveDamage = 4f;
        public float foodValue = 32f;
        public float happyAbove = 50f;
        public float happyGain = 5f;
        public float happyLoss = 8f;
        public float starveWarningBelow = 18f;

        [Header("Time")]
        public float dayLength = 30f;
        public int daysPerYear = 1;
        public float lifespanYears = 20f;

        [Header("The road out")]
        [Tooltip("The places of the road, youngest first. She moves on once enough of a place's pigs are free (gatePigs).")]
        public PlaceSettings[] places = DefaultPlaces();
        [Tooltip("Seconds until the child comes to play at the start of a life, or the next visitor once she is back from the Shed.")]
        public float childFirstSeconds = 7.5f;
        [Tooltip("Seconds until the first visitor of a place comes when it is not the child, and from one visitor coming to the next.")]
        public float visitorFirstSeconds = 45f;
        public float visitorEverySeconds = 60f;
        [Tooltip("However long a visitor stayed, at least this many seconds pass before the next one.")]
        public float visitorGapSeconds = 10f;
        [Tooltip("Seconds in a place before its way out can show, how close to it she must stand (px) and for how long, to leave.")]
        public float roadOpenSeconds = 4f;
        public float leaveReach = 26f;
        public float leaveSeconds = 0.6f;
        [Tooltip("Seconds after she arrives somewhere before any hunter can turn up.")]
        public float arrivalCalmSeconds = 4f;
        [Tooltip("In a place with a door, how far into the room a visitor walks before waiting (px), so she isn't met where the farmers come in.")]
        public float visitorWalkIn = 170f;
        [Tooltip("How fast a visitor walks in from the door (px/s). Their waiting time starts once they stop.")]
        public float visitorWalkSpeed = 70f;

        public static PlaceSettings[] DefaultPlaces() => new[]
        {
            new PlaceSettings("Shed", 0f)
            {
                captive = true, agePace = 0.25f, crateSpot = new Vector2(192f, 330f),
                map = ShedMap, butchers = false, hay = false, mud = false,
                indoor = true, dark = true, foodAtTroughs = true, patrol = true, breakOut = true, look = PlaceLook.Barn,
                sowTint = new Color(0.97f, 0.9f, 0.8f), maxFarmers = 1,
                patrolRoute = new[] { new Vector2(84f, 144f), new Vector2(396f, 144f), new Vector2(396f, 288f), new Vector2(84f, 288f) },
            },
            new PlaceSettings("Farm", 0f) { map = FarmMap, barnDoor = new Vector2(98f, 113f), getaway = true, gatePigs = 4, roadOut = new Vector2(352f, 398f), ageTo = 5f, floorShade = 0.94f, winterRocks = FarmRocks() },
            new PlaceSettings("Town", 8f) { map = TownMap, gatePigs = 4, roadOut = new Vector2(418f, 408f), look = PlaceLook.Town, hay = false, mud = false, maxButchers = 2, shops = TownShops(), hungerPace = 0.65f, floorShade = 0.86f, sowTint = new Color(0.98f, 0.96f, 0.94f) },
            new PlaceSettings("Forest", 14f)
            {
                map = ForestMap, gatePigs = 3, roadOut = new Vector2(306f, 86f), look = PlaceLook.Forest, farmers = false, butchers = false, hay = false, mud = false,
                regrowSeconds = 30f, nightShare = 0.4f, nightDarkness = 0.62f, treeStands = true, deer = 3, floorShade = 0.84f,
                sowTint = new Color(0.94f, 0.97f, 0.92f),
            },
        };

        /// <summary>
        /// The Town's shops, on the houses of its map: each butcher's different, none selling out at the same time, and
        /// the green shop in the middle of the upper street.
        /// </summary>
        static ShopSettings[] TownShops() => new[]
        {
            new ShopSettings("Family Butcher", "family", 2, 2, 7f, speed: 0.85f, patience: 22f),
            new ShopSettings("Green Shop", "green", 8, 2, 13f, plant: true),
            new ShopSettings("Prime Cuts", "prime", 14, 2, 9f, speed: 1.15f, patience: 11f),
            new ShopSettings("Meat Mart", "mart", 2, 10, 5f, patience: 15f) { greenAfter = 4, greenName = "Green Mart" },
            new ShopSettings("Pig Grill", "grill", 8, 10, 8f, patience: 15f) { greenAfter = 2, greenName = "Veggie Grill" },
            new ShopSettings("Sausages", "sausage", 14, 10, 10.5f, speed: 0.95f, patience: 18f),
        };

        /// <summary>The snowy rocks drawn in farm-floor-winter.</summary>
        static Vector3[] FarmRocks() => new[]
        {
            new Vector3(183f, 98f, 14f), new Vector3(204f, 100f, 8f), new Vector3(173f, 289f, 14f), new Vector3(412f, 49f, 8f),
        };

        /// <summary>The Farm: an open field with a barn (A) in its top left corner, whose door leads into the Shed.</summary>
        public const string FarmMap =
            "AAAAAA..............\n" +
            "AAAAAA..............\n" +
            "AAAAAA..............\n" +
            "AAAAAA..............\n" +
            "AAA.................";

        /// <summary>
        /// The Forest: trees (#), a river (W) across the middle with a log (L) to cross it, berry and mushroom
        /// bushes (F) that regrow slowly, ferns (H) to hide in, and hunters' tree stands (S) each looking over a
        /// pile of corn (B).
        /// </summary>
        public const string ForestMap =
            "####################\n" +
            "##..#....F....#..###\n" +
            "#.....##.....H...F.#\n" +
            "#.F..###..#.....#..#\n" +
            "#....##.......##...#\n" +
            "##.H...H..F..###.H.#\n" +
            "#...S....B.....#...#\n" +
            "#WWWWWWWLLWWWWWWWWW#\n" +
            "#WWWWWWWLLWWWWWWWWW#\n" +
            "#.......F...#...H..#\n" +
            "#.##..H.......##...#\n" +
            "#.##.......##..F...#\n" +
            "#.....#....##...#..#\n" +
            "#..F..##..H.B...S..#\n" +
            "#.H....#.......##.F#\n" +
            "#S...B.....##......#\n" +
            "#...##.HF..##..H...#\n" +
            "#..###.........#...#\n" +
            "##..#....H.......###\n" +
            "####################";

        /// <summary>
        /// The Town: two rows of three shops (<see cref="TownShops"/>), each with a wide street in front of it, a lane
        /// behind each row, alleys between, and hedges (H) to hide in that never run out.
        /// </summary>
        public const string TownMap =
            "####################\n" +
            "#..................#\n" +
            "#.####..####..####.#\n" +
            "#.####..####..####.#\n" +
            "#.####..####..####.#\n" +
            "#..................#\n" +
            "#..................#\n" +
            "#...H..........H...#\n" +
            "#.....H......H.....#\n" +
            "#..................#\n" +
            "#.####..####..####.#\n" +
            "#.####..####..####.#\n" +
            "#.####..####..####.#\n" +
            "#..................#\n" +
            "#..................#\n" +
            "#...H.........H....#\n" +
            "#........H.........#\n" +
            "#.H....H.....H.....#\n" +
            "#..................#\n" +
            "####################";

        /// <summary>
        /// The Shed: barn walls all round, pens along the top and bottom, two rows of crates, a trough in each
        /// corner and the door at the top (into the middle pen) that she breaks at age 4.
        /// </summary>
        public const string ShedMap =
            "####################\n" +
            "#######DD###########\n" +
            "##F..#....#....#.F##\n" +
            "##...#....#....#..##\n" +
            "##...#....#....#..##\n" +
            "##................##\n" +
            "##................##\n" +
            "##..CCC....CCC....##\n" +
            "##................##\n" +
            "##................##\n" +
            "##..CCC....CCC....##\n" +
            "##................##\n" +
            "##................##\n" +
            "##...#....#....#..##\n" +
            "##...#....#....#..##\n" +
            "##F..#....#....#.F##\n" +
            "##................##\n" +
            "##................##\n" +
            "####################\n" +
            "####################";

        static readonly PlaceSettings OpenField = new PlaceSettings("Farm", 0f);

        public int PlaceCount => places != null && places.Length > 0 ? places.Length : 1;

        public PlaceSettings Place(int index) =>
            places != null && places.Length > 0 ? places[Mathf.Clamp(index, 0, places.Length - 1)] : OpenField;

        /// <summary>The place a farmer takes her to when he catches her (the Shed); -1 if there is none.</summary>
        public int CaptivePlace
        {
            get
            {
                for (int i = 0; places != null && i < places.Length; i++) if (places[i].captive) return i;
                return -1;
            }
        }

        /// <summary>The place where a quest's pig waits and its visitor comes.</summary>
        public int PlaceOf(Quest quest) => quest.captive && CaptivePlace >= 0 ? CaptivePlace : PlaceIndexAt(quest.age);

        /// <summary>The next place on the road after this one, or <see cref="PlaceCount"/> at its end.</summary>
        public int NextOnRoad(int index)
        {
            int next = index + 1;
            while (next < PlaceCount && Place(next).captive) next++;
            return next;
        }

        /// <summary>The place on the road where a pig of this age waits: the last one whose start age is not above it.</summary>
        public int PlaceIndexAt(float age)
        {
            int found = Mathf.Max(0, NextOnRoad(-1));
            if (places == null || found >= places.Length) return 0;
            for (int i = 0; i < places.Length; i++)
                if (!places[i].captive && age >= places[i].startAge) found = i;
            return found;
        }

        /// <summary>The next place's start age, or a pig's full life.</summary>
        public float EndAge(int index) => NextOnRoad(index) < PlaceCount ? Place(NextOnRoad(index)).startAge : lifespanYears;

        /// <summary>The age she comes close to but never passes in this place, however long she stays.</summary>
        public float AgeTo(int index) => Place(index).ageTo > 0f ? Place(index).ageTo : EndAge(index);

        [Header("Caught on the Farm: into the Shed and out again")]
        [Tooltip("Seconds the farmer holds her, with the field going dim round them, before he walks off with her.")]
        public float captureGrabSeconds = 0.6f;
        [Tooltip("How fast he carries her to the barn (px/s).")]
        public float captureWalkSpeed = 260f;
        [Tooltip("The shortest and the longest his walk to the barn takes (seconds), however far it is.")]
        public Vector2 captureWalkSeconds = new Vector2(0.5f, 1.7f);
        [Tooltip("Seconds for the barn doors to shut behind them and all to go dark.")]
        public float captureShutSeconds = 0.8f;
        [Tooltip("From the second time in a life it all goes quicker: this share of the time.")]
        public float captureAgain = 0.6f;
        [Tooltip("Once out of the crate, seconds until the Shed's first visitor comes in.")]
        public float insideFirstVisitSeconds = 3f;
        [Tooltip("Seconds between one visitor leaving the Shed and the next coming in.")]
        public float insideVisitGapSeconds = 3f;
        [Tooltip("The least time in the Shed out of the crate before the door glows, when no visitors are left to come.")]
        public float insideMinSeconds = 15f;

        [Tooltip("Once a farmer has caught her this often inside the Shed, no more come in while she is there.")]
        public int insideCatches = 1;
        [Tooltip("When she is taken to the Shed again in the same life: how many visitors whose pigs still wait come for another try.")]
        public int insideVisitorsAgain = 1;

        [Header("The barn on the Farm: she can sneak into the Shed by herself")]
        [Tooltip("Her age when the barn door is first left open, if a pig in the Shed still waits.")]
        public float barnOpenAge = 1.5f;
        [Tooltip("How near the open door she must stand to slip in (px).")]
        public float barnReach = 24f;
        [Tooltip("Seconds she must stay at the open door, so walking past doesn't take her in.")]
        public float barnEnterSeconds = 0.7f;
        [Tooltip("Seconds it takes to go dark as she slips in.")]
        public float sneakSeconds = 0.6f;
        [Tooltip("Seconds in the Shed before the farmer looks in, when she came by herself.")]
        public float sneakCalmSeconds = 12f;

        [Header("The Shed: darkness, the farmer's round, the break-out")]
        [Tooltip("How far a patrolling farmer sees along his torch, in pixels.")]
        public float sightRange = 160f;
        [Tooltip("Half the width of his torch beam, in degrees.")]
        public float sightAngle = 32f;
        [Tooltip("Closer than this he notices her whichever way he faces.")]
        public float hearRange = 40f;
        [Tooltip("Out of his sight this long, he gives up and goes back to his round.")]
        public float loseSightSeconds = 3f;
        [Tooltip("Walking speed on his round, in pixels a second.")]
        public float patrolSpeed = 40f;
        [Tooltip("In a place with a round, a chasing farmer runs at least this many times his round speed.")]
        public float spottedSpeedFactor = 1.5f;
        [Tooltip("Seconds the door glows for her Oink before it gives way by itself.")]
        public float breakOutSeconds = 12f;
        [Tooltip("How near the door her Oink must be to burst it.")]
        public float breakOutRange = 110f;
        [Tooltip("How dark a dark place is, 0 to 1.")]
        public float darkness = 0.8f;
        [Tooltip("The light she carries round her, in pixels.")]
        public float sowLight = 105f;

        [Header("The Getaway: the chase on the road from the Farm to the Town")]
        [Tooltip("How long the chase lasts; her age waits meanwhile.")]
        public float getawaySeconds = 30f;
        [Tooltip("Straw bales on the back of the truck at the start.")]
        public int getawayBales = 5;
        [Tooltip("How far behind the farmer starts (1 far back, 0 caught up).")]
        public float getawayFarmerStart = 0.7f;
        [Tooltip("How fast he closes in, of the gap a second.")]
        public float getawayCloseRate = 0.08f;
        [Tooltip("How fast a bale rolls back to him, of the gap a second.")]
        public float getawayBaleSpeed = 1.5f;
        [Tooltip("How far he falls behind when he hits a bale.")]
        public float getawayBaleKnockback = 0.45f;
        [Tooltip("How far behind he drops after catching up.")]
        public float getawayCatchKnockback = 0.45f;
        [Tooltip("Life lost each time he catches up.")]
        public float getawayCatchDamage = 12f;
        [Tooltip("Seconds between Oinks on the road.")]
        public float getawayBlastCooldown = 1.5f;
        [Tooltip("How fast she walks along the truck bed, of its length a second.")]
        public float getawayWalkSpeed = 0.9f;
        [Tooltip("How fast she runs to the back when she is asked to push a bale from further up.")]
        public float getawayHurrySpeed = 1.6f;
        [Tooltip("The Push button throbs when he is nearer than this and no bale is rolling.")]
        public float getawayDanger = 0.35f;
        [Tooltip("How near the back (0) she must stand to push a bale (bed length 1).")]
        public float getawayReach = 0.35f;
        [Tooltip("When the filmmaker drives up alongside, in seconds from the start.")]
        public float getawayFilmStart = 4f;
        [Tooltip("How long she films.")]
        public float getawayFilmSeconds = 20f;
        [Tooltip("Bales to push off while she films to free her pig.")]
        public int getawayFilmBales = 3;

        [Header("The Town: the shops")]
        [Tooltip("Wrapped parcels on a full counter: each customer takes one, and at none the butcher comes out.")]
        public int shopParcels = 5;
        [Tooltip("Most people in one queue.")]
        public int shopQueue = 3;
        [Tooltip("Seconds a customer stands at the counter.")]
        public float shopServeSeconds = 2f;
        [Tooltip("How fast people walk, in pixels a second.")]
        public float shopperSpeed = 46f;
        [Tooltip("Seconds between the sign turning to SOLD OUT and the butcher stepping out.")]
        public float shopStepOutSeconds = 2f;
        [Tooltip("At least this many seconds between two butchers stepping out.")]
        public float shopGapSeconds = 7f;
        [Tooltip("A butcher who can't see her for this long (she hides) goes back in.")]
        public float shopLoseSeconds = 3f;
        [Tooltip("How fast he walks back, in pixels a second.")]
        public float shopGoHomeSpeed = 70f;
        [Tooltip("Seconds a shop stays shut after its butcher came back, until the farm's van has brought more.")]
        public float shopDeliverySeconds = 18f;

        [Header("The Town: the green shop")]
        [Tooltip("The owner looks out for so many seconds, then not for as long.")]
        public float greenLookSeconds = 2.5f;
        [Tooltip("How far from the door they see her.")]
        public float greenSeeRange = 120f;
        [Tooltip("Seconds the door stands open for her.")]
        public float greenOpenSeconds = 6f;
        [Tooltip("Seconds before it can open again.")]
        public float greenRestSeconds = 45f;
        [Tooltip("How near the door she must come to go in.")]
        public float greenDoorReach = 20f;
        [Tooltip("Plant foods inside: she can take each once.")]
        public int greenFoods = 10;
        [Tooltip("Life each of them gives.")]
        public float greenFoodLife = 1f;
        [Tooltip("How much each fills her.")]
        public float greenFoodHunger = 4f;
        [Tooltip("Seconds she can stay inside.")]
        public float greenRoomSeconds = 12f;

        [Header("The Town: changing minds")]
        [Tooltip("How close to people in a butcher's queue her Oink changes their mind.")]
        public float mindReach = 96f;
        [Tooltip("Seconds they look at her before they walk over to the green shop.")]
        public float mindListenSeconds = 0.9f;
        [Tooltip("How much happier each one makes her.")]
        public float mindHappy = 8f;
        [Tooltip("After every so many of them the green shop's owner looks out for her at once.")]
        public int mindsForDoor = 3;

        [Header("The Town: posters (off for now: the counters do their job)")]
        [Tooltip("How far a butcher sees her down a street (no wall between) to put the posters up.")]
        public float butcherSightRange = 170f;
        [Tooltip("How long the posters stay up.")]
        public float postersSeconds = 10f;
        [Tooltip("How much faster hunters are while the posters are up.")]
        public float postersSpeed = 1.35f;
        [Tooltip("Seconds after the posters come down before they can go up again.")]
        public float postersRest = 6f;

        [Header("The Forest: the river, the tree stands and the deer")]
        [Tooltip("Her speed wading in the river (1 is normal). The log crosses it at full speed.")]
        public float waterSpeed = 0.5f;
        [Tooltip("Hunters' speed in the river (1 is normal).")]
        public float hunterWaterSpeed = 0.45f;
        [Tooltip("How much of the day dawn and dusk each last, when hunters sit in the tree stands (0 to 1).")]
        public float huntShare = 0.2f;
        [Tooltip("How many stands have a hunter in them at dawn and at dusk (more in a busy season).")]
        public int huntersInStands = 2;
        [Tooltip("How far a hunter in a stand sees, in pixels.")]
        public float standRange = 175f;
        [Tooltip("Half the width of his view, in degrees.")]
        public float standAngle = 32f;
        [Tooltip("Seconds she must stay in his sight before he shoots: the red line fills meanwhile.")]
        public float standAimSeconds = 1.6f;
        [Tooltip("Seconds after a shot before he can aim again.")]
        public float standReload = 4f;
        [Tooltip("Seconds a hunter in a stand looks one way before he turns to look the other way.")]
        public float standTurnSeconds = 2.5f;
        [Tooltip("Seconds an Oink within reach spoils the aim of a hunter in his stand.")]
        public float standStartleSeconds = 4f;
        [Tooltip("When no hunter has seen her for this long, the nearest climbs down and comes looking on foot. 0: they never do.")]
        public float standSearchSeconds = 3f;
        [Tooltip("How fast he walks on foot, in pixels a second.")]
        public float trackerSpeed = 46f;
        [Tooltip("How far he sees on foot, all round.")]
        public float trackerRange = 120f;
        [Tooltip("This close he finds her even in the ferns.")]
        public float trackerFindRange = 28f;
        [Tooltip("Seconds between his looks at her tracks: he walks to where she was then.")]
        public float trackerTrackSeconds = 2.5f;
        [Tooltip("Seconds after an Oink has sent one home before another climbs down.")]
        public float trackerRestSeconds = 8f;
        [Tooltip("Seconds for the corn under a stand to be put out again after she eats it.")]
        public float baitSeconds = 8f;
        [Tooltip("Deer this close to a hunter in his stand bolt away.")]
        public float deerAlertRange = 150f;
        [Tooltip("How fast a bolting deer runs, in pixels a second.")]
        public float deerRunSpeed = 140f;
        [Tooltip("The usual share of a day that is dusk and night.")]
        public float nightShare = 0.28f;
        [Tooltip("The usual darkness of the night, 0 to 1.")]
        public float nightDarkness = 0.38f;

        [Header("The light over the field: every colour is multiplied by it. White changes nothing; above 1 is brighter.")]
        [ColorUsage(false, true)] public Color springLight = new Color(1.02f, 1f, 1f);
        [ColorUsage(false, true)] public Color summerLight = new Color(1.08f, 1.03f, 0.9f);
        [ColorUsage(false, true)] public Color autumnLight = new Color(1.1f, 0.97f, 0.82f);
        [ColorUsage(false, true)] public Color winterLight = new Color(0.96f, 1f, 1.07f);
        [Tooltip("While the sun is low, at dawn and dusk.")]
        [ColorUsage(false, true)] public Color lowSunLight = new Color(1.2f, 0.9f, 0.66f);
        [Tooltip("While she nurses in the crate.")]
        [ColorUsage(false, true)] public Color crateLight = new Color(0.8f, 0.84f, 0.95f);
        [Tooltip("Deep in the night: under the trees, in the open moonlight, close to her, and by a lamp.")]
        [ColorUsage(false, true)] public Color nightShadeLight = new Color(0.11f, 0.17f, 0.52f);
        [ColorUsage(false, true)] public Color moonLight = new Color(0.15f, 0.29f, 1.05f);
        [ColorUsage(false, true)] public Color moonPool = new Color(0.66f, 0.76f, 1.15f);
        [ColorUsage(false, true)] public Color lampLight = new Color(1.22f, 0.98f, 0.66f);
        [Tooltip("How far the light round her reaches at night, in field pixels.")]
        public float moonPoolRadius = 108f;

        public Color LightOf(Season season) => season == Season.Summer ? summerLight : season == Season.Autumn ? autumnLight : season == Season.Winter ? winterLight : springLight;

        [Header("Hunters")]
        public float hunterRadius = 14f;
        public float butcherMinAge = 0.5f;
        public float firstButcherDelay = 3f;
        public float farmerMinAge = 1f;
        public float farmerMaxAge = 5f;
        public float blastRange = 145f;
        [Tooltip("Each pig freed in this life makes the hunters this much faster (and quicker to aim) for the rest of it: 0.06 is 6%.")]
        public float alertSpeedPerPig = 0.06f;
        [Tooltip("And makes them come back this much sooner.")]
        public float alertRatePerPig = 0.08f;
        [Tooltip("Pigs freed after this many make no more difference, so helping never becomes hopeless.")]
        public int alertMostPigs = 6;

        [Header("Taken babies")]
        public float babySeconds = 90f;
        public float babyLifeLoss = 15f;
        public float babyHappyLoss = 10f;

        [Header("Farrowing crate")]
        [Tooltip("Seconds the sow is locked in and the Oink Blast is locked, while the piglet nurses (4 of 24 weeks of the 90s).")]
        public float farrowSeconds = 15f;
        [Tooltip("How slowly the rest of the world runs while she is locked in (1 is normal).")]
        public float crateTimeScale = 0.4f;
        [Tooltip("How fast she grows hungry while locked in (1 is normal). Hunger takes no life in there.")]
        [Range(0f, 1f)] public float crateHunger = 0.2f;
        [Tooltip("How close to the fence the crate may close, so it fits on the field.")]
        public float crateMargin = 70f;
        public float minMaxLife = 30f;
        public float minMaxHappy = 20f;

        [Header("Mud and hay")]
        [Tooltip("Centres of the mud wallows, in field pixels (y down).")]
        public Vector2[] mudSpots = { new Vector2(120f, 350f), new Vector2(370f, 140f) };
        public float mudRadius = 36f;
        [Tooltip("Happiness gained per second while standing in mud.")]
        public float mudHappyPerSecond = 10f;
        [Tooltip("Her speed in mud (1 is normal).")]
        public float mudSpeed = 0.6f;
        [Tooltip("How long a hay pile hides her when a butcher arrives, while the wind takes it.")]
        public float haySeconds = 5f;
        [Tooltip("How much longer the last of the hay lies there, too thin to hide in, until it has all blown away.")]
        public float hayThinSeconds = 3f;
        public float hayRadius = 32f;
        [Tooltip("How fast hunters back away from a pig hidden in the hay (px/s).")]
        public float hideLeaveSpeed = 24f;

        [Header("Friends and the super Oink")]
        [Tooltip("How long the super Oink lasts after meeting a freed pig.")]
        public float superSeconds = 15f;
        [Tooltip("How much further the super Oink reaches (1 is normal).")]
        public float superRange = 2f;
        [Tooltip("Seconds before the super Oink can be used again.")]
        public float superCooldown = 0.6f;
        public float friendSpeed = 26f;
        public float friendMeetRadius = 30f;
        [Tooltip("A new friend cannot be met for this long, so she does not trigger it the moment she appears.")]
        public float friendGraceSeconds = 1.2f;

        [Header("Quest cues: how a visitor shows what to do")]
        [Tooltip("Seconds after a visitor arrives before their wait starts: the world slows and their task is shown.")]
        public float questIntroSeconds = 1.5f;
        [Tooltip("How fast the world runs during that arrival moment (1 is normal).")]
        public float questIntroTimeScale = 0.35f;
        [Tooltip("A visitor who asks her to dodge hunters waits for that long plus these spare seconds.")]
        public float surviveSpareSeconds = 10f;
        [Tooltip("A visitor whose task is a little game (lead the camera, Oink on cue, fetch the papers) waits this long.")]
        public float questGameSeconds = 25f;
        [Tooltip("How many crates to film, pictures to make or papers to fetch.")]
        public int questGameCount = 3;
        [Tooltip("The Farm's visitors with a game (photographer, chef, teacher) wait this long.")]
        public float farmGameSeconds = 38f;
        [Tooltip("The photographer's frame: half its side, how fast it wanders and glides to its next spot (px/s), and how long she poses in it.")]
        public float frameHalf = 40f;
        public float frameSpeed = 44f;
        public float frameGlideSpeed = 230f;
        public float poseSeconds = 1.6f;
        [Tooltip("The chef's vegetables: how near she must come to take one.")]
        public float recipeReach = 22f;
        [Tooltip("The teacher's buckets: the space between them, how near she must be to watch, and to choose one.")]
        public float bucketGap = 58f;
        public float bucketWatch = 150f;
        public float bucketReach = 25f;
        [Tooltip("Seconds the apple is shown, one swap takes (each round this much quicker), she stands at a bucket to choose it, and it stays lifted.")]
        public float bucketShowSeconds = 1.2f;
        public float bucketSwapSeconds = 0.62f;
        public float bucketFaster = 0.85f;
        public float bucketSureSeconds = 0.45f;
        public float bucketRevealSeconds = 0.9f;
        [Tooltip("Swaps in the first round (one more in each round after), and how much Food an apple she finds gives.")]
        public int bucketSwaps = 3;
        public float bucketFood = 6f;
        [Tooltip("The Forest's visitors with a game (sanctuary founder, environmental lawyer, scientist, author) wait this long.")]
        public float forestGameSeconds = 45f;
        [Tooltip("The lost piglet: how far from the founder she is (least, most, as she would walk), how near the sow must come to find her, and how far ahead she can go before the piglet stops.")]
        public Vector2 pigletWay = new Vector2(340f, 620f);
        public float pigletReach = 36f;
        public float pigletCall = 105f;
        [Tooltip("How fast she trots (px/s; the sow walks 115), and how fast and how long once an Oink has given her courage.")]
        public float pigletSpeed = 70f;
        public float pigletBraveSpeed = 120f;
        public float pigletBraveSeconds = 4f;
        [Tooltip("The murky water in the river: how fast it drifts (px/s), how near she must be, and how long a bottle takes to fill.")]
        public float murkSpeed = 30f;
        public float sampleReach = 30f;
        public float sampleSeconds = 1f;
        [Tooltip("The scientist's stones: the least space between two, how near she steps on one, and how near she must be to watch.")]
        public float stoneGap = 50f;
        public float stoneReach = 18f;
        public float stoneWatch = 140f;
        [Tooltip("How many lights the first pattern has (one more each round), how long one is lit and the dark between, and how long she stands on a stone to choose it.")]
        public int lightsFirst = 2;
        public float lightOnSeconds = 0.6f;
        public float lightOffSeconds = 0.22f;
        public float stoneSureSeconds = 0.35f;
        [Tooltip("The author's heart: how big it may be from its middle, how many dots, how near she must walk, and how long the whole one shows.")]
        public float heartSize = 84f;
        public int heartDots = 28;
        public float drawReach = 19f;
        public float heartSeconds = 1.1f;
        [Tooltip("The Town's visitors with a game wait this long.")]
        public float townGameSeconds = 35f;
        [Tooltip("The tech founder's robot (px/s; she walks 115).")]
        public float robotSpeed = 98f;
        [Tooltip("The lawyer's files: how near she must come to find one, and from how far she smells it.")]
        public float sniffReach = 28f;
        public float scentRange = 420f;
        [Tooltip("This near, a corner of the file peeks out and wiggles.")]
        public float filePeek = 72f;
        [Tooltip("The ballot organizer: how many votes, how near a person she must come, and how long it takes to win them over (one at a time).")]
        public int votesNeeded = 5;
        public float voteReach = 34f;
        public float voteSeconds = 1f;
        [Tooltip("The exec: how fast they walk, and how long they stand in front of a shop.")]
        public float walkAlongSpeed = 58f;
        public float thinkSeconds = 1.3f;
        [Tooltip("The politician's posters: how near, and how long she pulls at one.")]
        public float posterReach = 28f;
        public float posterSeconds = 0.8f;
        [Tooltip("The hesitating butcher: from how far he notices her, how near she must get, and her share of her pace on tiptoe.")]
        public float creepRange = 150f;
        public float creepReach = 40f;
        public float creepPace = 0.32f;
        [Tooltip("Seconds his eyes are shut (least, most), flutter, and are open; the moment she has to let go; how far he backs off when he sees her move.")]
        public Vector2 eyesShutSeconds = new Vector2(1.2f, 2.1f);
        public float eyesFlutterSeconds = 0.55f;
        public float eyesOpenSeconds = 1.5f;
        public float freezeGrace = 0.3f;
        public float creepBack = 45f;
        [Tooltip("Tag: how long the child plays before they must go home. No hunter comes meanwhile.")]
        public float tagSeconds = 30f;
        [Tooltip("Tag: how near she must be to catch the child (px), and how near makes them run.")]
        public float tagReach = 30f;
        public float tagShyRange = 130f;
        [Tooltip("Tag: how fast the child runs (she runs 115 px/s), how much slower each second she chases, and the slowest they get (1 is full speed).")]
        public float tagSpeed = 92f;
        public float tagTiring = 0.06f;
        public float tagTiredest = 0.55f;
        [Tooltip("Tag: once caught, the child laughs this long, then dashes off this fast for this long.")]
        public float tagPauseSeconds = 0.8f;
        public float tagDashSpeed = 200f;
        public float tagDashSeconds = 0.9f;
        [Tooltip("Tag: an Oink near the child makes them stop and giggle this long.")]
        public float tagGiggleSeconds = 1.4f;
        [Tooltip("Lead the camera: how near a crate it must be (px), and how long it films each one.")]
        public float filmReach = 62f;
        public float filmSeconds = 1.2f;
        [Tooltip("Oink on cue: seconds for the ring to close, how long it is gold, and the rest before the next ring.")]
        public float cueCloseSeconds = 1.5f;
        public float cueWindow = 0.55f;
        public float cueRestSeconds = 0.5f;
        [Tooltip("In a visitor's last seconds their ring turns red.")]
        public float questWarnSeconds = 5f;
        [Tooltip("An arrow beside the sow points to the visitor when they are further than this (px).")]
        public float pointerDistance = 140f;

        [Header("News")]
        [Tooltip("A tip (such as crossing the river on the log) is shown only this many times, over all her lives.")]
        public int tipTimes = 3;

        [Header("The Freedom Moment: when a pig is freed")]
        [Tooltip("Seconds of the deed: the world stops, the visitor's tool flashes and they say their line.")]
        public float momentDeedSeconds = 2f;
        [Tooltip("Seconds of the release: her crate opens and she steps out, before her rescue fills the screen.")]
        public float momentReleaseSeconds = 1.4f;
        [Tooltip("Seconds the hunters hold back afterwards, so watching never costs her.")]
        public float momentCalmSeconds = 3f;

        [Header("Seasons")]
        [Tooltip("Days in each season (a day is Day Length seconds).")]
        public float seasonDays = 2f;
        public SeasonSettings spring = new SeasonSettings { foodPlenty = 1f, hungerDrain = 1f, hunterSpeed = 1f, hunterRate = 1f };
        public SeasonSettings summer = new SeasonSettings { foodPlenty = 1f, hungerDrain = 1.15f, hunterSpeed = 1f, hunterRate = 1.2f };
        public SeasonSettings autumn = new SeasonSettings { foodPlenty = 1.5f, hungerDrain = 1f, hunterSpeed = 1f, hunterRate = 1f };
        public SeasonSettings winter = new SeasonSettings { foodPlenty = 0.5f, hungerDrain = 1.25f, hunterSpeed = 0.85f, hunterRate = 0.75f };

        public SeasonSettings For(Season season) =>
            season == Season.Summer ? summer : season == Season.Autumn ? autumn : season == Season.Winter ? winter : spring;

        [Header("Difficulty")]
        public DifficultySettings easy = new DifficultySettings
            { foodInit = 7, speedMultiplier = 0.5f, chaseMost = 0.7f, blastCooldown = 8, respawn = 20, damage = 8, maxFarmers = 1, raidChance = 0.12f };
        public DifficultySettings medium = new DifficultySettings
            { foodInit = 5, speedMultiplier = 0.5f, chaseMost = 0.8f, blastCooldown = 15, respawn = 12, damage = 15, maxFarmers = 2, raidChance = 0.25f };
        public DifficultySettings hard = new DifficultySettings
            { foodInit = 4, speedMultiplier = 0.5f, chaseMost = 0.9f, blastCooldown = 22, respawn = 7, damage = 22, maxFarmers = 3, raidChance = 0.45f };

        public DifficultySettings For(Difficulty level) =>
            level == Difficulty.Easy ? easy : level == Difficulty.Hard ? hard : medium;
    }
}
