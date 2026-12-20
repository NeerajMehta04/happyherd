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

        public Difficulty difficulty = Difficulty.Medium;

        [Header("Field")]
        public float fieldSize = 480f;
        public float fenceMargin = 44f;

        [Header("Pig")]
        public Vector2 playerStart = new Vector2(240f, 240f);
        public float playerSpeed = 115f;
        public float playerRadius = 15f;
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
