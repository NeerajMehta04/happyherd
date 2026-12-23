using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Saves what carries over between lives, like persistence.js.</summary>
    public static class ProgressStore
    {
        public const string DefaultKey = "hh_progress";

        /// <summary>The pigs' first names, and the ones they have now: a save remembers its freed pigs by name.</summary>
        static readonly Dictionary<string, string> NewNames = new Dictionary<string, string>
        {
            ["Oink"] = "Nina",
            ["Milo"] = "Jane",
            ["Clover"] = "Dolly",
            ["River"] = "Ruby",
            ["Pip"] = "Tina",
            ["Cedar"] = "Clara",
            ["Willow"] = "Lola",
            ["Sage"] = "Sara",
            ["Fern"] = "Grace",
            ["Ash"] = "Asha",
            ["Bramble"] = "Zoe",
            ["Bruno"] = "Eva",
            ["Acorn"] = "Amy",
            ["Storm"] = "Kate",
            ["Nova"] = "Lucy",
        };

        /// <summary>A save from before the pigs were renamed keeps every pig it freed.</summary>
        static Progress Renamed(Progress progress)
        {
            foreach (var pig in progress.freedPigs)
                if (pig.name != null && NewNames.TryGetValue(pig.name, out var name)) pig.name = name;
            return progress;
        }

        public static Progress Load(string key = DefaultKey)
        {
            var json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json)) return new Progress();
            try
            {
                return Renamed(JsonUtility.FromJson<Progress>(json) ?? new Progress());
            }
            catch (System.ArgumentException)
            {
                Debug.LogWarning("Happy Herd: saved progress was unreadable, starting fresh.");
                return new Progress();
            }
        }

        public static void Save(Progress progress, string key = DefaultKey)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        public static void Clear(string key = DefaultKey)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
