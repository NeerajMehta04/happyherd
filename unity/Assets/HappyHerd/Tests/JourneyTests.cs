using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The road out: the place she is in follows her age, and what each life reached is saved.</summary>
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
        public void PlaceFollowsAge(float age, string place) =>
            Assert.AreEqual(place, config.Place(config.PlaceIndexAt(age)).name);

        [Test]
        public void EveryLifeStartsOnTheFarm()
        {
            Assert.AreEqual("Farm", sim.Place.name);
            Assert.AreEqual(8f, sim.YearsToNextPlace, 0.001f);
        }

        [Test]
        public void SheMovesOnOnceAtEachBorder()
        {
            var arrived = new List<string>();
            sim.PlaceChanged += place => arrived.Add(place.name);
            Run(Years(15f) + config.getawaySeconds);   // her age waits on the road
            CollectionAssert.AreEqual(new[] { "Town", "Forest" }, arrived);
            Assert.AreEqual(3, sim.Progress.furthestPlace);
        }

        [Test]
        public void TheEndOfALifeIsSaved()
        {
            Run(Years(9f) + config.getawaySeconds);
            config.hungerDrain = 1000f;
            Run(30f);
            var progress = sim.Progress;
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            Assert.AreEqual(LifeEnd.Starved, progress.lastEnd);
            Assert.AreEqual(2, progress.lastPlace, "she was in the Town");
            Assert.That(progress.lastAge, Is.InRange(9f, 10.2f));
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
        public void LivingToTheEndIsSafe()
        {
            config.lifespanYears = 1f;
            Run(Years(1.1f));
            Assert.AreEqual(Phase.Nirvana, sim.Phase);
            Assert.AreEqual(LifeEnd.Safe, sim.Progress.lastEnd);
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

        [TestCase(1.5f, "She never left the Farm. 6 years from the Town.")]
        [TestCase(11f, "She reached the Town. 3 years from the Forest.")]
        [TestCase(13.4f, "She reached the Town. Less than a year from the Forest.")]
        [TestCase(18.9f, "She reached the Forest. 1 year from the Sanctuary.")]
        [TestCase(20f, "She lived to 20 and reached the Sanctuary.")]
        public void HowFarSheGot(float age, string line) =>
            Assert.AreEqual(line, Journey.HowFar(config, config.PlaceIndexAt(age), age));

        [TestCase(1.7f, "Farm · 6 years to the Town")]
        [TestCase(7.2f, "Farm · under a year to the Town")]
        [TestCase(12.5f, "Town · 1 year to the Forest")]
        [TestCase(15f, "Forest · 5 years to the Sanctuary")]
        [TestCase(20f, "Sanctuary")]
        public void TheLineUnderHerAgeSaysWhereSheIs(float age, string line) =>
            Assert.AreEqual(line, Journey.Where(config, config.PlaceIndexAt(age), age));

        [Test]
        public void ArrivalBannerNamesThePlaceAndItsAges()
        {
            Assert.AreEqual("The Farm, free again", Journey.Arrival(config, 1, back: true));
            Assert.AreEqual("The Shed, caught and locked in", Journey.Arrival(config, 0));
            Assert.AreEqual("The Shed, sneaking in", Journey.Arrival(config, 0, sneaked: true));
            Assert.AreEqual("The Town, ages 8 to 14", Journey.Arrival(config, 2));
            Assert.AreEqual("The Forest, ages 14 to 20", Journey.Arrival(config, 3));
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
