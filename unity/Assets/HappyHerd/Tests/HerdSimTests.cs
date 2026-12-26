using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class HerdSimTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = TestWorld.OpenField();
            sim = new HerdSim(config, new System.Random(1)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void MovesAtWebSpeed()
        {
            sim.Step(1f, Vector2.right);
            Assert.AreEqual(355f, sim.PlayerPosition.x, 0.001f);
            Assert.AreEqual(240f, sim.PlayerPosition.y, 0.001f);
        }

        [Test]
        public void DiagonalIsScaled()
        {
            sim.Step(1f, new Vector2(1, 1));
            Assert.AreEqual(240f + 115f * 0.707f, sim.PlayerPosition.x, 0.001f);
            Assert.AreEqual(240f + 115f * 0.707f, sim.PlayerPosition.y, 0.001f);
        }

        [Test]
        public void StaysInsideFence()
        {
            sim.Step(100f, new Vector2(-1, 1));
            Assert.AreEqual(new Vector2(44f, 436f), sim.PlayerPosition);
        }

        [Test]
        public void StartsWithFoodForDifficulty()
        {
            sim.Start();
            Assert.AreEqual(5, sim.Foods.Count);
            foreach (var food in sim.Foods)
            {
                Assert.That(food.position.x, Is.InRange(52f, 428f));
                Assert.That(food.position.y, Is.InRange(52f, 428f));
            }
        }

        [Test]
        public void EatsOnlyWithinReach()
        {
            sim.AddFood(new Food { position = new Vector2(240 + 24, 240) });
            sim.Step(0f, Vector2.zero);
            Assert.AreEqual(0, sim.Fed);

            sim.PlayerPosition = new Vector2(241, 240);
            sim.Step(0f, Vector2.zero);
            Assert.AreEqual(1, sim.Fed);
        }

        [Test]
        public void ReplacesFoodBelowMinimum()
        {
            for (int i = 0; i < 4; i++) sim.AddFood(new Food { position = new Vector2(60 + i * 40, 60) });
            sim.PlayerPosition = new Vector2(60, 60);
            sim.Step(0f, Vector2.zero);
            Assert.AreEqual(1, sim.Fed);
            Assert.AreEqual(4, sim.Foods.Count);
        }

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, Vector2.zero);
        }

        [Test]
        public void HungerDrainsAndAgeAdvances()
        {
            Run(10f);
            Assert.AreEqual(65f, sim.Hunger, 0.05f);
            Assert.AreEqual(10f / 30f, sim.Age, 0.01f);
            Assert.AreEqual(100f, sim.Life);
        }

        [Test]
        public void HappinessFallsWhenHungry()
        {
            Run(20f);   // hunger 30: below the threshold for the last ~5.7s
            Assert.Less(sim.Happy, 100f);
        }

        [Test]
        public void EatingRestoresHunger()
        {
            Run(20f);
            sim.AddFood(new Food { position = sim.PlayerPosition });
            sim.Step(0f, Vector2.zero);
            Assert.AreEqual(62f, sim.Hunger, 0.05f);
        }

        [Test]
        public void NewDayStartsAndAddsFood()
        {
            Run(30.2f);
            Assert.AreEqual(2, sim.Day);
            Assert.AreEqual(2, sim.Foods.Count);
        }

        [Test]
        public void StarvationEndsTheLife()
        {
            Run(60f);   // empty after ~28.6s, then 25s of damage
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            float age = sim.Age;
            Run(5f);
            Assert.AreEqual(age, sim.Age);
        }

        [Test]
        public void HoweverLongSheLivesAgeAloneTakesHerNowhere()
        {
            config.hungerDrain = 0f;
            Run(601f);
            Assert.AreEqual(Phase.Playing, sim.Phase);
            Assert.That(sim.Age, Is.InRange(10f, config.lifespanYears - 0.1f));
        }

        [TestCase(0.25f, "3 mo")]
        [TestCase(2f, "Year 2")]
        [TestCase(2.5f, "Year 2, 6mo")]
        [TestCase(2.99f, "Year 3")]
        public void FormatsAge(float age, string label) => Assert.AreEqual(label, HerdSim.AgeLabel(age));

        [Test]
        public void WorldSpaceFlipsY()
        {
            Assert.AreEqual(new Vector3(-5f, 5f, 0f), HappyHerdGame.ToWorld(Vector2.zero, 480f));
            Assert.AreEqual(new Vector3(5f, -5f, 0f), HappyHerdGame.ToWorld(new Vector2(480, 480), 480f));
        }
    }
}
