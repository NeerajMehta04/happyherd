using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class HunterTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = TestWorld.OpenField();
            config.hungerDrain = 0f;
            sim = new HerdSim(config, new System.Random(1)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, Vector2.zero);
        }

        Vector2 Beside(float distance) => sim.PlayerPosition + new Vector2(distance, 0);

        [Test]
        public void ButcherStrikesThenBacksOff()
        {
            var butcher = sim.AddButcher(Beside(20));
            Run(0.1f);
            Assert.AreEqual(85f, sim.Life);
            float x = butcher.position.x;
            Run(2f);
            Assert.AreEqual(85f, sim.Life);
            Assert.Greater(butcher.position.x, x);
        }

        [Test]
        public void EnoughStrikesEndTheLife()
        {
            sim.Difficulty = Difficulty.Hard;
            sim.AddButcher(Beside(0));
            Run(40f);
            Assert.AreEqual(Phase.GameOver, sim.Phase);
        }

        [Test]
        public void FarmerTakesABabyAndLeaves()
        {
            sim.AddFarmer(Beside(20));
            Run(0.1f);
            Assert.AreEqual(1, sim.TakenBabies.Count);
            Assert.AreEqual(HunterState.Grabbing, sim.Farmers[0].state);
            Run(10f);
            Assert.AreEqual(0, sim.Farmers.Count);
            Assert.AreEqual(1, sim.BabiesTaken);
        }

        [Test]
        public void LostBabyLowersMaximumsForGood()
        {
            sim.AddFarmer(Beside(20));
            Run(91f);
            Assert.AreEqual(0, sim.TakenBabies.Count);
            Assert.AreEqual(85f, sim.MaxLife);
            Assert.AreEqual(90f, sim.MaxHappy);
            Assert.AreEqual(85f, sim.Life);
        }

        [Test]
        public void BlastScaresOnlyHuntersInRange()
        {
            var near = sim.AddButcher(Beside(100));
            var far = sim.AddFarmer(Beside(150));
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(HunterState.Fleeing, near.state);
            Assert.AreEqual(HunterState.Chasing, far.state);
            Assert.IsFalse(sim.Blast(), "still recharging");
            Assert.AreEqual(sim.BlastRecharge, sim.BlastCooldown, 0.001f);
            far.state = HunterState.Fleeing;    // keep her out of the way: a grab would lock the crate
            Run(15.1f);
            Assert.IsTrue(sim.Blast());
        }

        [Test]
        public void FarmersTakeNoBabiesAfterBreedingAge()
        {
            config.farmerMaxAge = 0f;
            var farmer = sim.AddFarmer(Beside(20));
            Run(0.1f);
            Assert.AreEqual(HunterState.Fleeing, farmer.state);
            sim.HuntersEnabled = true;
            Run(120f);
            Assert.AreEqual(0, sim.Farmers.Count);
            Assert.AreEqual(0, sim.BabiesTaken);
        }

        [Test]
        public void HuntersArriveOverTime()
        {
            sim.HuntersEnabled = true;
            Run(29f);
            Assert.AreEqual(0, sim.Farmers.Count + sim.Butchers.Count, "her first half minute is quiet");
            Run(8f);
            Assert.Greater(sim.Farmers.Count + sim.BabiesTaken, 0);
        }
    }
}
