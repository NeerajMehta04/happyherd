using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Town's visitors' games: each can be won by an ordinary player with time to spare, and none by standing about.</summary>
    public class TownGameTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;
        readonly List<string> said = new List<string>();

        static readonly (string id, QuestAction action)[] Games =
        {
            ("tech-founder", QuestAction.Race), ("lawyer", QuestAction.Sniff), ("ballot-organizer", QuestAction.Votes),
            ("corp-ethics", QuestAction.WalkAlong), ("politician", QuestAction.Posters), ("butcher-redemption", QuestAction.Creep),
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

        void Begin(int seed)
        {
            var town = GameConfig.DefaultPlaces()[2];
            town.startAge = 0f;
            config.places = new[] { town };
            sim = new HerdSim(config, new System.Random(seed), book, new Progress()) { HuntersEnabled = false };
            said.Clear();
            sim.Popped += pop => said.Add(pop.text);
        }

        /// <summary>A visitor comes to a street that has been busy for a while.</summary>
        Visitor Visit(string id, float after = 12f)
        {
            Run(after);
            return sim.Visit(book.quests.First(q => q.id == id), sim.Map.NearestOpen(sim.RandomVisitorPoint(), 8f));
        }

        bool Done(string id) => sim.Progress.completedQuests.Contains(id);

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        /// <summary>Plays one step of a game the way a player would. Returns where she walks.</summary>
        Vector2 Player(Visitor v, ref Vector2 heading, ref float smelt, int step)
        {
            Vector2 To(Vector2 goal) => (goal - sim.PlayerPosition).magnitude < 5f ? Vector2.zero : sim.Map.Toward(sim.PlayerPosition, goal);
            switch (v.quest.action)
            {
                case QuestAction.Race:
                case QuestAction.Posters:
                case QuestAction.Votes: return To(sim.NextGoal.Value);
                case QuestAction.WalkAlong: return (v.position - sim.PlayerPosition).magnitude < 45f ? Vector2.zero : To(v.position);
                case QuestAction.Creep: return sim.EyesOpen && config.eyesOpenSeconds - v.eyesFor > 0.25f ? Vector2.zero : To(v.position);   // a quarter of a second late
                default:
                    // Only her nose: on while it gets warmer, another way when it gets colder or she stands at a wall.
                    foreach (var mark in sim.Marks) if (sim.Peeks(mark)) return To(mark.position);
                    if (step % 8 != 0) return heading;
                    if (sim.Scent <= smelt + 0.004f)
                        for (int turn = 0; turn < 8; turn++)
                        {
                            heading = Quaternion.Euler(0f, 0f, turn == 0 ? step % 16 == 0 ? 90f : 135f : 45f) * heading;
                            var to = sim.PlayerPosition + heading * 40f;
                            if (to.x > 34f && to.y > 34f && to.x < 446f && to.y < 446f && sim.Map.ClearToWalk(sim.PlayerPosition, to, 8f)) break;   // she can see a wall
                        }
                    smelt = sim.Scent;
                    return heading;
            }
        }

        /// <summary>Plays a whole game; the seconds it took, or -1 if the visitor left first.</summary>
        float Play(string id)
        {
            var v = Visit(id);
            Vector2 heading = Vector2.right;
            float smelt = 0f;
            for (int step = 0; step < 2400; step++)
            {
                if (Done(id)) return step * 0.05f;
                if (sim.Visitor == null || v.leaving) return -1f;
                sim.Step(0.05f, Player(v, ref heading, ref smelt, step));
            }
            return -1f;
        }

        [Test]
        public void EveryTownVisitorHasAGameOfTheirOwn()
        {
            foreach (var (id, action) in Games)
            {
                Assert.AreEqual(action, book.quests.First(q => q.id == id).action, id);
                Assert.IsTrue(HerdSim.IsGame(action), id);
            }
        }

        [Test]
        public void AnOrdinaryPlayerWinsEachGameWithTimeToSpare()
        {
            foreach (var (id, action) in Games)
            {
                var took = new List<float>();
                for (int seed = 1; seed <= 24; seed++) { Begin(seed); took.Add(Play(id)); }
                var won = took.Where(t => t >= 0f).OrderBy(t => t).ToList();
                Debug.Log($"GAME {id}: {won.Count} of 24, {(won.Count > 0 ? $"{won[0]:0} / {won[won.Count / 2]:0} / {won[won.Count - 1]:0} s" : "-")}");
                Assert.GreaterOrEqual(won.Count, action == QuestAction.Sniff ? 16 : 22, id + " can be won nearly every time");
                Assert.Less(won[won.Count / 2], config.townGameSeconds * 0.72f, id + " with time to spare");
                Assert.Greater(won[0], 3f, id + " is not won by accident");
            }
        }

        [Test]
        public void VisitorsStandWhereTheyCanBeSeen()
        {
            int open = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                Begin(seed);
                for (int i = 0; i < 30; i++) if (!sim.OutOfSight(sim.Map.NearestOpen(sim.RandomVisitorPoint(), 8f))) open++;
            }
            Assert.Greater(open, 45, "24 tries nearly always find such a spot");
            Begin(2);
            Assert.IsTrue(sim.OutOfSight(new Vector2(96f, 140f)), "in the butcher's queue");
            Assert.IsTrue(sim.OutOfSight(new Vector2(330f, 180f)), "behind a planter");
        }

        [Test]
        public void StandingStillWinsNothing()
        {
            foreach (var (id, _) in Games)
            {
                Begin(3);
                Visit(id, 1f);
                sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(60f, 60f), 8f);
                Run(config.townGameSeconds + 2f);
                Assert.IsFalse(Done(id), id);
            }
        }

        [Test]
        public void EverythingAGameAsksForCanBeReached()
        {
            for (int seed = 1; seed <= 20; seed++)
                foreach (var (id, _) in Games)
                {
                    Begin(seed);
                    var v = Visit(id, 0.1f);
                    var start = sim.PlayerPosition;
                    foreach (var spot in sim.Marks.Select(m => m.position).Append(v.position))
                    {
                        sim.PlayerPosition = start;
                        float gap = 0f;
                        for (int i = 0; i < 400 && (gap = (spot - sim.PlayerPosition).magnitude) > 20f; i++)
                            sim.PlayerPosition = sim.Map.Slide(sim.PlayerPosition, sim.PlayerPosition + sim.Map.Toward(sim.PlayerPosition, spot) * 6f, 8f);
                        Assert.LessOrEqual(gap, 20f, $"{id}: {spot}, seed {seed}");
                    }
                }
        }

        [Test]
        public void TheRobotWaitsForHerAndStartsAgainIfItWins()
        {
            Visit("tech-founder");
            var start = sim.Robot;
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(240f, 60f), 8f);
            Run(2f);
            Assert.AreEqual(start, sim.Robot, "the race begins when she is there");
            sim.PlayerPosition = start;
            Run(0.2f);
            Assert.IsTrue(sim.Racing);
            Run(1f);
            Assert.Greater((sim.Robot - start).magnitude, 40f);
            for (int i = 0; i < 400 && sim.Racing; i++) Run(0.05f);
            CollectionAssert.Contains(said, "The robot won! Again!");
            Assert.AreEqual(0, sim.Visitor.count);
            Assert.AreEqual(start, sim.Robot);
            Assert.IsFalse(Done("tech-founder"));
        }

        [Test]
        public void OnlyHerNoseKnowsWhereTheFilesAre()
        {
            Visit("lawyer");
            Assert.AreEqual(3, sim.Marks.Count);
            Assert.IsNull(sim.NextGoal, "no arrow gives them away");
            sim.Marks[1].done = sim.Marks[2].done = true;
            var side = new Vector2(sim.Marks[0].position.x > 240f ? -1f : 1f, 0f);
            sim.PlayerPosition = sim.Marks[0].position + side * 90f;
            Run(0.05f);
            float far = sim.Scent;
            Assert.IsFalse(sim.Peeks(sim.Marks[0]));
            sim.PlayerPosition = sim.Marks[0].position + side * 34f;
            Run(0.05f);
            Assert.Greater(sim.Scent, far, "warmer");
            Assert.IsTrue(sim.Peeks(sim.Marks[0]), "right beside it a corner shows");
            sim.PlayerPosition = sim.Marks[0].position;
            Run(0.1f);
            Assert.IsTrue(sim.Marks[0].done);
        }

        [Test]
        public void EachPersonVotesOnce()
        {
            var v = Visit("ballot-organizer");
            Assert.GreaterOrEqual(sim.Townspeople.Count, 1);
            var person = sim.Townspeople[0];
            sim.PlayerPosition = person.position;
            Run(0.5f);
            Assert.AreEqual(0, v.count, "it takes a moment");
            for (int i = 0; i < 40 && !person.voted; i++) { sim.PlayerPosition = person.position; Run(0.05f); }
            Assert.IsTrue(person.voted);
            int votes = sim.Townspeople.Count(p => p.voted);
            Assert.AreEqual(votes, v.count);
            Assert.AreEqual(5, sim.QuestGameCount);
        }

        [Test]
        public void TheExecWaitsForHer()
        {
            var v = Visit("corp-ethics");
            var from = v.position;
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(from.x > 240f ? 60f : 420f, from.y > 240f ? 60f : 420f), 8f);
            Run(2f);
            Assert.AreEqual(from, v.position);
            sim.PlayerPosition = sim.Map.NearestOpen(from, 8f);
            Run(1f);
            Assert.Greater((v.position - from).magnitude, 30f);
        }

        [Test]
        public void TheExecNeverStartsUnderTheSignpost()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                Begin(seed);
                Assert.Greater((Visit("corp-ethics", 0.1f).position - sim.Place.roadOut).magnitude, 80f, $"seed {seed}");
            }
        }

        [Test]
        public void HeSeesHerMoveOnlyWhileHisEyesAreOpen()
        {
            var v = Visit("butcher-redemption");
            sim.PlayerPosition = sim.Map.NearestOpen(v.position + new Vector2(v.position.x > 240f ? -90f : 90f, 0f), 8f);
            Assert.IsTrue(sim.Tiptoe);
            (v.eyes, v.eyesFor) = (2, config.eyesOpenSeconds);
            Run(config.eyesOpenSeconds - 0.2f);
            CollectionAssert.DoesNotContain(said, "He saw you move!", "she keeps still");
            (v.eyes, v.eyesFor) = (2, config.eyesOpenSeconds);
            float gap = (v.position - sim.PlayerPosition).magnitude;
            Run(0.2f, Vector2.up);
            CollectionAssert.DoesNotContain(said, "He saw you move!", "a moment to let go");
            Run(0.3f, Vector2.up);
            CollectionAssert.Contains(said, "He saw you move!");
            Assert.Greater((v.position - sim.PlayerPosition).magnitude, gap, "he backs away");
            Assert.IsFalse(v.leaving, "but she may try again");
        }

        [Test]
        public void AnOinkFrightensTheHesitatingButcherAway()
        {
            var v = Visit("butcher-redemption");
            sim.PlayerPosition = sim.Map.NearestOpen(v.position + new Vector2(0f, 60f), 8f);
            sim.Blast();
            Assert.IsTrue(v.leaving);
            Assert.IsFalse(Done("butcher-redemption"));
        }
    }
}
