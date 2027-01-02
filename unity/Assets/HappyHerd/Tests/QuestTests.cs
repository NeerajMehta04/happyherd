using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class QuestTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            // These tests time the tasks themselves; the arrival moment has its own test.
            config.questIntroSeconds = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            sim = New(new Progress());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(Progress progress) =>
            new HerdSim(config, new System.Random(1), book, progress) { HuntersEnabled = false };

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, direction);
        }

        Quest Quest(string id) => book.quests.First(q => q.id == id);
        Visitor Visit(string id, float distance) =>
            sim.Visit(Quest(id), sim.PlayerPosition + new Vector2(distance, 0));
        bool Done(string id) => sim.Progress.completedQuests.Contains(id);

        [Test]
        public void AVisitorsWaitStartsAfterTheirArrivalMomentWhileTheWorldSlows()
        {
            config.questIntroSeconds = 1.5f;
            var v = Visit("kind-vet", 300);
            Assert.IsTrue(sim.Introducing, "they have just arrived");
            float age = sim.Age;
            Run(1f);
            Assert.AreEqual(v.duration, v.timer, 0.001f, "the wait has not begun while their task is shown");
            Assert.AreEqual(config.questIntroTimeScale, (sim.Age - age) / (1f / (config.daysPerYear * config.dayLength)), 0.05f, "the world runs slowly");
            Run(1f);
            Assert.IsFalse(sim.Introducing);
            Assert.Less(v.timer, v.duration, "then the wait counts down");
        }

        [Test]
        public void TheFirstMeetingWaitsNoLongerThanTheNext()
        {
            Assert.AreEqual(15f, Visit("kind-vet", 300).duration, 0.001f);
            Ask("author", QuestAction.Spin, 0f);
            Assert.AreEqual(15f, Visit("author", 300).duration, 0.001f, "another task");
        }

        [Test]
        public void TheGroundCircleIsHowCloseTheTaskNeedsHer()
        {
            Assert.AreEqual(65f, HerdSim.Reach(QuestAction.Approach));
            Assert.AreEqual(170f, HerdSim.Reach(QuestAction.Blast));
            Assert.AreEqual(160f, HerdSim.Reach(QuestAction.EatNear));
            Assert.AreEqual(90f, HerdSim.Reach(QuestAction.Spin));
            Assert.AreEqual(0f, HerdSim.Reach(QuestAction.Survive), "dodging needs no circle");
            Visit("journalist", 150);
            Assert.IsTrue(sim.InReach, "inside the Oink circle");
            Visit("journalist", 200);
            Assert.IsFalse(sim.InReach);
        }

        [Test]
        public void EveryVisitorShowsAShortCueAnIconAndSaysALine()
        {
            foreach (var quest in book.quests)
            {
                var verb = QuestCues.Verb(quest);
                Assert.IsFalse(string.IsNullOrEmpty(verb), quest.id);
                Assert.LessOrEqual(verb.Split(' ').Count(w => w != "-"), 5, quest.id + ": " + verb);
                Assert.IsFalse(string.IsNullOrEmpty(quest.thanks), quest.id + " says something when it is done");
                Assert.IsNotNull(QuestCues.Icon(quest.action), quest.id + " has an icon");
            }
        }

        [Test]
        public void TheFreedomMomentPlaysItsDeedReleaseAndMeaning()
        {
            Assert.AreEqual(2f, config.momentDeedSeconds);
            Assert.AreEqual(1.4f, config.momentReleaseSeconds);
            Assert.AreEqual(FreedomMoment.Part.Deed, FreedomMoment.PartAt(0.5f, 2, 2).part);
            Assert.AreEqual(FreedomMoment.Part.Release, FreedomMoment.PartAt(2.5f, 2, 2).part);
            Assert.AreEqual(FreedomMoment.Part.Meaning, FreedomMoment.PartAt(5f, 2, 2).part);
            Assert.AreEqual(FreedomMoment.Part.Meaning, FreedomMoment.PartAt(600f, 2, 2).part, "her rescue stays until it is closed");
        }

        [Test]
        public void AfterTheMomentTheHuntersHoldBack()
        {
            sim.Calm(3f);
            Assert.AreEqual(3f, sim.CalmLeft, 0.001f);
            Run(2f);
            Assert.Greater(sim.CalmLeft, 0f);
            Run(1.1f);
            Assert.AreEqual(0f, sim.CalmLeft, "then the chase goes on");
        }

        [Test]
        public void BookHasTwentyDifferentPigs()
        {
            Assert.AreEqual(20, book.quests.Count);
            Assert.AreEqual(20, book.quests.Select(q => q.pigName).Distinct().Count());
            Assert.AreEqual(20, book.quests.Select(q => q.id).Distinct().Count());
        }

        [Test]
        public void InTheShedAVisitorWalksInFromTheDoor()
        {
            config.insideFirstVisitSeconds = 15f;   // after her Oink has charged again
            sim.Start();
            TestWorld.LockIn(sim);
            var door = sim.Door.Value;
            for (int i = 0; i < 4000 && sim.Visitor == null; i++) sim.Step(0.1f, Vector2.zero);
            var v = sim.Visitor;
            Assert.IsNotNull(v, "a visitor comes while she is in the Shed");
            Assert.Less(Vector2.Distance(v.position, door), 40f, "they come in at the door");
            float timer = v.timer;
            Run(0.5f);
            if (sim.Visitor == v && !v.leaving)
                Assert.AreEqual(timer, v.timer, 0.001f, "the wait has not started while they walk in");
            for (int i = 0; i < 200 && !v.Arrived && !v.leaving; i++) sim.Step(0.1f, Vector2.zero);
            Assert.Greater(Vector2.Distance(v.target, door), config.visitorWalkIn * 0.6f, "they wait away from the door");
        }

        [Test]
        public void TheShedsPigsWaitInItsCratesAndStepOutWhenFreed()
        {
            TestWorld.LockIn(sim);
            var crates = sim.CratedSows;
            CollectionAssert.AreEqual(new[] { "Maya", "Hazel", "Rosie", "Clara" }, crates.Select(c => c.quest?.pigName).ToArray(),
                "one Shed pig in each crate, youngest quest first");
            var hazel = crates[1];
            Assert.IsFalse(sim.IsFree(hazel));
            Assert.Less(hazel.gate.x, hazel.centre.x - hazel.length / 2f, "her gate is at the crate's left end");

            Vector2? cameOut = null;
            sim.FriendArrived += friend => { if (friend.name == "Hazel") cameOut = friend.position; };
            Visit("kind-vet", 40);
            Run(4.5f);
            Assert.IsTrue(Done("kind-vet"));
            Assert.IsTrue(sim.IsFree(hazel), "her crate stands open");
            Assert.IsNotNull(cameOut);
            Assert.Less(Vector2.Distance(cameOut.Value, hazel.gate), 1f, "she steps out of her own gate");
            Assert.IsFalse(sim.IsFree(crates[0]), "the others still wait");

            var next = TestWorld.LockIn(New(sim.Progress));
            Assert.IsTrue(next.IsFree(next.CratedSows[1]), "and it stays open in the next life");
        }

        [Test]
        public void AllFourShedVisitorsComeInOneLife()
        {
            sim.Start();
            var shed = sim.LifeQuests.Where(q => config.PlaceOf(q) == 0).Select(q => q.id).ToArray();
            CollectionAssert.AreEquivalent(new[] { "investigator", "kind-vet", "journalist", "whistleblower" }, shed);
            CollectionAssert.AreEqual(sim.LifeQuests.Where(q => config.PlaceOf(q) == 0).OrderBy(q => q.age), sim.LifeQuests.Where(q => config.PlaceOf(q) == 0), "in the order of their crates");
        }

        [Test]
        public void TheDrawnVisitorWalksInWithThem()
        {
            var views = new GameObject("Quest Views").AddComponent<QuestViews>();
            try
            {
                views.Init(config.fieldSize);
                sim.Start();
                for (int i = 0; i < 4000 && sim.Visitor == null; i++) sim.Step(0.1f, Vector2.zero);
                var v = sim.Visitor;
                Assert.IsNotNull(v);
                views.Sync(sim);
                for (int i = 0; i < 200 && !v.Arrived && !v.leaving; i++) { sim.Step(0.1f, Vector2.zero); views.Sync(sim); }
                var root = views.transform.Find(v.quest.label);
                Assert.IsNotNull(root, "the visitor is drawn");
                Assert.Less(Vector2.Distance(root.position, HappyHerdGame.ToWorld(v.position, config.fieldSize)), 0.01f,
                    "the picture stands where the visitor (and their light and name) is, not back at the door");
            }
            finally { Object.DestroyImmediate(views.gameObject); }
        }

        [Test]
        public void StayingCloseFreesThePig()
        {
            Ask("sanctuary-founder", QuestAction.Approach, 3f);
            Visit("sanctuary-founder", 40);
            Run(2.8f);
            Assert.IsFalse(Done("sanctuary-founder"));
            Run(0.4f);
            Assert.IsTrue(Done("sanctuary-founder"));
            Assert.AreEqual("Grace", sim.Progress.freedPigs.Single().name);
            Run(1.4f);
            Assert.IsNull(sim.Visitor);
        }

        [Test]
        public void VisitorLeavesAfterFifteenSeconds()
        {
            Ask("sanctuary-founder", QuestAction.Approach, 3f);
            Visit("sanctuary-founder", 100);
            Run(16.5f);
            Assert.IsNull(sim.Visitor);
            Assert.IsFalse(Done("sanctuary-founder"));
        }

        [Test]
        public void EatingNearbyCounts()
        {
            Ask("photographer", QuestAction.EatNear, 0f);
            Visit("photographer", 100);
            sim.AddFood(new Food { position = sim.PlayerPosition });
            Run(0.1f);
            Assert.IsTrue(Done("photographer"));
        }

        [Test]
        public void ChefNeedsTheGoldenFood()
        {
            Ask("chef", QuestAction.EatGolden, 0f);
            Visit("chef", 120);
            sim.AddFood(new Food { position = sim.PlayerPosition });
            Run(0.1f);
            Assert.IsFalse(Done("chef"));
            var golden = sim.Foods.Single(f => f.type == FoodType.Golden);
            sim.PlayerPosition = golden.position;
            Run(0.1f);
            Assert.IsTrue(Done("chef"));
        }

        [Test]
        public void OrbsMustBeTakenInOrder()
        {
            Ask("scientist", QuestAction.Sequence, 0f);
            Visit("scientist", 0);
            var positions = sim.Orbs.Select(o => o.position).ToList();
            sim.PlayerPosition = positions[1];
            Run(0.1f);
            Assert.IsFalse(sim.Orbs[1].collected);
            foreach (var position in positions)
            {
                sim.PlayerPosition = position;
                Run(0.1f);
            }
            Assert.IsTrue(Done("scientist"));
        }

        /// <summary>Gives a visitor one of the web game's tasks that no one asks for any more.</summary>
        void Ask(string id, QuestAction action, float seconds)
        {
            var quest = book.quests.First(q => q.id == id);
            (quest.action, quest.seconds) = (action, seconds);
        }

        [Test]
        public void SurviveTimerResetsWhenStruck()
        {
            Ask("lawyer", QuestAction.Survive, 15f);
            var visitor = Visit("lawyer", 150);
            Run(10f);
            sim.AddButcher(sim.PlayerPosition);
            Run(0.1f);
            Assert.Less(visitor.surviveTime, 0.2f);
            Assert.IsFalse(Done("lawyer"));
        }

        [Test]
        public void EveryDodgeFitsInsideItsVisitorsWait()
        {
            // No visitor asks for it any more, but one can be given the task in the quest book.
            Ask("lawyer", QuestAction.Survive, 20f);
            foreach (var quest in book.quests.Where(q => q.action == QuestAction.Survive))
            {
                Visit(quest.id, 150);
                Run(quest.seconds + 0.3f);
                Assert.IsTrue(Done(quest.id), $"{quest.id}: {quest.seconds}s unhurt is enough");
                Run(1.5f);
            }
        }

        [Test]
        public void SurvivingUnhurtCompletes()
        {
            Ask("lawyer", QuestAction.Survive, 15f);
            var visitor = Visit("lawyer", 150);
            visitor.timer = 20f;
            Run(15.2f);
            Assert.IsTrue(Done("lawyer"));
        }

        [Test]
        public void BeingStruckInFrontOfTheFounder()
        {
            Ask("tech-founder", QuestAction.SurviveAttack, 0f);
            Visit("tech-founder", 100);
            sim.AddButcher(sim.PlayerPosition);
            Run(0.2f);
            Assert.IsTrue(Done("tech-founder"));
        }

        [Test]
        public void PerformingAllFourDirections()
        {
            Ask("schoolteacher", QuestAction.Spin, 0f);
            Visit("schoolteacher", 30);
            Run(0.1f, Vector2.left);
            Run(0.1f, Vector2.right);
            Run(0.1f, Vector2.up);
            Assert.IsFalse(Done("schoolteacher"));
            Run(0.1f, Vector2.down);
            Assert.IsTrue(Done("schoolteacher"));
        }

        [Test]
        public void BlastingTheHesitatingButcherFails()
        {
            Visit("butcher-redemption", 30);
            Run(0.05f);
            sim.Blast();
            Run(4f);
            Assert.IsFalse(Done("butcher-redemption"));
        }

        [Test]
        public void EveryoneWhoStillWaitsCanTurnUp()
        {
            sim.Start();
            var quests = sim.LifeQuests.ToList();
            // All but the filmmaker, who is met on the road, and the two who want an older herd.
            CollectionAssert.AreEquivalent(book.quests.Where(q => q.action != QuestAction.Getaway && q.minLives == 0), quests);
            Assert.AreEqual(QuestAction.Tag, quests[0].action, "the child first");
        }

        [Test]
        public void CompletedQuestsDoNotReturn()
        {
            var progress = new Progress { livesLived = 2 };
            progress.completedQuests.AddRange(book.quests.Skip(3).Select(q => q.id));
            sim = New(progress);
            sim.Start();
            CollectionAssert.AreEquivalent(book.quests.Take(3), sim.LifeQuests);
        }

        [Test]
        public void TheFirstVisitorComesAfterAFewSeconds()
        {
            sim.Start();
            Run(config.childFirstSeconds - 0.3f);
            Assert.IsNull(sim.Visitor);
            Run(0.6f);
            Assert.AreEqual("child-bond", sim.Visitor.quest.id);
        }

        [Test]
        public void LivesAreCountedOnce()
        {
            config.hungerDrain = 100f;
            Run(60f);
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            Assert.AreEqual(1, sim.Progress.livesLived);
        }
    }
}
