using UnityEngine;

namespace HappyHerd
{
    /// <summary>Saves what carries over between lives, like persistence.js.</summary>
    public static class ProgressStore
    {
        public const string DefaultKey = "hh_progress";

        public static Progress Load(string key = DefaultKey)
        {
            var json = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(json)) return new Progress();
            try
            {
                return JsonUtility.FromJson<Progress>(json) ?? new Progress();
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
