using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Shed visitors' little games: lead the camera, Oink on cue and fetch the papers.</summary>
    public class QuestGameTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;
        readonly List<string> said = new List<string>();

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            config.questIntroSeconds = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            sim = new HerdSim(config, new System.Random(1), book, new Progress()) { HuntersEnabled = false };
            said.Clear();
            sim.Popped += pop => said.Add(pop.text);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        Visitor Visit(string id, Vector2 at) => sim.Visit(book.quests.First(q => q.id == id), at);
        bool Done(string id) => sim.Progress.completedQuests.Contains(id);
        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        /// <summary>Walks her there, round the walls, as a player would. Returns the seconds it took.</summary>
        float WalkTo(Vector2 goal, float within, float atMost = 20f)
        {
            float t = 0f;
            for (; t < atMost && (sim.PlayerPosition - goal).magnitude > within && sim.Visitor != null && !sim.Visitor.leaving; t += 0.05f)
            {
                var way = sim.Map.Toward(sim.PlayerPosition, goal);
                // Straight along the way, not only in eight directions, or she can snag on a crate's corner.
                sim.Step(0.05f, way.x != 0f && way.y != 0f ? way / 0.707f : way);
            }
            return t;
        }

        [Test]
        public void TheShedsVisitorsEachAskForSomethingDifferent()
        {
            var shed = book.quests.Where(q => config.PlaceIndexAt(q.age) == 0).Select(q => q.action).ToArray();
            CollectionAssert.AreEquivalent(new[] { QuestAction.LeadCamera, QuestAction.Approach, QuestAction.OinkOnCue, QuestAction.Fetch }, shed);
        }

        [Test]
        public void TheInvestigatorFollowsHerAndFilmsThreeCrates()
        {
            var v = Visit("investigator", new Vector2(216f, 220f));
            Assert.AreEqual(4, sim.Marks.Count, "every crate can be filmed");
            sim.PlayerPosition = new Vector2(216f, 290f);
            Run(1.5f);
            Assert.Less((v.position - sim.PlayerPosition).magnitude, 45f, "they follow her");
            Assert.IsTrue(v.Arrived, "and their wait goes on");
            float spent = 1.5f;
            foreach (var mark in sim.Marks.ToList())
            {
                if (v.leaving) break;
                spent += WalkTo(mark.position + new Vector2(0f, 30f), 14f);
                for (int i = 0; i < 80 && !mark.done && !v.leaving; i++) { sim.Step(0.05f, Vector2.zero); spent += 0.05f; }
            }
            Assert.IsTrue(Done("investigator"));
            Assert.Less(spent, config.questGameSeconds * 0.75f, "with time to spare");
        }

        [Test]
        public void TheCameraStaysHiddenWhileTheFarmerHasSeenHer()
        {
            Visit("investigator", new Vector2(132f, 216f));
            sim.PlayerPosition = new Vector2(132f, 216f);
            var farmer = sim.AddFarmer(new Vector2(396f, 400f));
            farmer.state = HunterState.Chasing;
            sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.CameraHidden);
            Assert.AreEqual(0f, sim.Marks.Max(m => m.progress), "nothing is filmed");
            farmer.state = HunterState.Fleeing;
            Run(0.3f);
            Assert.Greater(sim.Marks.Max(m => m.progress), 0f, "it films again once he has gone");
        }

        [Test]
        public void ThreeOinksOnGoldMakeTheFrontPage()
        {
            var v = Visit("journalist", new Vector2(240f, 216f));
            sim.PlayerPosition = new Vector2(240f, 290f);
            float seconds = 0f;
            for (int i = 0; i < 600 && !v.leaving; i++)
            {
                if (sim.CueGold) Assert.IsTrue(sim.Blast());
                sim.Step(0.05f, Vector2.zero);
                seconds += 0.05f;
            }
            Assert.IsTrue(Done("journalist"));
            Assert.Less(seconds, 10f);
            Assert.AreEqual(0f, sim.BlastCooldown, "her real Oink Blast is not used up");
        }

        [Test]
        public void AnOinkAtTheWrongTimeMissesThatRingOnly()
        {
            var v = Visit("journalist", new Vector2(240f, 216f));
            sim.PlayerPosition = new Vector2(240f, 290f);
            Run(0.3f);
            Assert.IsTrue(sim.Blast());
            CollectionAssert.Contains(said, "Too soon!");
            Run(config.cueCloseSeconds - 0.3f);
            Assert.IsFalse(sim.CueGold, "this ring is spent, so tapping all the time does not work");
            Assert.IsFalse(sim.Blast());
            Assert.AreEqual(0, v.count);
            for (int i = 0; i < 100 && !sim.CueGold; i++) sim.Step(0.05f, Vector2.zero);
            sim.Blast();
            Assert.AreEqual(1, v.count, "the next ring counts");
        }

        [Test]
        public void ThePapersAreFetchedAndBroughtBack()
        {
            var at = new Vector2(240f, 216f);
            var v = Visit("whistleblower", at);
            sim.PlayerPosition = at;
            Assert.AreEqual(3, sim.Marks.Count);
            foreach (var mark in sim.Marks)
            {
                Assert.IsTrue(sim.Map.Fits(mark.position, 8f), "not inside a wall");
                Assert.Greater((mark.position - at).magnitude, HerdSim.Reach(QuestAction.Fetch), "she has to go and get it");
            }
            float spent = 0f;
            foreach (var mark in sim.Marks.ToList()) spent += WalkTo(mark.position, 20f);
            // Passing them on the way hands over what she has so far.
            Assert.AreEqual(3, v.carrying + v.count);
            Assert.Greater(v.carrying, 0);
            Assert.IsFalse(Done("whistleblower"), "not until they are brought back");
            Assert.AreEqual(v.position, sim.NextGoal.Value, "the arrow points back to them");
            spent += WalkTo(v.position, 50f);
            Run(0.1f);
            Assert.IsTrue(Done("whistleblower"));
            Assert.Less(spent, config.questGameSeconds * 0.75f, "with time to spare");
        }

        [Test]
        public void AFarmerWhoGrabsHerMakesHerDropThePapers()
        {
            var v = Visit("whistleblower", new Vector2(240f, 216f));
            sim.PlayerPosition = sim.Marks[0].position;
            Run(0.05f);
            Assert.AreEqual(1, v.carrying);
            var farmer = sim.AddFarmer(sim.PlayerPosition);
            farmer.state = HunterState.Chasing;
            Run(0.05f);
            Assert.AreEqual(1, sim.BabiesTaken);
            Assert.AreEqual(0, v.carrying);
            Assert.IsTrue(sim.Marks.All(m => !m.done), "it lies on the floor again");
            CollectionAssert.Contains(said, "Papers dropped!");
        }

        [Test]
        public void TheGamesFitBetweenTheShedsVisitors()
        {
            // Even when she fails one, its wait is over before the next visitor's half year of patience is.
            var ages = book.quests.Where(q => config.PlaceIndexAt(q.age) == 0).Select(q => q.age).OrderBy(a => a).ToArray();
            float year = config.dayLength * config.daysPerYear, clock = ages[0] * year;
            float walk = config.visitorWalkIn / config.visitorWalkSpeed;
            foreach (var age in ages)
            {
                Assert.Less(clock, (age + 0.5f) * year, $"the visitor of age {age} still comes");
                clock = Mathf.Max(clock, age * year) + walk + config.questIntroSeconds + config.questGameSeconds + 1.2f;
            }
        }

        [Test]
        public void TheGamesAreDrawn()
        {
            var views = new GameObject("Views").AddComponent<QuestGameViews>();
            try
            {
                views.Init(config.fieldSize);
                Assert.AreEqual(1f, QuestGameViews.RingScale(1f), 0.001f, "the ring closes onto its mark");
                foreach (var id in new[] { "investigator", "journalist", "whistleblower" })
                {
                    Visit(id, new Vector2(240f, 216f));
                    views.Sync(sim);
                    Assert.Greater(views.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled && r.sprite != null), 3, id);
                }
                views.Clear();
                Assert.AreEqual(0, views.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled));
            }
            finally { Object.DestroyImmediate(views.gameObject); }
        }
    }
}
