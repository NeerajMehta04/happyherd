using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Getaway: bales slow the farmer, being caught costs life but not the chase, it always ends on time.</summary>
    public class GetawayTests
    {
        GameConfig config;
        QuestBook book;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        static void Run(Getaway g, float seconds, float walk = 0f)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) g.Step(0.05f, new Vector2(walk, 0f), 10f);
        }

        Quest Filmmaker => book.quests.First(q => q.id == "filmmaker");

        [Test]
        public void ABaleSlowsTheFarmer()
        {
            var pushed = new Getaway(config);
            var left = new Getaway(config);
            bool hit = false;
            pushed.BaleHit += () => hit = true;
            Run(pushed, 1f, walk: -1f);
            Run(left, 1f, walk: -1f);
            Assert.IsTrue(pushed.AtBack);
            Assert.IsTrue(pushed.Blast());
            Assert.AreEqual(config.getawayBales - 1, pushed.Bales);
            Run(pushed, 2f);
            Run(left, 2f);
            Assert.IsTrue(hit, "he ran into it");
            Assert.Greater(pushed.Gap, left.Gap + config.getawayBaleKnockback * 0.8f);
        }

        [Test]
        public void AnOinkByTheCabSendsHerToTheBackToPush()
        {
            var g = new Getaway(config);
            Run(g, 1f, walk: 1f);   // up by the cab
            Assert.IsFalse(g.AtBack);
            Assert.IsTrue(g.Blast());
            Assert.IsTrue(g.Hurrying);
            Assert.IsFalse(g.Blast(), "one bale to a press");
            Assert.AreEqual(config.getawayBales, g.Bales, "she isn't there yet");
            Run(g, 0.7f, walk: 1f);   // the stick doesn't hold her back
            Assert.AreEqual(config.getawayBales - 1, g.Bales);
            Assert.AreEqual(1, g.OnRoad.Count);
            Assert.IsFalse(g.Hurrying);
            Assert.IsFalse(g.CanPush, "a moment to get behind the next one");
            Run(g, config.getawayBlastCooldown);
            Assert.IsTrue(g.CanPush);
        }

        [Test]
        public void WithoutHayThereIsNothingToPush()
        {
            config.getawayBales = 1;
            var g = new Getaway(config);
            Assert.IsTrue(g.Blast());
            Run(g, 3f);
            Assert.AreEqual(0, g.Bales);
            Assert.IsFalse(g.CanPush);
            g.Blast();
            Run(g, 1f);
            Assert.AreEqual(0, g.Bales);
            Assert.AreEqual(0, g.OnRoad.Count);
        }

        [Test]
        public void BeingCaughtCostsLifeAndABaleButTheChaseGoesOn()
        {
            var g = new Getaway(config);
            float damage = 0f;
            g.Caught += d => damage += d;
            Run(g, config.getawayFarmerStart / config.getawayCloseRate + 1f);
            Assert.AreEqual(1, g.TimesCaught);
            Assert.AreEqual(10f, damage);
            Assert.AreEqual(config.getawayBales - 1, g.Bales);
            Assert.IsFalse(g.Done);
            Assert.Greater(g.Gap, 0f, "he drops back and the chase carries on");
        }

        [Test]
        public void ItAlwaysEndsOnTime()
        {
            var g = new Getaway(config);
            Run(g, config.getawaySeconds - 0.5f);
            Assert.IsFalse(g.Done);
            Run(g, 0.6f);
            Assert.IsTrue(g.Done);
        }

        [Test]
        public void ThreeBalesWhileSheFilmsFreeTheFilmmakersPig()
        {
            var g = new Getaway(config, Filmmaker);
            Quest freed = null;
            g.FilmerFreed += q => freed = q;
            Run(g, 1f, walk: -1f);
            Assert.IsTrue(g.Blast());   // before she films: does not count
            Assert.AreEqual(0, g.Filmed);
            Run(g, config.getawayFilmStart);
            Assert.IsTrue(g.Filming);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(g.Blast());
                Run(g, config.getawayBlastCooldown + 0.1f);
            }
            Assert.AreEqual(Filmmaker, freed);
            Assert.IsFalse(g.Filming, "she has her film");
        }

        [Test]
        public void TheFilmmakerIsOnlyMetOnTheRoad()
        {
            var sim = new HerdSim(config, new System.Random(2), book) { HuntersEnabled = false };
            sim.Start();
            CollectionAssert.DoesNotContain(sim.LifeQuests.Select(q => q.id).ToList(), "filmmaker");
        }

        [Test]
        public void TheTruckTakesHerFromTheFarmToTheTown()
        {
            var progress = new Progress();
            TestWorld.OpenGate(config, book, progress, 1);
            var sim = new HerdSim(config, new System.Random(2), book, progress) { HuntersEnabled = false };
            sim.Start();
            Getaway started = null;
            sim.GetawayStarted += g => started = g;
            for (int i = 0; i < 20 * 60 && started == null; i++)
            {
                if (sim.RoadOpen) sim.PlayerPosition = sim.RoadOut;
                sim.Step(0.05f, Vector2.zero);
            }
            Assert.IsNotNull(started);
            Assert.AreEqual(1, sim.PlaceIndex, "still the Farm while on the road");
            Assert.AreEqual(Filmmaker, started.Filmer);

            // Walk to the back and push bales off while she films.
            for (int i = 0; i < 20; i++) sim.Step(0.05f, Vector2.left);
            for (int i = 0; i < Mathf.RoundToInt((config.getawayFilmStart + 0.5f) * 20); i++) sim.Step(0.05f, Vector2.zero);
            for (int b = 0; b < 3; b++)
            {
                Assert.IsTrue(sim.Blast());
                for (int i = 0; i < Mathf.RoundToInt((config.getawayBlastCooldown + 0.1f) * 20); i++) sim.Step(0.05f, Vector2.zero);
            }
            Assert.IsTrue(sim.Progress.freedPigs.Exists(p => p.name == "Ruby"));

            for (int i = 0; i < Mathf.RoundToInt(config.getawaySeconds * 20) && sim.Getaway != null; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsNull(sim.Getaway);
            sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(2, sim.PlaceIndex, "the Town");
            Assert.AreEqual(config.Place(2).startAge, sim.Age, 0.01f);
            Assert.IsTrue(sim.Friends.Any(f => f.name == "Ruby"), "Ruby joins her in the Town");
        }

        [Test]
        public void BeingCaughtOnTheRoadCanEndALife()
        {
            config.getawayCatchDamage = 1000f;
            var sim = new HerdSim(config, new System.Random(2)) { HuntersEnabled = false };
            sim.Start();
            TestWorld.GoOn(sim);
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            Assert.AreEqual(LifeEnd.Struck, sim.Progress.lastEnd);
            Assert.AreEqual(1, sim.Progress.lastPlace);
        }
    }
}
