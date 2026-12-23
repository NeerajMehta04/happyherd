using System;
using UnityEngine;

namespace HappyHerd
{
    public enum Season { Spring, Summer, Autumn, Winter }

    /// <summary>
    /// The four seasons turn every <c>seasonDays</c> days. Each one changes how much food grows,
    /// how fast hunger bites and how dangerous the hunters are (see the numbers in GameConfig).
    /// </summary>
    public partial class HerdSim
    {
        public Season Season { get; private set; }
        /// <summary>How far through the current season we are, 0 to 1.</summary>
        public float SeasonProgress { get; private set; }
        public GameConfig.SeasonSettings SeasonRules => config.For(Season);
        public event Action<Season> SeasonChanged;

        /// <summary>Food the field is topped back up to when she eats: plentiful in autumn, scarce in winter.</summary>
        public int MinFood => Mathf.Max(2, Mathf.RoundToInt(config.minFood * SeasonRules.foodPlenty));

        public static string SeasonName(Season season) => season.ToString();

        public static string Welcome(Season season)
        {
            switch (season)
            {
                case Season.Summer: return "Summer! She gets hungrier, and hunters come more often.";
                case Season.Autumn: return "Autumn harvest! Lots of food on the field.";
                case Season.Winter: return "Winter. Food is scarce, but snow slows the hunters.";
                default: return "Spring! The farm wakes up.";
            }
        }

        void UpdateSeason()
        {
            float t = ((Day - 1) + DayTime / config.dayLength) / Mathf.Max(0.01f, config.seasonDays);
            float whole = Mathf.Floor(t);
            SeasonProgress = t - whole;
            var now = (Season)(((int)whole + (int)FirstSeason) % 4);
            if (now == Season) return;
            Season = now;
            ClearRocks();
            SeasonChanged?.Invoke(now);
            Message?.Invoke(Welcome(now), 4f);
        }
    }
}
