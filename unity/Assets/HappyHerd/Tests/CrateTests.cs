using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class CrateTests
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

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, direction);
        }

        void TakeABaby() 
        {
            sim.AddFarmer(sim.PlayerPosition + new Vector2(20, 0));
            Run(0.1f);
        }

        [Test]
        public void ABabyBeingTakenLocksTheSowInACrate()
        {
            int closed = 0;
            sim.CrateClosed += () => closed++;
            TakeABaby();
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Assert.AreEqual(1, closed);
            Assert.AreEqual(1, sim.TakenBabies.Count);
            Assert.AreEqual(config.farrowSeconds, sim.NursingLeft, 0.2f);
        }

        [Test]
        public void SheCannotMoveWhileLockedIn()
        {
            TakeABaby();
            var place = sim.PlayerPosition;
            Run(3f, Vector2.right);
            Assert.AreEqual(place, sim.PlayerPosition);
            Run(config.farrowSeconds, Vector2.right);          // still shut after weaning
            Assert.AreEqual(place, sim.PlayerPosition);
        }

        [Test]
        public void TheCrateFitsOnTheFieldEvenAtTheFence()
        {
            sim.PlayerPosition = new Vector2(config.fenceMargin, config.fenceMargin);
            TakeABaby();
            Assert.GreaterOrEqual(sim.CratePosition.x, config.crateMargin);
            Assert.GreaterOrEqual(sim.CratePosition.y, config.crateMargin);
        }

        [Test]
        public void TheOinkBlastIsLockedUntilTheBabyIsWeaned()
        {
            TakeABaby();
            Assert.IsFalse(sim.Blast());
            Assert.AreEqual(0f, sim.BlastCooldown, "a refused blast costs nothing");
            Run(config.farrowSeconds - 1f);
            Assert.IsFalse(sim.Blast());
            Run(1.5f);
            Assert.AreEqual(CrateStage.Weaned, sim.CrateStage);
        }

        [Test]
        public void TheWorldRunsSlowWhileSheNursesThenNormally()
        {
            TakeABaby();
            float age = sim.Age;
            Run(10f);
            float slow = sim.Age - age;
            Assert.AreEqual(10f * config.crateTimeScale / (config.daysPerYear * config.dayLength), slow, 0.01f);
            Run(config.farrowSeconds);                         // now weaned
            age = sim.Age;
            Run(10f);
            Assert.AreEqual(10f / (config.daysPerYear * config.dayLength), sim.Age - age, 0.02f);   // she ages a little slower as she grows
        }

        [Test]
        public void AnOinkBlastBreaksTheCrateOnceWeaned()
        {
            int broken = 0;
            sim.CrateBroken += () => broken++;
            TakeABaby();
            Run(config.farrowSeconds + 1f);
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(CrateStage.None, sim.CrateStage);
            Assert.AreEqual(1, broken);
            Assert.Greater(sim.BlastCooldown, 0f, "breaking out uses the blast");
            var place = sim.PlayerPosition;
            Run(1f, Vector2.right);
            Assert.Greater(sim.PlayerPosition.x, place.x);
        }

        [Test]
        public void TheBabyIsStillLostAtMarketAndCannotBeSaved()
        {
            TakeABaby();
            Run(config.farrowSeconds + 1f);
            sim.Blast();                                       // breaks the crate, does not free the baby
            Assert.AreEqual(1, sim.TakenBabies.Count);
            Run(90f);
            Assert.AreEqual(0, sim.TakenBabies.Count);
            Assert.AreEqual(85f, sim.MaxLife);
        }

        [Test]
        public void AnotherFarmerCannotTakeASecondBabyWhileSheIsLockedIn()
        {
            TakeABaby();
            var second = sim.AddFarmer(sim.PlayerPosition + new Vector2(20, 0));
            Run(0.5f);
            Assert.AreEqual(1, sim.BabiesTaken);
            Assert.AreEqual(HunterState.Fleeing, second.state);
        }

        [Test]
        public void SheGrowsHungrySlowlyWhileLockedIn()
        {
            TakeABaby();
            config.hungerDrain = 3.5f;
            float perSecond = config.hungerDrain * config.crateHunger;
            float before = sim.Hunger;
            Run(10f);
            Assert.AreEqual(10f * perSecond, before - sim.Hunger, 0.1f, "while the piglet nurses");
            Run(config.farrowSeconds);
            Assert.AreEqual(CrateStage.Weaned, sim.CrateStage);
            before = sim.Hunger;
            Run(10f);
            Assert.AreEqual(10f * perSecond, before - sim.Hunger, 0.1f, "and while the crate waits for her Oink");
        }

        [Test]
        public void HungerTakesNoLifeUntilSheIsOutOfTheCrate()
        {
            TakeABaby();
            config.hungerDrain = 1000f;
            float life = sim.Life;
            Run(config.farrowSeconds + 5f);
            Assert.AreEqual(0f, sim.Hunger);
            Assert.AreEqual(life, sim.Life);
            Assert.IsTrue(sim.Blast());
            Run(1f);
            Assert.AreEqual(life - config.starveDamage, sim.Life, 0.5f);
        }

        [Test]
        public void BabyStagesFollowTheFourSixFourteenWeekSplit()
        {
            Assert.AreEqual("Nursing", HerdSim.BabyPhase(90f, 90f));
            Assert.AreEqual("Nursing", HerdSim.BabyPhase(76f, 90f));
            Assert.AreEqual("Weaner", HerdSim.BabyPhase(74f, 90f));
            Assert.AreEqual("Weaner", HerdSim.BabyPhase(53f, 90f));
            Assert.AreEqual("Finisher", HerdSim.BabyPhase(51f, 90f));
            Assert.AreEqual("Finisher", HerdSim.BabyPhase(1f, 90f));
        }
    }
}
