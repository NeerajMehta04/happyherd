using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>What the game says: news in the line outside the field, and words on the field with no box.</summary>
    public class NewsTests
    {
        GameConfig config;
        readonly List<string> news = new List<string>();
        readonly List<Pop> pops = new List<Pop>();

        [SetUp]
        public void SetUp()
        {
            config = TestWorld.OpenField();
            config.hungerDrain = 0f;
            config.mudSpots = new[] { new Vector2(100f, 100f) };
            news.Clear();
            pops.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        HerdSim Listen(HerdSim sim)
        {
            sim.Message += (text, seconds) => news.Add(text);
            sim.Popped += pops.Add;
            return sim;
        }

        [Test]
        public void ARewardFloatsOverHerAndIsNotNews()
        {
            var sim = Listen(new HerdSim(config, new System.Random(1)) { HuntersEnabled = false });
            sim.AddFood(new Food { position = sim.PlayerPosition });
            sim.Step(0.05f, Vector2.zero);
            Assert.IsEmpty(news);
            Assert.AreEqual(1, pops.Count);
            Assert.AreEqual("+" + Mathf.RoundToInt(sim.FoodValue), pops[0].text);
            Assert.IsTrue(pops[0].OverSow);
        }

        [Test]
        public void AFarmerWhoSpotsHerGetsAnAlarmOverHisHead()
        {
            var shed = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                var sim = TestWorld.LockIn(Listen(new HerdSim(shed, new System.Random(5)) { HuntersEnabled = false }));
                pops.Clear();
                var farmer = sim.AddFarmer(sim.PlayerPosition + new Vector2(30f, 0f));
                farmer.state = HunterState.Patrolling;
                sim.Step(0.05f, Vector2.zero);
                Assert.AreEqual(HunterState.Chasing, farmer.state);
                Assert.IsTrue(pops.Exists(p => p.kind == PopKind.Alarm && p.hunter == farmer), "a ! over him");
                Assert.IsTrue(pops.Exists(p => p.text == "Run!" && p.OverSow), "and a word by her");
            }
            finally { Object.DestroyImmediate(shed); }
        }

        [Test]
        public void ATipIsShownOnlyTheFirstFewLives()
        {
            var progress = new Progress();
            for (int life = 0; life < config.tipTimes + 2; life++)
            {
                var sim = Listen(new HerdSim(config, new System.Random(1), progress: progress) { HuntersEnabled = false });
                sim.PlayerPosition = new Vector2(100f, 100f);
                sim.Step(0.05f, Vector2.zero);
                sim.Step(0.05f, Vector2.zero);
            }
            Assert.AreEqual(config.tipTimes, news.FindAll(n => n.StartsWith("Mud")).Count);
            Assert.AreEqual(config.tipTimes + 2, pops.FindAll(p => p.text == "Mud bath!").Count, "the word itself always comes");
            Assert.AreEqual(config.tipTimes, JsonUtility.FromJson<Progress>(JsonUtility.ToJson(progress)).tips.Count, "and the count is saved");
        }

        [Test]
        public void AnOinkThatDidSomethingIsNotCalledAMiss()
        {
            var sim = Listen(new HerdSim(config, new System.Random(1)) { HuntersEnabled = false });
            sim.Blast();
            Assert.AreEqual("No one in range", pops[0].text);
            pops.Clear();
            sim = Listen(new HerdSim(config, new System.Random(1)) { HuntersEnabled = false });
            sim.AddFarmer(sim.PlayerPosition + new Vector2(40f, 0f));
            sim.Blast();
            Assert.AreEqual(1, pops.Count);
            Assert.AreEqual("The farmer ran away!", pops[0].text);
        }

        [Test]
        public void NewsWaitsItsTurnSoNoneIsWipedOut()
        {
            var queue = new NewsQueue();
            queue.Say("Oink at the door to break out.", 5f);
            queue.Say("The vet is here!", 3f);
            queue.Say("The vet is here!", 3f);
            Assert.AreEqual("Oink at the door to break out.", queue.Text);
            queue.Tick(1f);
            Assert.AreEqual("Oink at the door to break out.", queue.Text, "not yet long enough to read");
            queue.Tick(NewsQueue.ReadSeconds(queue.Text));
            Assert.AreEqual("The vet is here!", queue.Text);
            queue.Tick(2.5f);
            Assert.AreEqual("The vet is here!", queue.Text, "nothing waits, so it has its full time");
            queue.Tick(1f);
            Assert.AreEqual("", queue.Text);
        }

        [Test]
        public void ANumberIsGoneInUnderASecond() =>
            Assert.Less(PopWords.Life(new Pop { text = "+35", kind = PopKind.Good }), 1f);

        [Test]
        public void ANewWordStartsAboveOneThatHasFloatedUp() =>
            Assert.Greater(PopWords.Above(0f, 0.8f), PopWords.Above(0f, 0f), "a new word starts above one that has floated up already");
    }
}
