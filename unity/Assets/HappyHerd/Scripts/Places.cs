using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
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
        [Tooltip("Farmers, who take piglets, can come here.")]
        public bool farmers = true;
        [Tooltip("Butchers can come here.")]
        public bool butchers = true;
        [Tooltip("A hay pile appears when a butcher arrives.")]
        public bool hay = true;
        [Tooltip("The mud wallows are here.")]
        public bool mud = true;
        [Tooltip("20 rows of 20 squares, from the top: . floor, # wall, C crate, D door, F trough, H hiding spot. Empty: an open field.")]
        [TextArea(4, 22)]
        public string map = "";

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

        /// <summary>"The Farm, ages 4 to 8": shown when she arrives somewhere.</summary>
        public static string Arrival(GameConfig config, int place) =>
            $"{Upper(The(config.Place(place).name))}, ages {Years(config.Place(place).startAge)} to {Years(config.EndAge(place))}";

        /// <summary>"She reached the Town. 3 years from the Forest."</summary>
        public static string HowFar(GameConfig config, int place, float age)
        {
            if (age >= config.lifespanYears) return $"She lived to {Years(config.lifespanYears)} and reached the {End}.";
            string next = place + 1 < config.PlaceCount ? The(config.Place(place + 1).name) : The(End);
            float left = config.EndAge(place) - age;
            string distance = left < 1f ? $"Less than a year from {next}." : $"{Mathf.FloorToInt(left)} year{(Mathf.FloorToInt(left) == 1 ? "" : "s")} from {next}.";
            string where = place == 0 ? $"She never left {The(config.Place(0).name)}." : $"She reached {The(config.Place(place).name)}.";
            return where + " " + distance;
        }

        /// <summary>The pigs not yet freed where she stopped, or failing that in the next place.</summary>
        public static string StillWaiting(GameConfig config, IEnumerable<Quest> quests, Progress progress, int place)
        {
            for (int p = place; p < config.PlaceCount; p++)
            {
                var names = new List<string>();
                foreach (var quest in quests)
                    if (config.PlaceIndexAt(quest.age) == p && !progress.freedPigs.Exists(f => f.name == quest.pigName))
                        names.Add(quest.pigName);
                if (names.Count == 0) continue;
                string where = The(config.Place(p).name);
                if (names.Count == 1) return $"{names[0]} is still waiting in {where}.";
                if (names.Count == 2) return $"{names[0]} and {names[1]} are still waiting in {where}.";
                return $"{names[0]}, {names[1]} and {names.Count - 2} more are still waiting in {where}.";
            }
            return "";
        }

        /// <summary>"Shed · 2 years to the Farm": the line under her age.</summary>
        public static string Where(GameConfig config, int place, float age)
        {
            if (age >= config.lifespanYears) return End;
            string next = place + 1 < config.PlaceCount ? config.Place(place + 1).name : End;
            float left = config.EndAge(place) - age;
            int whole = Mathf.FloorToInt(left);
            string distance = left < 1f ? "under a year" : $"{whole} year{(whole == 1 ? "" : "s")}";
            return $"{config.Place(place).name} · {distance} to the {next}";
        }

        static string Years(float years) => Mathf.RoundToInt(years).ToString();
        static string Upper(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    /// <summary>Where she is on the road out, by age.</summary>
    public partial class HerdSim
    {
        /// <summary>Which place she is in, counting from 0 (the Shed).</summary>
        public int PlaceIndex { get; private set; }
        public PlaceSettings Place => config.Place(PlaceIndex);
        public int PlaceCount => config.PlaceCount;
        /// <summary>Raised when her age takes her on to the next place (not for the first one).</summary>
        public event Action<PlaceSettings> PlaceChanged;

        MapGrid[] maps;

        /// <summary>The walls of the place she is in (none on an open field).</summary>
        public MapGrid Map
        {
            get
            {
                maps ??= new MapGrid[config.PlaceCount];
                int i = Mathf.Clamp(PlaceIndex, 0, maps.Length - 1);
                return maps[i] ??= new MapGrid(config.Place(i).map, config.fieldSize);
            }
        }

        float Body => config.bodyRadius;

        void UpdatePlace()
        {
            int now = config.PlaceIndexAt(Age);
            if (now == PlaceIndex) return;
            PlaceIndex = now;
            PlayerPosition = Map.NearestOpen(PlayerPosition, Body);
            Progress.furthestPlace = Mathf.Max(Progress.furthestPlace, now);
            PlaceChanged?.Invoke(Place);
        }

        /// <summary>"Shed · 2 years to the Farm", for the line under her age.</summary>
        public string WhereLine => Journey.Where(config, PlaceIndex, Age);
        /// <summary>Years until the next place, or until the end of her life in the last one.</summary>
        public float YearsToNextPlace => config.EndAge(PlaceIndex) - Age;
    }
}
