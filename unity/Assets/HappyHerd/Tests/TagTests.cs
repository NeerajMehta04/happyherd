using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The start of a life: the child comes first and plays tag, and no hunter comes meanwhile.</summary>
    public class TagTests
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
            sim = New(new Progress());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(Progress progress, int seed = 1, bool hunters = false)
        {
            var made = new HerdSim(config, new System.Random(seed), book, progress) { HuntersEnabled = hunters };
            said.Clear();
            made.Popped += pop => said.Add(pop.text);
            return made;
        }

        Visitor Play(Vector2 at) => sim.Visit(book.quests.First(q => q.id == "child-bond"), at);

        /// <summary>A player with arrow keys or a thumb: eight directions, straight at the child, a little late.</summary>
        static Vector2 Keys(Vector2 way) => new Vector2(Mathf.Abs(way.x) > 12f ? Mathf.Sign(way.x) : 0f, Mathf.Abs(way.y) > 12f ? Mathf.Sign(way.y) : 0f);

        float Chase(Visitor v, float atMost = 40f)
        {
            float t = 0f;
            var seen = new Queue<Vector2>();
            for (; t < atMost && !v.leaving; t += 0.05f)
            {
                seen.Enqueue(v.position);
                var target = seen.Count > 5 ? seen.Dequeue() : seen.Peek();   // a quarter of a second behind
                sim.Step(0.05f, Keys(target - sim.PlayerPosition));
            }
            return t;
        }

        [Test]
        public void AChildWhoArrivesRightByTheFenceStillRuns()
        {
            foreach (var corner in new[] { new Vector2(36f, 420f), new Vector2(444f, 444f), new Vector2(240f, 36f) })
            {
                sim = New(new Progress());
                var child = Play(corner);
                var middle = Vector2.one * (config.fieldSize / 2f);
                sim.PlayerPosition = corner + (middle - corner).normalized * 60f;
                for (float t = 0f; t < 2f; t += 0.05f) sim.Step(0.05f, Vector2.zero);
                Assert.Greater((child.position - corner).magnitude, 40f, "off they go");
                Assert.That(child.position.x, Is.InRange(config.fenceMargin, config.fieldSize - config.fenceMargin), "inside the fence");
                Assert.That(child.position.y, Is.InRange(config.fenceMargin, config.fieldSize - config.fenceMargin), "inside the fence");
            }
        }

        [Test]
        public void InWinterNoVisitorArrivesPinnedBetweenARockAndTheFence()
        {
            for (int seed = 0; seed < 150; seed++)
            {
                sim = New(new Progress(), seed);
                sim.Start();
                sim.BeginIn(Season.Winter);
                for (int i = 0; i < 200 && sim.Visitor == null; i++) sim.Step(0.05f, Vector2.zero);
                var child = sim.Visitor;
                Assert.That(child.position.x, Is.InRange(config.fenceMargin, config.fieldSize - config.fenceMargin), $"seed {seed}");
                Assert.That(child.position.y, Is.InRange(config.fenceMargin, config.fieldSize - config.fenceMargin), $"seed {seed}");
                var from = child.position;
                sim.PlayerPosition = from + (Vector2.one * (config.fieldSize / 2f) - from).normalized * 60f;
                float gone = 0f;
                for (int i = 0; i < 60; i++) { sim.Step(0.05f, Vector2.zero); gone = Mathf.Max(gone, (child.position - from).magnitude); }
                Assert.Greater(gone, 40f, $"seed {seed}: they run from {from}");
            }
        }

        [Test]
        public void TheChildOpensEveryLifeUntilBellaIsFree()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                sim = New(new Progress { livesLived = seed % 3 }, seed);
                sim.Start();
                Assert.AreEqual("child-bond", sim.LifeQuests.First().id);
                for (int i = 0; i < 200 && sim.Visitor == null; i++) sim.Step(0.05f, Vector2.zero);
                Assert.AreEqual("child-bond", sim.Visitor.quest.id);
                Assert.Less(sim.Age * config.dayLength * config.daysPerYear, 9f, "within the first few seconds");
            }
            var freed = new Progress();
            freed.completedQuests.Add("child-bond");
            sim = New(freed);
            sim.Start();
            Assert.IsFalse(sim.LifeQuests.Any(q => q.id == "child-bond"));
        }

        [Test]
        public void ThreeCatchesFreeBellaWithTimeToSpare()
        {
            var times = new List<float>();
            for (int seed = 0; seed < 20; seed++)
            {
                sim = New(new Progress(), seed);
                var v = Play(new Vector2(seed % 2 == 0 ? 58f : 420f, 100f + seed * 15f));
                times.Add(Chase(v));
                Assert.AreEqual(3, v.count, $"seed {seed}");
                Assert.AreEqual("Bella", sim.Progress.freedPigs.Single().name);
            }
            Debug.Log($"Tag: {times.Min():0.0} to {times.Max():0.0} s, {times.Average():0.0} on average");
            Assert.Less(times.Average(), config.tagSeconds * 0.75f, "a player who runs after them makes it");
            Assert.Greater(times.Min(), 5f, "but it is a chase");
        }

        [Test]
        public void OnceCaughtTheyDashOffBeforeTheyCanBeCaughtAgain()
        {
            var v = Play(sim.PlayerPosition + new Vector2(20f, 0f));
            sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(1, v.count);
            CollectionAssert.Contains(said, "Got them! 1 of 3");
            for (int i = 0; i < 20; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(1, v.count, "standing beside them is not three catches");
            for (int i = 0; i < 20; i++) sim.Step(0.05f, Vector2.zero);
            Assert.Greater((v.position - sim.PlayerPosition).magnitude, 90f, "they got a start");
        }

        [Test]
        public void TheyWaitForHerWhenSheIsFarAndNeverLeaveTheFieldOrEnterTheBarn()
        {
            var v = Play(new Vector2(420f, 420f));
            sim.PlayerPosition = new Vector2(230f, 230f);
            for (int i = 0; i < 40; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(new Vector2(420f, 420f), v.position);
            // Chased all over, with catches put off by a child who can't be reached.
            config.tagReach = 0f;
            config.tagTiring = 0f;
            v.timer = v.duration = 200f;
            var random = new System.Random(3);
            var way = Vector2.zero;
            for (int i = 0; i < 2400; i++)
            {
                if (i % 12 == 0) way = random.Next(3) == 0 ? new Vector2(random.Next(3) - 1, random.Next(3) - 1) : Keys(v.position - sim.PlayerPosition);
                sim.Step(0.05f, way);
                Assert.IsTrue(sim.Map.Fits(v.position, 8f), $"in the open at {v.position}");
                Assert.IsTrue(v.position.x > config.fenceMargin && v.position.x < 480f - config.fenceMargin
                    && v.position.y > config.fenceMargin && v.position.y < 480f - config.fenceMargin, $"inside the fence at {v.position}");
            }
        }

        [Test]
        public void AnOinkMakesThemGiggleAndStandStill()
        {
            var v = Play(sim.PlayerPosition + new Vector2(100f, 0f));
            Assert.IsTrue(sim.Blast());
            CollectionAssert.Contains(said, "Hee hee!");
            var at = v.position;
            for (int i = 0; i < 14; i++) sim.Step(0.05f, new Vector2(1f, 0f));
            Assert.AreEqual(at, v.position, "they stand still");
            Assert.AreEqual(1, v.count, "so she catches them");
        }

        [Test]
        public void NoHunterComesWhileTheChildPlays()
        {
            config.tagSeconds = 60f;
            sim = New(new Progress(), 4, hunters: true);
            Play(new Vector2(420f, 420f));
            sim.PlayerPosition = new Vector2(230f, 230f);
            for (int i = 0; i < 1100; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                Assert.AreEqual(0, sim.Farmers.Count + sim.Butchers.Count, $"at {i * 0.05f:0.0} s");
            }
            Assert.IsTrue(sim.Playing);
            Assert.Greater(sim.Age, config.farmerMinAge, "they would have come by now");
            for (int i = 0; i < 400 && sim.Farmers.Count == 0; i++) sim.Step(0.05f, Vector2.zero);
            Assert.Greater(sim.Farmers.Count, 0, "after the game they do");
        }

        [Test]
        public void CaptivityIsNotSpokenOfBeforeTheShed()
        {
            var progress = new Progress();
            Assert.AreEqual("Friends: 0", Hud.FarmLine(20, progress));
            progress.freedPigs.Add(new FreedPig { name = "Bella" });
            progress.completedQuests.Add("child-bond");
            Assert.AreEqual("Friends: 1", Hud.FarmLine(19, progress));
            Assert.AreEqual("Bella joins you!", FreedomMoment.Heading("Bella", progress.KnowsShed));
            sim = TestWorld.LockIn(New(progress));
            Assert.AreEqual("Maya is free!", FreedomMoment.Heading("Maya", progress.KnowsShed));
            Assert.IsTrue(progress.seenShed);
            Assert.AreEqual("19 in captivity", Hud.FarmLine(19, progress));
            // An older save that freed a pig in the Shed knows it too; one with nothing in it does not.
            Assert.IsTrue(JsonUtility.FromJson<Progress>("{\"completedQuests\":[\"kind-vet\"],\"livesLived\":4}").KnowsShed);
            Assert.IsFalse(JsonUtility.FromJson<Progress>("{\"livesLived\":0}").KnowsShed);
        }

        [Test]
        public void TheSavedQuestBookHasTheTagGame()
        {
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestBook>("Assets/HappyHerd/Data/QuestBook.asset");
            var child = saved.quests.First(q => q.id == "child-bond");
            var usual = book.quests.First(q => q.id == "child-bond");
            Assert.AreEqual(QuestAction.Tag, child.action);
            Assert.AreEqual((usual.age, usual.hint, usual.pigStory), (child.age, child.hint, child.pigStory));
            Assert.IsNotNull(QuestCues.Icon(QuestAction.Tag));
        }
    }
}
