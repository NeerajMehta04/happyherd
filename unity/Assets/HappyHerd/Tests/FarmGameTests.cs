using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Farm's visitors' games: the photo frame, the chef's card and the apple under the bucket.</summary>
    public class FarmGameTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;
        readonly List<string> said = new List<string>();

        static readonly (string id, QuestAction action)[] Games =
            { ("photographer", QuestAction.Photos), ("chef", QuestAction.Recipe), ("schoolteacher", QuestAction.Buckets) };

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
            var farm = GameConfig.DefaultPlaces()[1];
            farm.startAge = 0f;
            config.places = new[] { farm };
            sim = new HerdSim(config, new System.Random(seed), book, new Progress()) { HuntersEnabled = false };
            said.Clear();
            sim.Popped += pop => said.Add(pop.text);
            Assert.AreEqual("Farm", sim.Place.name);
        }

        Visitor Visit(string id)
        {
            Run(0.5f);
            return sim.Visit(book.quests.First(q => q.id == id), sim.Map.NearestOpen(sim.RandomVisitorPoint(), 8f));
        }

        bool Done(string id) => sim.Progress.completedQuests.Contains(id);
        void Run(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, Vector2.zero); }

        Vector2 To(Vector2 goal, float near = 4f) => (goal - sim.PlayerPosition).magnitude < near ? Vector2.zero : sim.Map.Toward(sim.PlayerPosition, goal);

        /// <summary>Where a player walks who has understood the game.</summary>
        Vector2 Player(Visitor v) => v.quest.action switch
        {
            QuestAction.Photos => To(sim.Frame, 14f),
            QuestAction.Recipe => sim.CarriesVegetable ? To(v.position) : v.count < 3 ? To(sim.Marks.First(m => m.kind == sim.Card[v.count]).position) : Vector2.zero,
            _ => sim.BucketsAre == HerdSim.BucketPhase.Pick ? To(sim.Buckets[sim.AppleUnder], 6f) : To(sim.NextGoal.Value + new Vector2(0f, 48f), 8f),
        };

        float Play(string id, System.Func<Visitor, Vector2> player)
        {
            var v = Visit(id);
            for (int step = 0; step < 1600; step++)
            {
                if (Done(id)) return step * 0.05f;
                if (sim.Visitor == null || v.leaving) return -1f;
                sim.Step(0.05f, player(v));
            }
            return -1f;
        }

        [Test]
        public void EveryFarmVisitorHasAGameOfTheirOwn()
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
            foreach (var (id, _) in Games)
            {
                var took = new List<float>();
                for (int seed = 1; seed <= 24; seed++) { Begin(seed); took.Add(Play(id, Player)); }
                var won = took.Where(t => t >= 0f).OrderBy(t => t).ToList();
                Debug.Log($"GAME {id}: {won.Count} of 24, {(won.Count > 0 ? $"{won[0]:0} / {won[won.Count / 2]:0} / {won[won.Count - 1]:0} s" : "-")}");
                Assert.GreaterOrEqual(won.Count, 23, id);
                Assert.Less(won[won.Count / 2], config.farmGameSeconds * 0.75f, id + " with time to spare");
                Assert.Greater(won[0], 5f, id + " is not won by accident");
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
        public void TheFrameOnlyCountsWhileSheIsInIt()
        {
            var v = Visit("photographer");
            for (int i = 0; i < 200 && sim.FrameGlides; i++) Run(0.05f);
            Assert.IsFalse(sim.FrameGlides);
            sim.PlayerPosition = sim.Frame;
            Run(0.5f);
            Assert.Greater(v.holdTime, 0.3f);
            float held = v.holdTime;
            sim.PlayerPosition = sim.Frame + new Vector2(sim.Frame.x > 240f ? -90f : 90f, 0f);
            Run(0.3f);
            Assert.Less(v.holdTime, held);
            Assert.AreEqual(0, v.count);
        }

        [Test]
        public void AWrongVegetableHopsAwayAndTheRightOneIsNamed()
        {
            var v = Visit("chef");
            Assert.AreEqual(5, sim.Marks.Count);
            Assert.AreEqual(5, sim.Marks.Select(m => m.kind).Distinct().Count());
            Assert.AreEqual(3, sim.Card.Distinct().Count());
            var wrong = sim.Marks.First(m => m.kind == sim.Card[1]);
            var was = wrong.position;
            sim.PlayerPosition = was;
            Run(0.05f);
            Assert.AreEqual(0, v.count);
            Assert.IsFalse(wrong.done);
            Assert.Greater((wrong.position - was).magnitude, 40f);
            Assert.IsTrue(said.Any(s => s.StartsWith("First the ")));
            sim.PlayerPosition = sim.Marks.First(m => m.kind == sim.Card[0]).position;
            Run(0.05f);
            Assert.IsTrue(sim.CarriesVegetable);
            Assert.AreEqual(0, v.count, "the chef has not got it yet");
            Assert.AreEqual(v.position, sim.NextGoal.Value);
            sim.PlayerPosition = v.position;
            Run(0.05f);
            Assert.AreEqual(1, v.count);
        }

        [Test]
        public void TheVegetablesAreDrawn()
        {
            foreach (var name in HerdSim.Vegetables) Assert.IsNotNull(Resources.Load<Texture2D>("Food/" + name), name);
        }

        [Test]
        public void TheAppleMovesWithItsBucketAndAWrongGuessShowsIt()
        {
            var v = Visit("schoolteacher");
            Assert.Less(Mathf.Abs(sim.Buckets[0].y - sim.Buckets[2].y), 0.1f, "a row");
            sim.PlayerPosition = sim.Map.NearestOpen(sim.Buckets[1] + new Vector2(0f, 48f), 8f);
            int apple = sim.AppleUnder;
            for (int i = 0; i < 400 && sim.BucketsAre != HerdSim.BucketPhase.Pick; i++) Run(0.05f);
            Assert.AreEqual(apple, sim.AppleUnder, "it stays under its bucket");
            int wrong = (apple + 1) % 3;
            sim.PlayerPosition = sim.Buckets[wrong];
            Run(0.2f);
            Assert.AreEqual(HerdSim.BucketPhase.Pick, sim.BucketsAre, "walking past one is no choice");
            Run(0.4f);
            Assert.AreEqual(HerdSim.BucketPhase.Reveal, sim.BucketsAre);
            Assert.AreEqual(0, v.count);
            Assert.Greater(sim.BucketLift(apple), 0.5f, "she sees where it was");
            Run(1.2f);
            Assert.AreEqual(HerdSim.BucketPhase.Show, sim.BucketsAre, "and they go again");
            Assert.IsFalse(v.leaving);
        }

        [Test]
        public void TheTeacherWaitsUntilSheIsThereToWatch()
        {
            Visit("schoolteacher");
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(sim.Buckets[1].x > 240f ? 60f : 420f, sim.Buckets[1].y > 240f ? 60f : 420f), 8f);
            Run(4f);
            Assert.AreEqual(HerdSim.BucketPhase.Show, sim.BucketsAre);
        }

        [Test]
        public void TheBucketsStandClearAndNoFoodLiesAmongThem()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                Begin(seed);
                var v = Visit("schoolteacher");
                foreach (var bucket in sim.Buckets)
                {
                    Assert.IsTrue(sim.Map.Fits(bucket, 10f) && !sim.IsMud(bucket), $"seed {seed}");
                    Assert.IsFalse(sim.ByTheTruck(bucket), $"seed {seed}: under the truck's sign");
                    Assert.That(bucket.x, Is.InRange(44f, 436f));
                    foreach (var food in sim.Foods) Assert.Greater((food.position - bucket).magnitude, 30f, $"seed {seed}");
                }
                Assert.AreEqual(62f, sim.Buckets[1].y - v.position.y, 1f);
            }
        }
    }
}
