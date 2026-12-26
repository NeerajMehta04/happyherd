using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The road out: from place to place through the gates, and what each life reached is saved.</summary>
    public class JourneyTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            sim = new HerdSim(config, new System.Random(3)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        float Years(float years) => years * config.dayLength * config.daysPerYear;

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, Vector2.zero);
        }

        [TestCase(0f, "Farm")]
        [TestCase(4f, "Farm")]
        [TestCase(7.9f, "Farm")]
        [TestCase(8f, "Town")]
        [TestCase(14f, "Forest")]
        [TestCase(20f, "Forest")]
        public void APigsAgeSaysWhereSheWaits(float age, string place) =>
            Assert.AreEqual(place, config.Place(config.PlaceIndexAt(age)).name);

        [Test]
        public void EveryLifeStartsOnTheFarm()
        {
            Assert.AreEqual("Farm", sim.Place.name);
            Assert.AreEqual(0f, sim.Age);
        }

        [Test]
        public void SheMovesOnOnceAtEachBorder()
        {
            var arrived = new List<string>();
            sim.PlaceChanged += place => arrived.Add(place.name);
            Run(Years(15f));
            Assert.IsEmpty(arrived, "age alone takes her nowhere");
            TestWorld.GoOn(TestWorld.GoOn(sim));
            CollectionAssert.AreEqual(new[] { "Town", "Forest" }, arrived);
            Assert.AreEqual(3, sim.Progress.furthestPlace);
        }

        [Test]
        public void TheEndOfALifeIsSaved()
        {
            TestWorld.GoOn(sim);
            Run(Years(1.5f));
            config.hungerDrain = 1000f;
            Run(30f);
            var progress = sim.Progress;
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            Assert.AreEqual(LifeEnd.Starved, progress.lastEnd);
            Assert.AreEqual(2, progress.lastPlace, "she was in the Town");
            Assert.That(progress.lastAge, Is.InRange(9f, 10.4f));
            Assert.AreEqual(progress.lastAge, progress.bestAge, 0.001f);
        }

        [Test]
        public void TheBestLifeIsKeptWhenALaterOneIsShorter()
        {
            var progress = new Progress { bestAge = 12f, furthestPlace = 2 };
            sim = new HerdSim(config, new System.Random(3), progress: progress) { HuntersEnabled = false };
            config.hungerDrain = 1000f;
            Run(30f);
            Assert.AreEqual(12f, progress.bestAge);
            Assert.AreEqual(2, progress.furthestPlace);
            Assert.AreEqual(1, progress.lastPlace, "the Farm");
        }

        [Test]
        public void TheEndOfTheRoadIsSafe()
        {
            for (int i = 0; i < 3; i++) TestWorld.GoOn(sim);
            Assert.AreEqual(Phase.Nirvana, sim.Phase);
            Assert.AreEqual(LifeEnd.Safe, sim.Progress.lastEnd);
            Assert.IsTrue(sim.Progress.reachedSanctuary);
        }

        [Test]
        public void ASaveFromBeforeThePlacesStillLoads()
        {
            var old = JsonUtility.FromJson<Progress>("{\"freedPigs\":[{\"name\":\"Bella\",\"story\":\"s\",\"life\":1,\"age\":0.6}],\"completedQuests\":[\"child-bond\"],\"livesLived\":4}");
            Assert.AreEqual(4, old.livesLived);
            Assert.AreEqual("Bella", old.freedPigs.Single().name);
            Assert.AreEqual(0f, old.bestAge);
            Assert.AreEqual(0, old.furthestPlace);
            Assert.AreEqual(LifeEnd.None, old.lastEnd);
        }

        [Test]
        public void EveryPigWaitsInAPlaceAndEachPlaceHasSome()
        {
            var counts = new int[config.PlaceCount];
            foreach (var quest in book.quests)
            {
                Assert.That(quest.age, Is.LessThan(config.lifespanYears - 0.5f), quest.id);
                counts[config.PlaceOf(quest)]++;
            }
            CollectionAssert.AreEqual(new[] { 4, 4, 7, 5 }, counts);
        }

        [Test]
        public void ThePlaceDecidesWhichHuntersCome()
        {
            config.Place(1).farmers = false;
            config.Place(1).butchers = false;
            sim = new HerdSim(config, new System.Random(3));
            Run(Years(3.9f));
            Assert.AreEqual(0, sim.Farmers.Count);
            Assert.AreEqual(0, sim.Butchers.Count);
            Assert.AreEqual(0, sim.BabiesTaken);
            config.Place(1).farmers = true;
            Run(Years(0.8f));
            Assert.That(sim.Farmers.Count + sim.BabiesTaken, Is.GreaterThan(0), "they come once the Farm has them");
        }

        [TestCase(1, 3, "She never left the Farm. 3 more friends open the way to the Town.")]
        [TestCase(2, 1, "She reached the Town. 1 more friend opens the way to the Forest.")]
        [TestCase(3, 0, "She reached the Forest. The way to the Sanctuary is open.")]
        [TestCase(0, 2, "She was locked in the Shed. 2 more friends open the way to the Town.")]
        public void HowFarSheGot(int place, int toGo, string line) => Assert.AreEqual(line, Journey.HowFar(config, place, toGo));

        [TestCase(1, 4, "Farm · 4 more friends to the Town")]
        [TestCase(2, 1, "Town · 1 more friend to the Forest")]
        [TestCase(3, 0, "Forest · the Sanctuary is open")]
        [TestCase(0, 3, "Locked in the Shed")]
        public void TheLineUnderHerAgeSaysWhereSheIs(int place, int toGo, string line) => Assert.AreEqual(line, Journey.Where(config, place, toGo));

        [Test]
        public void ArrivalBannerNamesThePlaceAndWhatOpensTheRoad()
        {
            Assert.AreEqual("The Farm, free again", Journey.Arrival(config, 1, 2, back: true));
            Assert.AreEqual("The Shed, caught and locked in", Journey.Arrival(config, 0, 2));
            Assert.AreEqual("The Shed, sneaking in", Journey.Arrival(config, 0, 2, sneaked: true));
            Assert.AreEqual("The Town, 4 more friends open the road on", Journey.Arrival(config, 2, 4));
            Assert.AreEqual("The Forest, the road is open", Journey.Arrival(config, 3, 0));
        }

        [Test]
        public void WaitingPigsAreNamedWhereSheStopped()
        {
            var progress = new Progress();
            StringAssert.EndsWith("more are still waiting on the Farm.", Journey.StillWaiting(config, book.quests, progress, 1));
            string shed = Journey.StillWaiting(config, book.quests, progress, 0);
            StringAssert.EndsWith("2 more are still waiting in the Shed.", shed);

            foreach (var quest in book.quests)
                if (config.PlaceOf(quest) == 0) progress.freedPigs.Add(new FreedPig { name = quest.pigName });
            progress.freedPigs.RemoveAt(0);
            StringAssert.EndsWith("is still waiting in the Shed.", Journey.StillWaiting(config, book.quests, progress, 0));

            foreach (var quest in book.quests)
                if (config.PlaceOf(quest) == 0 && !progress.freedPigs.Exists(p => p.name == quest.pigName))
                    progress.freedPigs.Add(new FreedPig { name = quest.pigName });
            StringAssert.EndsWith("on the Farm.", Journey.StillWaiting(config, book.quests, progress, 0), "the Shed is done, so the Farm's pigs are named");
        }

        [Test]
        public void NoHayOrMudWhereThePlaceHasNone()
        {
            config.Place(1).mud = false;
            Assert.IsFalse(sim.IsMud(config.mudSpots[0]));
            config.Place(1).mud = true;
            Assert.IsTrue(sim.IsMud(config.mudSpots[0]));

            // On a farm without hay, butchers still come but no hay pile appears.
            foreach (var place in config.places) place.hay = place.farmers = false;   // no farmer to lock her up
            config.butcherMinAge = 0f;
            sim = new HerdSim(config, new System.Random(3));
            bool butcherCame = false;
            for (int i = 0; i < Years(8f) * 10 && sim.Phase == Phase.Playing; i++)
            {
                sim.Step(0.1f, Vector2.zero);
                butcherCame |= sim.Butchers.Count > 0;
                Assert.IsNull(sim.Hay);
            }
            Assert.IsTrue(butcherCame);
        }
    }
}
