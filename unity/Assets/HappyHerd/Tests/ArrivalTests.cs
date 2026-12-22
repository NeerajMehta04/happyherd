using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Moving on: a fresh start in each place, with her needs, age and friends kept.</summary>
    public class ArrivalTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();   // the real road: Shed, Farm, Town, Forest
            config.hungerDrain = 0.05f;   // slow, so her needs are not all full when compared
            sim = new HerdSim(config, new System.Random(8)) { HuntersEnabled = false };
            sim.Start();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        float Years(float years) => years * config.dayLength * config.daysPerYear;

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, Vector2.zero);
        }

        /// <summary>Runs until she reaches the given place (the Shed's door gives way by itself).</summary>
        void RunTo(int place)
        {
            for (int i = 0; i < 20 * 60 * 20 && sim.PlaceIndex < place; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(place, sim.PlaceIndex);
        }

        [Test]
        public void HerNeedsAndAgeCarryOver()
        {
            float hunger = -1f, life = -1f, happy = -1f, age = -1f;
            float hungerAfter = -1f, lifeAfter = -1f, happyAfter = -1f, ageAfter = -1f;
            sim.PlaceChanged += _ => { hungerAfter = sim.Hunger; lifeAfter = sim.Life; happyAfter = sim.Happy; ageAfter = sim.Age; };
            for (int i = 0; i < 20 * 60 * 20 && sim.PlaceIndex < 1; i++)
            {
                hunger = sim.Hunger; life = sim.Life; happy = sim.Happy; age = sim.Age;
                sim.Step(0.05f, Vector2.zero);
            }
            Assert.Less(hunger, 100f, "hunger had gone down before she moved on");
            Assert.AreEqual(hunger, hungerAfter, 0.001f);
            Assert.AreEqual(life, lifeAfter, 0.001f);
            Assert.AreEqual(happy, happyAfter, 0.001f);
            Assert.AreEqual(age, ageAfter, 0.01f);
        }

        [Test]
        public void TheHuntersStayBehind()
        {
            RunTo(1);
            Run(Years(7.9f - sim.Age));
            sim.AddButcher(sim.PlayerPosition + new Vector2(150f, 0f));
            sim.AddFarmer(sim.PlayerPosition + new Vector2(-150f, 0f));
            int huntersOnArrival = -1;
            sim.PlaceChanged += _ => huntersOnArrival = sim.Butchers.Count + sim.Farmers.Count;
            sim.HuntersEnabled = true;
            RunTo(2);
            Assert.AreEqual(0, huntersOnArrival);
        }

        [Test]
        public void NoOneNewTurnsUpForAMoment()
        {
            RunTo(1);
            Run(Years(7.95f - sim.Age));
            sim.HuntersEnabled = true;
            RunTo(2);
            Run(config.arrivalCalmSeconds - 0.5f);
            Assert.AreEqual(0, sim.Butchers.Count + sim.Farmers.Count);
        }

        [Test]
        public void TheFoodIsTheNewPlacesOwn()
        {
            int cleared = 0, foodOnArrival = -1;
            sim.FoodCleared += () => cleared++;
            sim.PlaceChanged += _ => foodOnArrival = sim.Foods.Count;
            RunTo(1);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(config.medium.foodInit, foodOnArrival);
            foreach (var food in sim.Foods) Assert.IsTrue(sim.Map.Fits(food.position, config.bodyRadius));
        }

        [Test]
        public void SheStartsInTheMiddleWithHerFriendsBesideHer()
        {
            config.friendMeetRadius = 0f;   // she wanders, but is not met before the move
            sim.AddFriend("Maya", Color.cyan, new Vector2(90f, 120f));
            RunTo(1);
            Assert.AreEqual(config.playerStart, sim.PlayerPosition);
            Assert.Less(Vector2.Distance(sim.Friends[0].position, sim.PlayerPosition), 80f, "her friend came along");
        }

        [Test]
        public void SheLeavesTheShedOnlyOnceOutOfTheCrate()
        {
            Run(Years(3.98f));
            sim.AddFarmer(sim.PlayerPosition);   // caught at once
            Run(0.5f);
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Run(Years(0.2f) + config.breakOutSeconds + 1f);
            Assert.AreEqual(0, sim.PlaceIndex, "still in the Shed, in the crate");
            Assert.IsFalse(sim.BreakingOut);
            Assert.AreEqual(CrateStage.Weaned, sim.CrateStage);
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(CrateStage.None, sim.CrateStage);
            Run(config.breakOutSeconds + 1f);
            Assert.AreEqual(1, sim.PlaceIndex, "then out of the Shed");
        }

        [Test]
        public void TheVeilLiftsAfterArriving()
        {
            Assert.AreEqual(0f, HappyHerdGame.VeilAlpha(-1f));
            Assert.Greater(HappyHerdGame.VeilAlpha(0f), 0.8f);
            Assert.Greater(HappyHerdGame.VeilAlpha(0.3f), HappyHerdGame.VeilAlpha(0.8f));
            Assert.AreEqual(0f, HappyHerdGame.VeilAlpha(HappyHerdGame.VeilSeconds));
        }
    }
}
