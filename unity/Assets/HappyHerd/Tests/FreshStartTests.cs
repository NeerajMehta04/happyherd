using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>A new life goes on from where the last one got to, in another season and with a friend to greet her.</summary>
    public class FreshStartTests
    {
        GameConfig config;
        QuestBook book;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            book = ScriptableObject.CreateInstance<QuestBook>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(Progress progress, int place, bool hunters = false) =>
            new HerdSim(config, new System.Random(2), book, progress) { HuntersEnabled = hunters, StartPlace = place };

        static void Free(Progress progress, QuestBook book, params string[] ids)
        {
            foreach (var id in ids)
            {
                progress.completedQuests.Add(id);
                progress.freedPigs.Add(new FreedPig { name = book.quests.First(q => q.id == id).pigName });
            }
        }

        [Test]
        public void ANewPlayerHasOnlyTheFarm()
        {
            var progress = new Progress();
            Assert.AreEqual(1, FreshStart.Usual(config, book.quests, progress));
            var only = FreshStart.Choices(config, book.quests, progress).Single();
            Assert.AreEqual("Farm", only.name);
            Assert.AreEqual(8, only.waiting.Count, "the Farm's four and the Shed's four");
            Assert.IsTrue(only.picked);
        }

        [Test]
        public void EveryPigIsCountedInOnePlaceOnTheRoad()
        {
            var choices = FreshStart.Choices(config, book.quests, new Progress { furthestPlace = 3 });
            CollectionAssert.AreEqual(new[] { "Farm", "Town", "Forest" }, choices.Select(c => c.name));
            CollectionAssert.AreEqual(new[] { 0, 8, 14 }, choices.Select(c => c.age));
            CollectionAssert.AreEquivalent(book.quests.Select(q => q.pigName), choices.SelectMany(c => c.waiting));
        }

        [Test]
        public void AnOlderSaveGoesOnFromWhereItsLastLifeEnded()
        {
            Assert.AreEqual(3, FreshStart.Usual(config, book.quests, new Progress { furthestPlace = 3, lastPlace = 3 }));
            Assert.AreEqual(1, FreshStart.Usual(config, book.quests, new Progress { furthestPlace = 3, lastPlace = 0 }), "from the Shed: the Farm");
            Assert.AreEqual(1, FreshStart.Usual(config, book.quests, new Progress { furthestPlace = 1, startPlace = 3 }), "never a place not reached");
            Assert.AreEqual(2, FreshStart.Usual(config, book.quests, new Progress { furthestPlace = 3, lastPlace = 3, startPlace = 2 }), "her own pick comes first");
        }

        [Test]
        public void SheStartsInTheForestAtItsAgeWithEverythingReady()
        {
            var progress = new Progress { furthestPlace = 3 };
            var sim = New(progress, 3);
            var arrived = new List<string>();
            sim.PlaceChanged += p => arrived.Add(p.name);
            sim.Start();
            Assert.AreEqual("Forest", sim.Place.name);
            Assert.AreEqual(14f, sim.Age);
            CollectionAssert.AreEqual(new[] { "Forest" }, arrived);
            Assert.Greater(sim.Foods.Count, 2);
            Assert.IsTrue(sim.Map.Fits(sim.PlayerPosition, 8f), "not in a tree");
            for (int i = 0; i < 40; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual("Forest", sim.Place.name);
            Assert.AreEqual(3, sim.Herd.Count, "the deer are there");
            Assert.AreEqual(Phase.Playing, sim.Phase);
        }

        [Test]
        public void ForestVisitorsStillComeAndTheLifeCanReachTheSanctuary()
        {
            config.hungerDrain = 0f;
            var progress = new Progress { furthestPlace = 3 };
            var sim = New(progress, 3);
            var met = new List<string>();
            sim.VisitorArrived += v => met.Add(v.quest.id);
            sim.Start();
            for (int i = 0; i < 9000 && met.Count < 6; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(5, met.Distinct().Count(), "all five come, one after another, and the first comes again");
            TestWorld.OpenGate(config, book, progress, 3);
            TestWorld.GoOn(sim);
            Assert.AreEqual(Phase.Nirvana, sim.Phase);
            Assert.AreEqual(1, progress.startPlace, "pigs still wait on the Farm, so the next life begins there");
        }

        [Test]
        public void TheTownBeginsWithTheChaseWhileRubyWaits()
        {
            var progress = new Progress { furthestPlace = 2 };
            var sim = New(progress, 2);
            sim.Start();
            Assert.IsNotNull(sim.Getaway);
            Assert.IsNotNull(sim.Getaway.Filmer);
            config.getawayCatchDamage = 0f;
            for (int i = 0; i < 700 && sim.Getaway != null; i++) sim.Step(0.05f, Vector2.zero);
            sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual("Town", sim.Place.name);
            Assert.AreEqual(8f, sim.Age, 0.05f);

            Free(progress, book, "filmmaker");
            sim = New(progress, 2);
            sim.Start();
            Assert.IsNull(sim.Getaway, "Ruby is free: straight to the Town");
            Assert.AreEqual("Town", sim.Place.name);
        }

        [Test]
        public void ALifeLostGoesOnFromThereEvenOnTheRoad()
        {
            config.getawayCatchDamage = 200f;
            var progress = new Progress { furthestPlace = 2 };
            var sim = New(progress, 2);
            sim.Start();
            for (int i = 0; i < 700 && sim.Phase == Phase.Playing; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            Assert.AreEqual(2, progress.startPlace, "she had been to the Town before");

            progress = new Progress { furthestPlace = 3 };
            config.hungerDrain = 1000f;
            sim = New(progress, 3);
            sim.Start();
            for (int i = 0; i < 1000 && sim.Phase == Phase.Playing; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(3, progress.startPlace);
            // A place not reached before is only kept once she gets there.
            progress = new Progress();
            sim = New(progress, -1);
            sim.Start();
            for (int i = 0; i < 1000 && sim.Phase == Phase.Playing; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(1, progress.startPlace);
        }

        [Test]
        public void ALifeCanBeginInAnySeasonAndTheyTurnFromThere()
        {
            config.hungerDrain = 0f;
            var sim = New(new Progress(), -1);
            sim.BeginIn(Season.Winter);
            var turned = new List<Season>();
            sim.SeasonChanged += s => turned.Add(s);
            sim.Start();
            Assert.AreEqual(Season.Winter, sim.Season);
            for (int i = 0; i < 20; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(Season.Winter, sim.Season);
            Assert.IsEmpty(turned);
            for (int i = 0; i < 3000 && turned.Count == 0; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(Season.Spring, turned.Single(), "spring follows winter");
        }

        [Test]
        public void AFreedFriendGreetsHerAndWaitsOnTheRoadsEnd()
        {
            var progress = new Progress { furthestPlace = 2 };
            Free(progress, book, "child-bond");
            var bella = book.quests.First(q => q.id == "child-bond");
            var sim = New(progress, -1);
            sim.Greeter = bella;
            sim.Start();
            var friend = sim.Friends.Single();
            Assert.AreEqual("Bella", friend.name);
            Assert.IsTrue(sim.Map.Fits(friend.position, 8f));
            Assert.Greater((friend.position - sim.PlayerPosition).magnitude, config.friendMeetRadius * 2f, "meeting her is hers to do");

            sim = New(progress, 2);
            sim.Greeter = bella;
            sim.Start();
            Assert.IsEmpty(sim.Friends, "not on the truck");
            config.getawayCatchDamage = 0f;
            for (int i = 0; i < 700 && sim.Friends.Count == 0; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual("Town", sim.Place.name);
            Assert.AreEqual("Bella", sim.Friends.Single().name);
        }

        [Test]
        public void TheSameSeasonOrFriendDoesNotComeTwiceRunning()
        {
            for (int last = -1; last < 4; last++)
                for (float roll = 0f; roll <= 1f; roll += 0.05f)
                {
                    int pick = FreshStart.Other(4, last, roll);
                    Assert.That(pick, Is.InRange(0, 3));
                    Assert.AreNotEqual(last, pick);
                }
            Assert.AreEqual(0, FreshStart.Other(1, 0, 0.7f), "an only friend comes every time");
        }

        [Test]
        public void TheFirstNewsSaysWhereAndHowOld()
        {
            StringAssert.StartsWith("Born on the Farm.", Journey.Beginning(config, 1, 4));
            Assert.AreEqual("8 years old, in the Town. 2 more friends open the road to the Forest!", Journey.Beginning(config, 2, 2));
            Assert.AreEqual("Born on the Farm. The way to the Town is open.", Journey.Beginning(config, 1, 0));
        }
    }
}
