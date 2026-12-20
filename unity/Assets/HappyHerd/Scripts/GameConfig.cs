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

        [Header("Difficulty")]
        public DifficultySettings easy = new DifficultySettings { foodInit = 7 };
        public DifficultySettings medium = new DifficultySettings { foodInit = 5 };
        public DifficultySettings hard = new DifficultySettings { foodInit = 4 };

        public DifficultySettings Current =>
            difficulty == Difficulty.Easy ? easy : difficulty == Difficulty.Hard ? hard : medium;
    }
}
