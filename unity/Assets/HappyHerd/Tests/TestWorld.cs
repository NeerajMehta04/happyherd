using UnityEngine;

namespace HappyHerd.Tests
{
    static class TestWorld
    {
        /// <summary>
        /// The farm's rules on an open field for her whole life, for tests about something other than the
        /// places (every life now starts in the dark, walled Shed).
        /// </summary>
        public static GameConfig OpenField()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.places = new[] { new PlaceSettings("Farm", 0f) };
            // No arrival moment: it has its own test in QuestTests.
            config.questIntroSeconds = 0f;
            return config;
        }
    }
}
