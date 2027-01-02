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
            Run(config.captureGrabSeconds + 0.3f, Vector2.right);
            Assert.AreEqual(where, sim.PlayerPosition, "she can't walk away");
            Assert.That(sim.CaughtShare, Is.InRange(0.2f, 0.7f));

            CarriedIn();
            Assert.AreEqual("Shed", arrived);
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
            Assert.IsEmpty(sim.Farmers, "he is not in there with her yet");
            Assert.AreEqual(config.Place(0).crateSpot, sim.CratePosition, "a crate of her own");
            foreach (var other in sim.CratedSows)
                Assert.Greater(Vector2.Distance(other.centre, sim.CratePosition), 40f, "beside the others, not on one");
        }

        /// <summary>Until he has carried her into the Shed. Returns the seconds it took.</summary>
        float CarriedIn()
        {
            float t = 0f;
            for (; t < 10f && sim.CaughtLeft > 0f; t += 0.05f) sim.Step(0.05f, Vector2.zero);
            return t;
        }

        [Test]
        public void HeHoldsHerCarriesHerToTheBarnAndTheDoorsShut()
        {
            var door = sim.Place.barnDoor;
            sim.PlayerPosition = new Vector2(400f, 380f);   // a long way off
            Catch();
            var from = sim.PlayerPosition;
            Assert.IsNotNull(sim.Captor);
            Assert.AreEqual(0f, sim.CarryShare, "first he holds her");
            Assert.AreEqual(from, sim.CarriedAt);
            float last = Vector2.Distance(from, door);
            bool shutting = false;
            for (int i = 0; i < 200 && sim.Captor != null; i++)
            {
                float away = Vector2.Distance(sim.CarriedAt, door);
                Assert.LessOrEqual(away, last + 0.01f, "nearer and nearer to the barn");
                last = away;
                if (sim.ShutShare > 0f) { shutting = true; Assert.AreEqual(0f, away, 0.01f, "at the door as it shuts"); }
                sim.Step(0.05f, Vector2.zero);
            }
            Assert.IsTrue(shutting);
            Assert.IsTrue(sim.Place.captive);
            Assert.AreEqual(0f, sim.CarryShare);
        }

        [Test]
        public void FromBesideTheBarnHeWalksRoundItsCorner()
        {
            var door = new Vector2(98f, 113f);
            var way = HerdSim.OnTheWay(new Vector2(220f, 60f), door, 0.5f);
            Assert.Greater(way.y, door.y, "in front of the barn, not through it");
            Assert.AreEqual(door, HerdSim.OnTheWay(new Vector2(220f, 60f), door, 1f));
            Assert.AreEqual(new Vector2(220f, 60f), HerdSim.OnTheWay(new Vector2(220f, 60f), door, 0f));
        }

        [Test]
        public void TheSecondTimeIsQuickerAndATapHurriesIt()
        {
            var spot = new Vector2(330f, 330f);
            sim.PlayerPosition = spot;
            Catch();
            float first = CarriedIn();
            Assert.That(first, Is.InRange(1.8f, 3.2f), "a short scene");
            for (int i = 0; i < 2000 && sim.CrateStage != CrateStage.Weaned; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.Blast());
            RunOut();
            sim.PlayerPosition = spot;
            Catch();
            sim.HurryCaught();
            Assert.Less(sim.CarryShare, 0.1f, "not in the very first moment: that may be a tap for an Oink");
            Run(config.captureGrabSeconds);
            sim.HurryCaught();
            Assert.AreEqual(1f, sim.CarryShare, "straight to the doors");
            Assert.Less(CarriedIn(), config.captureShutSeconds + 0.1f);
            Assert.IsTrue(sim.Place.captive);
            Assert.AreEqual(CrateStage.Nursing, sim.CrateStage);
        }

        [Test]
        public void TheLightClosesOnTheDoorsAndComesUpOnHerCrate()
        {
            Assert.AreEqual(0f, CaptureView.Closing(0f, 0f).dark, "as he catches her all is still bright");
            Assert.That(CaptureView.Closing(1f, 0f).dark, Is.InRange(0.4f, 0.8f), "the field stays in sight round them");
            Assert.AreEqual((0f, 1f), CaptureView.Closing(1f, 1f), "quite dark at the end");
            Assert.AreEqual(1f, CaptureView.Waking(0f).dark);
            Assert.AreEqual(0f, CaptureView.Waking(CaptureView.WakeSeconds).dark, 0.001f);
            Assert.AreEqual(new[] { 0, 1, 2, 3, 0 }, System.Array.ConvertAll(new[] { 0f, 1.57f, 3.14f, 4.71f, 6.28f }, CaptureView.StepFrame));
            foreach (var name in new[] { "farmer-carry-1", "farmer-carry-mid", "farmer-carry-2" })
                Assert.IsNotNull(Resources.Load<Texture2D>("Characters/" + name), name);
        }

        [Test]
        public void TheWaitingPigsArePaintedLittleByLittleAheadOfTime()
        {
            var shed = config.Place(config.CaptivePlace);
            var hazel = book.quests.Find(q => q.pigName == "Hazel");
            PigCoats.Use(book);
            Assert.IsNull(PigCoats.Crated(hazel));
            int slices = 0;
            for (var work = PigCoats.PaintCrates(shed, new[] { hazel }); work.MoveNext();) slices++;
            Assert.Greater(slices, 300, "many small slices, so the game never stops for it");
            var pictures = PigCoats.Crated(hazel);
            Assert.AreEqual(3, pictures.Length);

            // Row by row, and with what a blink shares with the picture before it, the paint is the same as all at once.
            var source = PlaceArt.Picture(shed, "crate-sow-blink");
            Color32[] slowly = null;
            (Color32[], Color32[]) twin = default;
            for (var work = CoatArt.PaintSlowly(PlaceArt.Picture(shed, "crate-sow"), hazel, PigLayout.Lying, hazel.id, default, (_, d, p) => twin = (d, p)); work.MoveNext();) { }
            for (var work = CoatArt.PaintSlowly(source, hazel, PigLayout.Lying, hazel.id, twin, (_, __, p) => slowly = p); work.MoveNext();) { }
            var atOnce = CoatArt.Paint(source, hazel, PigLayout.Lying, hazel.id, true).GetPixels32();
            int other = 0;
            for (int i = 0; i < atOnce.Length; i++)
                if (Mathf.Abs(atOnce[i].r - slowly[i].r) + Mathf.Abs(atOnce[i].g - slowly[i].g) + Mathf.Abs(atOnce[i].b - slowly[i].b) > 6) other++;
            Assert.Less(other, atOnce.Length / 200, "but for a spot by her eye that the blink would move");
        }

        [Test]
        public void ThePlacesWallsAreFinishedPictures()
        {
            // The game's own places, as they are in the Inspector. If this fails: menu Happy Herd > Paint the Places' Walls.
            var own = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/HappyHerd/Data/GameConfig.asset");
            foreach (var name in new[] { "Shed", "Town", "Forest" })
            {
                var place = System.Array.Find(own.places, p => p.name == name);
                Assert.IsNotNull(Resources.Load<Texture2D>("Places/" + PlaceArt.BakedName(place)), name);
            }
        }

        [Test]
        public void HerCrateStandsFreeInItsStall()
        {
            var shed = config.Place(config.CaptivePlace);
            foreach (var name in new[] { "crate-sow", "crate-nurse-1", "crate-nurse-2", "crate-sow-blink", "crate-sow-up" })
                Assert.IsNotNull(PlaceArt.Picture(shed, name), name);
            Catch();
            CarriedIn();
            Assert.IsTrue(sim.CrateFits(sim.CratePosition), "between two posts, touching neither");
            Assert.AreEqual(4, CrateView.FlatFrame(CrateStage.Nursing, 4f));
            Assert.AreEqual(5, CrateView.FlatFrame(CrateStage.Weaned, 1f));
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
            CarriedIn();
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
            CarriedIn();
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
                for (int n = 0; n < config.Place(i).shops.Length; n++)
                    Assert.AreEqual((config.Place(i).shops[n].greenAfter, config.Place(i).shops[n].greenName), (saved.Place(i).shops[n].greenAfter, saved.Place(i).shops[n].greenName));
                Assert.AreEqual(config.Place(i).hungerPace, saved.Place(i).hungerPace, config.Place(i).name);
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
