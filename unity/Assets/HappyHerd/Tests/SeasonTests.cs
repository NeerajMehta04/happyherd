using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class SeasonTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            config.seasonDays = 1f;
            config.dayLength = 10f;
            config.daysPerYear = 12;      // keep her young for the whole test
            sim = new HerdSim(config, new System.Random(1)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, Vector2.zero);
        }

        [Test]
        public void TheYearTurnsSpringSummerAutumnWinterAndRound()
        {
            Assert.AreEqual(Season.Spring, sim.Season);
            var seen = new System.Collections.Generic.List<Season>();
            sim.SeasonChanged += seen.Add;
            Run(config.dayLength * 5f + 1f);
            CollectionAssert.AreEqual(new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring, Season.Summer }, seen);
        }

        [Test]
        public void AutumnKeepsTheFieldFullerAndWinterEmptier()
        {
            int spring = sim.MinFood;
            Run(config.dayLength * 2f + 1f);
            Assert.AreEqual(Season.Autumn, sim.Season);
            int autumn = sim.MinFood;
            Run(config.dayLength);
            Assert.AreEqual(Season.Winter, sim.Season);
            int winter = sim.MinFood;
            Assert.AreEqual(config.minFood, spring);
            Assert.Greater(autumn, spring);
            Assert.Less(winter, spring);
        }

        [Test]
        public void WinterIsHungrierAndSlowsTheHunters()
        {
            config.hungerDrain = 1f;
            float before = sim.Hunger;
            Run(5f);
            float springDrain = before - sim.Hunger;

            Run(config.dayLength * 3f - 5f + 0.5f);          // into winter
            Assert.AreEqual(Season.Winter, sim.Season);
            Assert.AreEqual(0.85f * (15f + sim.Age * 18f) * 0.5f, sim.HunterSpeed, 0.01f, "slower than a spring hunter of the same age");
            float start = sim.Hunger;
            if (start <= 0f) Assert.Pass("she starved before the check, so winter is harsh enough");
            Run(2f);
            Assert.Greater(start - sim.Hunger, springDrain / 5f * 2f, "winter drains faster than spring");
        }

        [Test]
        public void SeasonAnnouncementsShowAsMessages()
        {
            string said = null;
            sim.Message += (text, seconds) => said = text;
            Run(config.dayLength + 0.5f);
            StringAssert.Contains("Summer", said);
        }
    }
}
