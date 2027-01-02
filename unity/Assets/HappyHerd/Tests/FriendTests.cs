using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class FriendTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = TestWorld.OpenField();
            config.hungerDrain = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
            sim = new HerdSim(config, new System.Random(1), book, new Progress()) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        /// <summary>Waits out the grace period, then walks the sow up to her.</summary>
        void Meet(Friend friend)
        {
            Run(config.friendGraceSeconds + 0.1f);
            sim.PlayerPosition = friend.position;
            Run(0.1f);
        }

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, direction);
        }

        [Test]
        public void FreeingAPigBringsHerToTheField()
        {
            var quest = book.quests.First(q => q.id == "sanctuary-founder");
            (quest.action, quest.seconds) = (QuestAction.Approach, 3f);
            sim.Visit(quest, sim.PlayerPosition + new Vector2(40, 0));
            Run(3.3f);
            Assert.AreEqual(1, sim.Friends.Count);
            Assert.AreEqual("Grace", sim.Friends[0].name);
            Assert.AreEqual(quest.cardColor, sim.Friends[0].color);
        }

        [Test]
        public void AFriendWandersAroundTheField()
        {
            var friend = sim.AddFriend("Bella", Color.red, new Vector2(100f, 100f));
            sim.PlayerPosition = new Vector2(400f, 400f);
            Run(10f);
            Assert.Greater((friend.position - new Vector2(100f, 100f)).magnitude, 20f);
            Assert.GreaterOrEqual(friend.position.x, config.fenceMargin);
            Assert.LessOrEqual(friend.position.x, config.fieldSize - config.fenceMargin);
        }

        [Test]
        public void ANewFriendCannotBeMetTheMomentSheAppears()
        {
            sim.AddFriend("Bella", Color.red, sim.PlayerPosition);
            Run(0.5f);
            Assert.IsFalse(sim.IsSuper);
            Assert.AreEqual(1, sim.Friends.Count);
        }

        [Test]
        public void MeetingAFriendGivesA15SecondSuperOink()
        {
            Friend met = null;
            sim.FriendMet += f => met = f;
            Meet(sim.AddFriend("Bella", Color.red, sim.PlayerPosition + new Vector2(20f, 0f)));
            Assert.IsNotNull(met);
            Assert.AreEqual(0, sim.Friends.Count);
            Assert.IsTrue(sim.IsSuper);
            Assert.AreEqual(config.superSeconds, sim.SuperLeft, 0.8f);

            bool ended = false;
            sim.SuperEnded += () => ended = true;
            Run(config.superSeconds - 1f);
            Assert.IsTrue(sim.IsSuper);
            Run(1.5f);
            Assert.IsFalse(sim.IsSuper);
            Assert.IsTrue(ended);
        }

        [Test]
        public void SuperOinkReachesFurtherAndRechargesAlmostAtOnce()
        {
            var farButcher = sim.AddButcher(sim.PlayerPosition + new Vector2(config.blastRange * 1.5f, 0f));
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(HunterState.Chasing, farButcher.state, "too far for a normal Oink");
            Run(config.medium.blastCooldown + 0.5f);

            Meet(sim.AddFriend("Bella", Color.red, sim.PlayerPosition + new Vector2(0f, 20f)));
            Assert.IsTrue(sim.IsSuper);
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(HunterState.Fleeing, farButcher.state, "the super Oink reaches twice as far");
            Assert.IsFalse(sim.Blast(), "a tiny pause between super Oinks");
            Run(config.superCooldown + 0.2f);
            Assert.IsTrue(sim.Blast());
        }

        [Test]
        public void SuperOinkIsReadyAtOnceEvenWhileRecharging()
        {
            sim.Blast();
            Assert.Greater(sim.BlastCooldown, 1f);
            Meet(sim.AddFriend("Bella", Color.red, sim.PlayerPosition + new Vector2(0f, 20f)));
            Assert.IsTrue(sim.Blast());
        }

        [Test]
        public void AfterTheSuperOinkTheNormalRechargeReturns()
        {
            Meet(sim.AddFriend("Bella", Color.red, sim.PlayerPosition + new Vector2(0f, 20f)));
            Run(config.superSeconds + 1f);
            Assert.IsFalse(sim.IsSuper);
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(sim.BlastRecharge, sim.BlastCooldown, 0.01f);
        }

        [Test]
        public void HerGoldGlowBreathesAndBrightensAsTheSowComesClose()
        {
            const float meet = 36f;
            float far = FriendViews.GlowStrength(400f, meet, 0f);
            float near = FriendViews.GlowStrength(meet * 2f, meet, 0f);
            float touching = FriendViews.GlowStrength(meet, meet, 0f);
            Assert.That(far, Is.InRange(0.3f, 0.7f), "a soft glow from afar");
            Assert.Greater(near, far, "brighter as she comes close");
            Assert.AreEqual(1f, touching, 0.001f, "full when she can be met");
            Assert.AreNotEqual(FriendViews.GlowStrength(400f, meet, 0f), FriendViews.GlowStrength(400f, meet, 0.8f), "it breathes");
        }

        [Test]
        public void EveryFriendLooksDifferentFromTheSowAndFromEachOther()
        {
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                PigCoats.Use(book);
                var sowPink = new Color(0.96f, 0.64f, 0.66f);
                foreach (var quest in book.quests)
                {
                    var c = SuperArt.CoatColor(quest.pigName);
                    Assert.Greater(Mathf.Abs(c.r - sowPink.r) + Mathf.Abs(c.g - sowPink.g) + Mathf.Abs(c.b - sowPink.b), 0.15f, quest.pigName + " is not the sow's pink");
                    Assert.IsFalse(string.IsNullOrEmpty(quest.breed), quest.pigName + " has a breed");
                    Assert.IsFalse(string.IsNullOrEmpty(quest.breedNote), quest.pigName + " has a line about her breed");
                }
                Assert.AreEqual(20, book.quests.Select(q => q.breed).Distinct().Count(), "twenty breeds");
                Assert.Greater(book.quests.Select(q => q.pattern).Distinct().Count(), 4, "spots, bands, points, faces and plain coats");
            }
            finally { PigCoats.Use(null); Object.DestroyImmediate(book); }
        }
    }
}
