using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Forest's visitors' games: the lost piglet, the river's murky water, the lights and the heart.</summary>
    public class ForestGameTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;
        readonly List<string> said = new List<string>();

        static readonly (string id, QuestAction action)[] Games =
        {
            ("sanctuary-founder", QuestAction.Guide), ("env-lawyer", QuestAction.Samples), ("scientist", QuestAction.Lights), ("author", QuestAction.Drawing),
        };

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            config.questIntroSeconds = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            Begin(1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        void Begin(int seed, bool hunters = false)
        {
            var forest = GameConfig.DefaultPlaces().First(p => p.name == "Forest");
            forest.startAge = 0f;
            config.places = new[] { forest };
            sim = new HerdSim(config, new System.Random(seed), book, new Progress()) { HuntersEnabled = hunters };
            dry = new MapGrid(forest.map.Replace(MapGrid.Water, MapGrid.Wall), config.fieldSize);
            sim.PlayerPosition = dry.NearestOpen(sim.PlayerPosition, 10f);
            said.Clear();
            sim.Popped += pop => said.Add(pop.text);
        }

        Visitor Visit(string id)
        {
            Run(0.5f);
            return sim.Visit(book.quests.First(q => q.id == id), sim.Map.NearestOpen(sim.RandomVisitorPoint(), 10f));
        }

        bool Done(string id) => sim.Progress.completedQuests.Contains(id);
        void Run(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, Vector2.zero); }

        MapGrid dry;

        /// <summary>With the piglet: the dry way, over the log.</summary>
        Vector2 Dry(Vector2 goal, float near = 4f) => (goal - sim.PlayerPosition).magnitude < near ? Vector2.zero : dry.Toward(sim.PlayerPosition, dry.NearestOpen(goal, 10f));

        /// <summary>The way a player goes: over the log when the river is between.</summary>
        Vector2 To(Vector2 goal, float near = 4f)
        {
            const float top = 168f, bottom = 216f;
            var at = sim.PlayerPosition;
            bool across = at.y < top && goal.y > bottom || at.y > bottom && goal.y < top || at.y >= top && at.y <= bottom && sim.Map.KindAt(at) == MapGrid.Log && (goal.y < top || goal.y > bottom);
            if (across)
            {
                float mouth = at.y < top ? top - 12f : bottom + 12f, far = goal.y > bottom ? bottom + 14f : top - 14f;
                goal = Mathf.Abs(at.x - 216f) > 14f ? new Vector2(216f, mouth) : new Vector2(216f, far);
                near = 2f;
            }
            return (goal - at).magnitude < near ? Vector2.zero : sim.Map.Toward(at, goal);
        }

        int seen = -1;

        /// <summary>Where a player walks who has understood the game.</summary>
        Vector2 Player(Visitor v)
        {
            switch (v.quest.action)
            {
                case QuestAction.Guide:
                    if (!sim.Piglet.found || sim.Piglet.left) return Dry(sim.Piglet.position, 20f);
                    return (sim.Piglet.position - sim.PlayerPosition).magnitude > 85f ? Vector2.zero : Dry(v.position);
                case QuestAction.Samples:
                    var next = sim.Marks.Where(m => !m.done).OrderBy(m => (m.position - sim.PlayerPosition).magnitude).First();
                    return To(next.position + new Vector2(next.progress > 0f ? 0f : 30f, 0f), 5f);
                case QuestAction.Lights:
                    return sim.LightsAre == LightPhase.Repeat ? To(sim.Stones[sim.Pattern[sim.PatternDone]], 5f) : To(sim.StonesMiddle, 5f);
                default:
                    if (sim.Drawn <= 0f) seen = -1;
                    var (back, on) = sim.LineEnds;
                    if (seen < 0) return To(sim.Marks.OrderBy(m => (m.position - sim.PlayerPosition).magnitude).First().position, 2f);
                    return To(sim.Marks[on].position, 2f);
            }
        }

        float Play(string id, System.Func<Visitor, Vector2> player)
        {
            var v = Visit(id);
            for (int step = 0; step < 1800; step++)
            {
                if (Done(id)) return step * 0.05f;
                if (sim.Visitor == null || v.leaving) return -1f;
                sim.Step(0.05f, player(v));
                if (v.quest.action == QuestAction.Drawing && sim.Drawn > 0f) seen = 1;
                if (sim.Piglet != null) Assert.AreNotEqual(MapGrid.Water, sim.Map.KindAt(sim.Piglet.position), "the piglet stays out of the river");
            }
            return -1f;
        }

        [Test]
        public void EveryForestVisitorHasAGameOfTheirOwn()
        {
            foreach (var (id, action) in Games)
            {
                Assert.AreEqual(action, book.quests.First(q => q.id == id).action, id);
                Assert.IsTrue(HerdSim.IsGame(action), id);
                Assert.AreEqual(config.forestGameSeconds, Visit(id).duration, 0.01f, id);
            }
        }

        [Test]
        public void AnOrdinaryPlayerWinsEachGameWithTimeToSpare()
        {
            foreach (var (id, _) in Games)
            {
                var took = new List<float>();
                for (int seed = 1; seed <= 24; seed++) { Begin(seed); took.Add(Play(id, Player)); }
                var won = took.Where(t => t >= 0f).OrderBy(t => t).ToList();
                Debug.Log($"GAME {id}: {won.Count} of 24, {(won.Count > 0 ? $"{won[0]:0} / {won[won.Count / 2]:0} / {won[won.Count - 1]:0} s" : "-")}");
                Assert.GreaterOrEqual(won.Count, 23, id);
                Assert.Less(won[won.Count / 2], config.forestGameSeconds * 0.75f, id + " with time to spare");
                Assert.Greater(won[0], 4f, id + " is not won by accident");
            }
        }

        [Test]
        public void StandingStillWinsNothing()
        {
            foreach (var (id, _) in Games)
                for (int seed = 1; seed <= 4; seed++)
                {
                    Begin(seed);
                    Assert.AreEqual(-1f, Play(id, v => Vector2.zero), id);
                }
        }

        [Test]
        public void ThePigletWaitsWhenSheIsLeftBehindAndAnOinkCallsHer()
        {
            var v = Visit("sanctuary-founder");
            Assert.That(sim.Map.Walk(sim.Piglet.position, v.position), Is.GreaterThan(120f));
            var start = sim.Piglet.position;
            Run(1f);
            Assert.AreEqual(start, sim.Piglet.position, "lost, she stays where she is");
            sim.PlayerPosition = sim.Map.NearestOpen(start + new Vector2(20f, 0f), 10f);
            Run(0.1f);
            Assert.IsTrue(sim.Piglet.found);
            sim.PlayerPosition = sim.Map.NearestOpen(start + new Vector2(start.x > 240f ? -130f : 130f, 0f), 10f);
            Run(0.3f);
            Assert.IsTrue(sim.Piglet.left);
            Assert.IsTrue(said.Contains("Wait for me!"));
            Assert.Less((sim.Piglet.position - start).magnitude, 15f);
            Assert.AreEqual(sim.Piglet.position, sim.NextGoal.Value, "the arrow leads back to her");
            Assert.IsTrue(sim.Blast());
            Run(0.5f);
            Assert.IsFalse(sim.Piglet.left);
            Assert.Greater((sim.Piglet.position - start).magnitude, 20f, "the Oink gave her courage");
        }

        [Test]
        public void ThePigletKeepsStillWhileAHunterLooks()
        {
            Begin(3, hunters: true);
            Visit("sanctuary-founder");
            var hunter = sim.AddStandHunter(sim.Map.SquaresOf(MapGrid.Stand).First());
            sim.PlayerPosition = hunter.position + hunter.facing * 70f;
            sim.Piglet.found = true;
            sim.Piglet.position = sim.PlayerPosition - hunter.facing.normalized * 45f;
            Run(0.2f);
            if (!hunter.sees) Assert.Inconclusive("he doesn't see her from here");
            Assert.IsTrue(sim.Piglet.scared);
            Assert.AreEqual(Vector2.zero, sim.Piglet.run);
        }

        [Test]
        public void TheMurkyWaterDriftsAndOnlyCountsInTheRiver()
        {
            var v = Visit("env-lawyer");
            Assert.AreEqual(MapGrid.Floor, sim.Map.KindAt(v.position), "the lawyer waits on the bank");
            Assert.Less(Mathf.Abs(v.position.y - sim.RiverMiddle), 70f);
            var mark = sim.Marks.First(m => m.position.x > 60f && m.position.x < 140f || m.position.x > 260f && m.position.x < 380f);
            float was = mark.position.x;
            Run(0.5f);
            Assert.AreEqual(config.murkSpeed * 0.5f, mark.position.x - was, 0.5f);
            sim.PlayerPosition = new Vector2(mark.position.x, sim.RiverMiddle - 25f);
            Run(0.3f);
            Assert.AreEqual(0f, mark.progress, "not from the bank");
            for (int i = 0; i < 6; i++) { sim.PlayerPosition = mark.position; Run(0.05f); }
            float some = mark.progress;
            Assert.Greater(some, 0f);
            sim.PlayerPosition = new Vector2(mark.position.x, sim.RiverMiddle + 120f);
            Run(1f);
            Assert.AreEqual(some, mark.progress, 0.001f, "what is in the bottle stays in it");
            for (int i = 0; i < 40 && !mark.done; i++) { sim.PlayerPosition = mark.position; Run(0.05f); }
            Assert.IsTrue(mark.done);
            Assert.AreEqual(1, v.count);
        }

        [Test]
        public void TheLightsMustBeRepeatedInOrderAndAWrongOneShowsThemAgain()
        {
            var v = Visit("scientist");
            var rang = new List<int>();
            sim.StoneRang += rang.Add;
            var middle = sim.StonesMiddle;
            sim.PlayerPosition = middle;
            for (int i = 0; i < 200 && sim.LightsAre != LightPhase.Repeat; i++) Run(0.05f);
            CollectionAssert.AreEqual(sim.Pattern, rang, "every light is shown, each with its note");
            Assert.AreEqual(2, sim.Pattern.Count);
            Assert.AreNotEqual(sim.Pattern[0], sim.Pattern[1]);
            var pattern = sim.Pattern.ToList();
            sim.PlayerPosition = sim.Stones[pattern[1]];
            Run(0.15f);
            Assert.AreEqual(LightPhase.Repeat, sim.LightsAre, "running across one is no choice");
            Run(0.3f);
            Assert.AreEqual(LightPhase.Wrong, sim.LightsAre);
            sim.PlayerPosition = middle;
            for (int i = 0; i < 200 && sim.LightsAre != LightPhase.Repeat; i++) Run(0.05f);
            CollectionAssert.AreEqual(pattern, sim.Pattern, "the same again");
            foreach (int stone in pattern) { sim.PlayerPosition = sim.Stones[stone]; Run(0.5f); }
            Assert.AreEqual(1, v.count);
            Run(1f);
            Assert.AreEqual(3, sim.Pattern.Count, "one longer");
        }

        [Test]
        public void TheStonesStandClearAndTheScientistHidesNone()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                Begin(seed);
                var v = Visit("scientist");
                foreach (var stone in sim.Stones)
                {
                    Assert.IsTrue(sim.Map.Fits(stone, 10f) && sim.Map.KindAt(stone) == MapGrid.Floor, $"seed {seed}");
                    Assert.Greater((stone - v.position).magnitude, 40f, $"seed {seed}");
                    foreach (var other in sim.Stones) Assert.IsTrue(other == stone || (other - stone).magnitude > 45f, $"seed {seed}");
                }
            }
        }

        [Test]
        public void TheHeartCanBeWalkedAllTheWayRound()
        {
            var v = Visit("author");
            Assert.AreEqual(config.heartDots, sim.Marks.Count);
            Assert.Greater(sim.HeartSize.y, 75f, "a big one");
            var steps = Enumerable.Range(0, sim.Marks.Count).Select(i => (sim.Marks[i].position - sim.Marks[(i + 1) % sim.Marks.Count].position).magnitude).ToList();
            Assert.Less(steps.Max(), 30f, "the dots are evenly set");
            foreach (var mark in sim.Marks) Assert.IsTrue(sim.Map.Fits(mark.position, 9.9f) && sim.Map.KindAt(mark.position) != MapGrid.Water);
            // Across it, far from the line's ends, nothing is drawn.
            sim.PlayerPosition = sim.Marks[3].position;
            Run(0.1f);
            float drawn = sim.Drawn;
            Assert.Greater(drawn, 0f);
            sim.PlayerPosition = sim.Marks[16].position;
            Run(0.1f);
            Assert.AreEqual(drawn, sim.Drawn);
            Assert.AreEqual(0, v.count);
        }

        [Test]
        public void TheGamesAreDrawn()
        {
            var views = new GameObject("Views").AddComponent<QuestGameViews>();
            try
            {
                views.Init(config.fieldSize);
                foreach (var (id, _) in Games)
                {
                    Visit(id);
                    for (int i = 0; i < 60; i++) { sim.Step(0.05f, Player(sim.Visitor)); views.Sync(sim); }
                    Assert.Greater(views.GetComponentsInChildren<SpriteRenderer>().Count(r => r.enabled && r.sprite != null), 1, id);
                    Assert.IsNotNull(QuestCues.Icon(book.quests.First(q => q.id == id).action), id);
                }
            }
            finally { Object.DestroyImmediate(views.gameObject); }
        }
    }
}
