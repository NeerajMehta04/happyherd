using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The barn on the Farm: its door is left open, she slips into the Shed by herself and comes back out of it.</summary>
    public class BarnTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;
        Vector2 Door => config.Place(1).barnDoor;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            sim = New(new Progress());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(Progress progress, int seed = 1)
        {
            var life = new HerdSim(config, new System.Random(seed), book, progress) { HuntersEnabled = false };
            life.Start();
            return life;
        }

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        /// <summary>Runs until she is this old (the world slows as a visitor arrives, so seconds alone don't tell).</summary>
        void Grow(float age, HerdSim life = null)
        {
            life ??= sim;
            for (int i = 0; i < 20000 && life.Age < age; i++) life.Step(0.05f, Vector2.zero);
            Assert.GreaterOrEqual(life.Age, age);
        }

        void SneakIn()
        {
            if (!sim.BarnOpen) Grow(config.barnOpenAge + 0.01f);
            Assert.IsTrue(sim.BarnOpen);
            sim.PlayerPosition = Door;
            Run(config.barnEnterSeconds + config.sneakSeconds + 0.2f);
            Assert.IsTrue(sim.Place.captive, "she is in the Shed");
        }

        [Test]
        public void TheDoorIsShutAtFirstThenLeftOpen()
        {
            int opened = 0;
            sim.BarnOpened += () => opened++;
            sim.PlayerPosition = Door;
            Run(3f);
            Assert.IsFalse(sim.BarnOpen);
            Assert.AreEqual("Farm", sim.Place.name, "a shut door lets no one in");
            sim.PlayerPosition = config.playerStart;
            Grow(config.barnOpenAge + 0.01f);
            Assert.IsTrue(sim.BarnOpen);
            Assert.AreEqual(1, opened, "said once");
        }

        [Test]
        public void SheKeepsHerPigletAndHasNoCrate()
        {
            string arrived = null;
            sim.PlaceChanged += p => arrived = p.name;
            SneakIn();
            Assert.AreEqual("Shed", arrived);
            Assert.AreEqual(0, sim.BabiesTaken);
            Assert.AreEqual(CrateStage.None, sim.CrateStage);
            Assert.Less(Vector2.Distance(sim.PlayerPosition, sim.Door.Value), 60f, "just inside the door");
            Assert.IsTrue(sim.Map.Fits(sim.PlayerPosition, config.bodyRadius));
        }

        [Test]
        public void WalkingPastTheDoorDoesNotTakeHerIn()
        {
            Grow(config.barnOpenAge + 0.01f);
            Assert.IsTrue(sim.BarnOpen);
            sim.PlayerPosition = Door + new Vector2(-24f, 12f);
            Run(1f, Vector2.right);
            Run(2f);
            Assert.AreEqual("Farm", sim.Place.name);
        }

        [Test]
        public void AllFourVisitorsComeThenSheIsBackAtTheBarn()
        {
            sim.AddFriend("Bella", Color.cyan, new Vector2(300f, 300f));
            SneakIn();
            var came = new List<string>();
            sim.VisitorArrived += v => came.Add(v.quest.id);
            for (int i = 0; i < 6000 && sim.Place.captive; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual("Farm", sim.Place.name);
            CollectionAssert.AreEqual(QuestBook.InTheShed, came);
            Assert.Less(Vector2.Distance(sim.PlayerPosition, Door), 30f, "she comes out of the barn");
            Assert.AreEqual("Bella", sim.Friends.Single().name);
            Assert.IsFalse(sim.BarnOpen, "once in a life");
            Run(2f);
            Assert.AreEqual("Farm", sim.Place.name, "she is not drawn back in");
        }

        [Test]
        public void CaughtOnTheFarmAfterwardsSheIsCarriedInAndCrated()
        {
            SneakIn();
            for (int i = 0; i < 6000 && sim.Place.captive; i++) sim.Step(0.05f, Vector2.zero);
            TestWorld.LockIn(sim);
            Assert.IsFalse(sim.SneakedIn);
            Assert.AreEqual(1, sim.BabiesTaken);
        }

        [Test]
        public void CaughtInThereSheIsCratedWhereSheStands()
        {
            SneakIn();
            sim.AddFarmer(sim.PlayerPosition);
            Run(0.3f);
            Assert.AreEqual(1, sim.BabiesTaken);
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Assert.IsTrue(sim.Place.captive);
        }

        [Test]
        public void HelpingInTheShedIsNeverATrap()
        {
            SneakIn();
            sim.HuntersEnabled = true;
            bool caught = false;
            int most = 0;
            for (int i = 0; i < 6000 && !sim.BreakingOut; i++)
            {
                most = Mathf.Max(most, sim.Farmers.Count);
                // Standing in his way, she is caught as soon as he comes.
                if (sim.Farmers.Count > 0 && sim.CrateStage == CrateStage.None) sim.PlayerPosition = sim.Farmers[0].position + new Vector2(0f, 12f);
                if (sim.CrateStage == CrateStage.Weaned) sim.Blast();
                sim.Step(0.05f, Vector2.zero);
                caught |= sim.BabiesTaken > 0;
            }
            Assert.IsTrue(caught, "he can catch her in there");
            Assert.AreEqual(1, sim.BabiesTaken, "but only once");
            Assert.AreEqual(1, most, "one farmer at a time");
        }

        [Test]
        public void TheDoorStaysShutOnceTheShedsPigsAreFreeOrSheHasBeenInside()
        {
            var progress = new Progress();
            progress.completedQuests.AddRange(QuestBook.InTheShed);
            sim = New(progress);
            Grow(3f);
            Assert.IsFalse(sim.BarnOpen, "no one in there to help");

            sim = New(new Progress());
            TestWorld.LockIn(sim);
            for (int i = 0; i < 6000 && sim.Place.captive; i++) sim.Step(0.05f, Vector2.zero);
            Grow(sim.Age + 1f);
            Assert.IsFalse(sim.BarnOpen, "a farmer took her in already");
        }

        [Test]
        public void TheBarnIsSolidAndItsDoorstepIsKeptClear()
        {
            Assert.IsFalse(sim.Map.Fits(new Vector2(60f, 60f), config.bodyRadius), "she can't walk through the barn");
            Assert.IsTrue(sim.Map.Fits(Door, config.bodyRadius), "she can stand at its door");
            Assert.GreaterOrEqual(sim.Map.Steps(Door, config.playerStart), 0);
            for (int seed = 0; seed < 40; seed++)
            {
                var life = New(new Progress(), seed);
                Vector2? visitor = null;
                life.VisitorArrived += v => visitor = v.position;
                for (int i = 0; i < 6000 && visitor == null; i++) life.Step(0.05f, Vector2.zero);
                Assert.Greater(Vector2.Distance(visitor.Value, Door), 100f, "no visitor waits at the door");
                life.SpawnFood(20);
                foreach (var food in life.Foods)
                {
                    Assert.IsTrue(life.Map.Fits(food.position, config.bodyRadius));
                    Assert.Greater(Vector2.Distance(food.position, Door), config.barnReach, "no food on the doorstep");
                }
            }
        }

        [Test]
        public void TheBarnIsDrawnShutOpenAndUnderSnow()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            var farm = config.Place(1);
            var barn = PlaceArt.Pieces(new MapGrid(farm.map, config.fieldSize), farm, ppu).Single(p => p.kind == MapGrid.Barn);
            Assert.AreNotSame(barn.frames[0], barn.frames[1], "farm-barn-open");
            foreach (var picture in new[] { barn.frames[1], barn.winter, barn.winterOpen })
            {
                Assert.IsNotNull(picture);
                Assert.AreEqual(barn.frames[0].bounds.size, picture.bounds.size, "they lie exactly over each other");
            }
            var half = barn.frames[0].bounds.size * ppu / 2f;
            Assert.GreaterOrEqual(barn.centre.x - half.x, -0.01f, "inside the field");
            Assert.GreaterOrEqual(barn.centre.y - half.y, -0.01f);
        }
    }
}
