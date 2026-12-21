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
        public float playerRadius = 15f;
        [Tooltip("How close the middle of a pig or hunter may come to a wall. Small enough to fit a one-square gap.")]
        public float bodyRadius = 10f;
        public float touchDeadZone = 12f;

        [Header("Food")]
        public float foodRadius = 9f;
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
        [Tooltip("The places of one life, youngest first. She moves on when she reaches a place's start age.")]
        public PlaceSettings[] places = DefaultPlaces();
        [Tooltip("How many visitors each place gets in one life.")]
        public int questsPerPlace = 2;

        public static PlaceSettings[] DefaultPlaces() => new[]
        {
            new PlaceSettings("Shed", 0f) { map = ShedMap }, new PlaceSettings("Farm", 4f),
            new PlaceSettings("Town", 8f), new PlaceSettings("Forest", 14f),
        };

        /// <summary>A first Shed: rows of pens and crates, until it gets its own design (milestone 4).</summary>
        public const string ShedMap =
            "....................\n" +
            "....................\n" +
            "....................\n" +
            "...#...#...#........\n" +
            "...#...#...#........\n" +
            "...#...#...#........\n" +
            "....................\n" +
            "....................\n" +
            "....CCC......CCC....\n" +
            "....................\n" +
            "....................\n" +
            "....CCC......CCC....\n" +
            "....................\n" +
            "....................\n" +
            "........#...#...#...\n" +
            "........#...#...#...\n" +
            "........#...#...#...\n" +
            "....................\n" +
            "....................\n" +
            "....................";

        static readonly PlaceSettings OpenField = new PlaceSettings("Farm", 0f);

        public int PlaceCount => places != null && places.Length > 0 ? places.Length : 1;

        public PlaceSettings Place(int index) =>
            places != null && places.Length > 0 ? places[Mathf.Clamp(index, 0, places.Length - 1)] : OpenField;

        /// <summary>The place she is in at this age: the last one whose start age she has reached.</summary>
        public int PlaceIndexAt(float age)
        {
            int found = 0;
            if (places == null) return found;
            for (int i = 0; i < places.Length; i++)
                if (age >= places[i].startAge) found = i;
            return found;
        }

        /// <summary>The age she leaves this place: the next one's start, or the end of her life.</summary>
        public float EndAge(int index) => index + 1 < PlaceCount ? Place(index + 1).startAge : lifespanYears;

        [Header("Hunters")]
        public float hunterRadius = 14f;
        public float butcherMinAge = 0.25f;
        public float firstButcherDelay = 3f;
        public float farmerMinAge = 0.25f;
        public float farmerMaxAge = 5f;
        public float blastRange = 145f;

        [Header("Taken babies")]
        public float babySeconds = 90f;
        public float babyLifeLoss = 15f;
        public float babyHappyLoss = 10f;

        [Header("Farrowing crate")]
        [Tooltip("Seconds the sow is locked in and the Oink Blast is locked, while the piglet nurses (4 of 24 weeks of the 90s).")]
        public float farrowSeconds = 15f;
        [Tooltip("How slowly the rest of the world runs while she is locked in (1 is normal).")]
        public float crateTimeScale = 0.4f;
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
        [Tooltip("How long a hay pile stays when a butcher arrives.")]
        public float haySeconds = 5f;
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
            { foodInit = 7, speedMultiplier = 0.5f, blastCooldown = 8, respawn = 20, damage = 8, maxFarmers = 1, raidChance = 0.12f };
        public DifficultySettings medium = new DifficultySettings
            { foodInit = 5, speedMultiplier = 0.5f, blastCooldown = 15, respawn = 12, damage = 15, maxFarmers = 2, raidChance = 0.25f };
        public DifficultySettings hard = new DifficultySettings
            { foodInit = 4, speedMultiplier = 0.5f, blastCooldown = 22, respawn = 7, damage = 22, maxFarmers = 3, raidChance = 0.45f };

        public DifficultySettings For(Difficulty level) =>
            level == Difficulty.Easy ? easy : level == Difficulty.Hard ? hard : medium;
    }
}
