using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Caught on the Farm: carried off to the Shed, its visitors one by one, and back out to the Farm.</summary>
    public class CaptivityTests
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
            sim = New(1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(int seed)
        {
            var life = new HerdSim(config, new System.Random(seed), book, new Progress()) { HuntersEnabled = false };
            life.Start();
            return life;
        }

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        float Years(float years) => years * config.dayLength * config.daysPerYear;

        /// <summary>Runs until she is out of the Shed again; the door gives way by itself. Returns the seconds it took.</summary>
        float RunOut(float atMost = 300f)
        {
            float t = 0f;
            for (; t < atMost && sim.Place.captive; t += 0.05f) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual("Farm", sim.Place.name, "she is back on the Farm");
            return t;
        }

        void Catch() { sim.AddFarmer(sim.PlayerPosition); sim.Step(0.05f, Vector2.zero); }

        [Test]
        public void AFarmerCarriesHerOffAndSheWakesInTheShedsCrate()
        {
            string arrived = null;
            int carried = 0;
            sim.PlaceChanged += place => arrived = place.name;
            sim.CarriedOff += () => carried++;
            Catch();
            Assert.AreEqual(1, sim.BabiesTaken);
            Assert.AreEqual(1, carried);
            Assert.AreEqual("Farm", sim.Place.name, "first the field goes dark");
            Assert.AreEqual(CrateStage.None, sim.CrateStage);

            var where = sim.PlayerPosition;
            Assert.IsFalse(sim.Blast(), "her Oink does nothing as he carries her off");
            Run(config.captureSeconds * 0.5f, Vector2.right);
            Assert.AreEqual(where, sim.PlayerPosition, "she can't walk away");
            Assert.That(sim.CaughtShare, Is.InRange(0.3f, 0.7f));

            Run(config.captureSeconds * 0.5f + 0.1f);
            Assert.AreEqual("Shed", arrived);
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Assert.IsEmpty(sim.Farmers, "he is not in there with her yet");
            Assert.AreEqual(config.Place(0).crateSpot, sim.CratePosition, "a crate of her own");
            foreach (var other in sim.CratedSows)
                Assert.Greater(Vector2.Distance(other.centre, sim.CratePosition), 40f, "beside the others, not on one");
        }

        [Test]
        public void EveryVisitorOfTheShedGetsATurnThenTheDoorGlows()
        {
            var came = new List<string>();
            sim.VisitorArrived += v => came.Add(v.quest.id);
            TestWorld.LockIn(sim);
            string cameAtDoor = null;
            sim.BreakOutStarted += () => cameAtDoor = string.Join(",", came);
            float seconds = RunOut();   // she helps nobody, so each waits as long as they can
            Assert.AreEqual(string.Join(",", QuestBook.InTheShed), cameAtDoor, "all four, one after another, before the door");
            Assert.Less(seconds, 160f, "even then she is not in there too long");
        }

        [Test]
        public void WithNoOneLeftToHelpSheIsSoonOut()
        {
            var progress = new Progress();
            progress.completedQuests.AddRange(QuestBook.InTheShed);
            sim = new HerdSim(config, new System.Random(1), book, progress) { HuntersEnabled = false };
            sim.Start();
            // Taken in every time, with or without a visitor to come.
            for (int time = 1; time <= 3; time++)
            {
                TestWorld.LockIn(sim);
                Assert.AreEqual(time, sim.BabiesTaken);
                Assert.Less(RunOut(), config.insideMinSeconds + config.breakOutSeconds + 1f);
                Assert.IsTrue(sim.Visitor == null || !sim.Visitor.quest.captive);
                Run(1f);
            }
        }

        [Test]
        public void HerAgeGoesSlowlyInside()
        {
            Run(Years(9f));   // a long stay on the Farm
            Catch();
            float age = sim.Age;
            for (int i = 0; i < 1000 && sim.CrateStage != CrateStage.Weaned; i++) sim.Step(0.05f, Vector2.zero);
            Run(8f);
            Assert.IsTrue(sim.Blast());
            RunOut();
            Assert.Less(sim.Age - age, 0.5f);
            Assert.Less(sim.Age, config.farmerMaxAge, "however long it takes, farmers still come on the Farm");
        }

        [Test]
        public void EveryTimeSheIsCaughtSheIsTakenToTheShed()
        {
            sim.AddFriend("Bella", Color.cyan, new Vector2(60f, 60f));
            var came = new List<string>();
            sim.VisitorArrived += v => { if (v.quest.captive) came.Add(v.quest.id); };
            TestWorld.LockIn(sim);
            RunOut();
            Assert.AreEqual(4, came.Count);
            for (int again = 0; again < 3; again++)
            {
                came.Clear();
                Run(1f);
                TestWorld.LockIn(sim);   // checks that she is in the Shed, and in a crate there
                Assert.Less(RunOut(), 60f, "a shorter stay");
                CollectionAssert.AreEqual(new[] { QuestBook.InTheShed[again] }, came, "one more try, someone else each time");
                Assert.AreEqual("Bella", sim.Friends.Single().name);
            }
            Assert.AreEqual(4, sim.BabiesTaken);
        }

        [Test]
        public void CaughtWhileInTheShedSheIsCratedWhereSheStands()
        {
            TestWorld.LockIn(sim);
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(240f, 240f), config.bodyRadius);
            var at = sim.PlayerPosition;
            Catch();
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Assert.Less(Vector2.Distance(at, sim.CratePosition), 40f);
        }

        [Test]
        public void TheVisitorSheWasWithComesBackOnceSheIsOut()
        {
            Run(Years(0.95f));
            Assert.IsNotNull(sim.Visitor, "a visitor is on the Farm");
            string id = sim.Visitor.quest.id;
            Catch();
            Run(config.captureSeconds + 0.1f);
            Assert.IsNull(sim.Visitor, "left behind outside");
            Run(config.farrowSeconds + 1f);
            Assert.IsTrue(sim.Blast());
            RunOut();
            var came = new List<string>();
            sim.VisitorArrived += v => came.Add(v.quest.id);
            Run(Years(8f));
            CollectionAssert.Contains(came, id);
            Assert.AreEqual(4, came.Distinct().Count(), "and the Farm's others come too");
        }

        [Test]
        public void HerFriendsWaitForHerOutside()
        {
            sim.AddFriend("Bella", Color.cyan, new Vector2(60f, 60f));
            Catch();
            Run(config.captureSeconds + 0.1f);
            Assert.IsEmpty(sim.Friends);
            Run(config.farrowSeconds + 1f);
            sim.Blast();
            RunOut();
            Assert.AreEqual("Bella", sim.Friends.Single().name);
        }

        [Test]
        public void ShesNeverCaughtAndStillReachesTheTown()
        {
            var places = new List<string>();
            sim.PlaceChanged += place => places.Add(place.name);
            foreach (var id in new[] { "child-bond", "chef", "schoolteacher", "photographer" })
                if (book.quests.Exists(q => q.id == id)) sim.Progress.completedQuests.Add(id);
            TestWorld.OpenGate(config, book, sim.Progress, 1);
            for (int i = 0; i < 400 && sim.Visitor == null; i++) sim.Step(0.05f, Vector2.zero);
            TestWorld.GoOn(sim, 200f);
            CollectionAssert.AreEqual(new[] { "Town" }, places);
            Assert.IsFalse(sim.Progress.seenShed);
        }

        [Test]
        public void WhereSheIsReadsRight()
        {
            StringAssert.StartsWith("Farm", sim.WhereLine);
            TestWorld.LockIn(sim);
            Assert.AreEqual("Locked in the Shed", sim.WhereLine);
            Assert.AreEqual("She was locked in the Shed. 4 more friends open the way to the Town.", Journey.HowFar(config, 0, sim.PigsToGo));
        }

        [Test]
        public void TheSavedDataMatchesTheDefaults()
        {
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/HappyHerd/Data/GameConfig.asset");
            var quests = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestBook>("Assets/HappyHerd/Data/QuestBook.asset");
            for (int i = 0; i < config.PlaceCount; i++)
            {
                Assert.AreEqual(config.Place(i).name, saved.Place(i).name);
                Assert.AreEqual(config.Place(i).startAge, saved.Place(i).startAge);
                Assert.AreEqual(config.Place(i).captive, saved.Place(i).captive);
                Assert.AreEqual(config.Place(i).agePace, saved.Place(i).agePace);
                Assert.AreEqual(config.Place(i).crateSpot, saved.Place(i).crateSpot);
                Assert.AreEqual((config.Place(i).gatePigs, config.Place(i).roadOut, config.Place(i).ageTo), (saved.Place(i).gatePigs, saved.Place(i).roadOut, saved.Place(i).ageTo));
            }
            Assert.AreEqual(config.farmerMinAge, saved.farmerMinAge);
            Assert.AreEqual((config.childFirstSeconds, config.visitorFirstSeconds, config.visitorEverySeconds, config.visitorGapSeconds), (saved.childFirstSeconds, saved.visitorFirstSeconds, saved.visitorEverySeconds, saved.visitorGapSeconds));
            foreach (var quest in book.quests)
            {
                var other = quests.quests.Find(q => q.id == quest.id);
                Assert.AreEqual(quest.age, other.age, 0.001f, quest.id);
                Assert.AreEqual(quest.captive, other.captive, quest.id);
            }
        }
    }
}
