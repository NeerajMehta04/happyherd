using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class PerkTests
    {
        GameConfig config;
        QuestBook book;

        [SetUp]
        public void SetUp()
        {
            config = TestWorld.OpenField();
            book = ScriptableObject.CreateInstance<QuestBook>();
            config.hungerDrain = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim NewSim(params string[] freed)
        {
            var progress = new Progress();
            foreach (var name in freed) progress.freedPigs.Add(new FreedPig { name = name });
            return new HerdSim(config, new System.Random(1), book, progress) { HuntersEnabled = false };
        }

        static void Run(HerdSim sim, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, Vector2.zero);
        }

        // ---- perks from freed pigs

        [Test]
        public void EveryPigHasAPerk()
        {
            foreach (var quest in book.quests)
            {
                Assert.AreNotEqual(PerkKind.None, quest.perk, quest.pigName);
                Assert.Greater(quest.perkAmount, 0f, quest.pigName);
                StringAssert.Contains("%", PerkTotals.Describe(quest));
            }
        }

        [Test]
        public void PerksAddUpAndIgnoreUnknownPigs()
        {
            var progress = new Progress();
            foreach (var name in new[] { "Rosie", "Amy", "Nobody" }) progress.freedPigs.Add(new FreedPig { name = name });
            var totals = PerkTotals.Of(progress, book);
            Assert.AreEqual(0.10f, totals[PerkKind.BlastRecharge], 0.0001f);
            Assert.AreEqual(0f, totals[PerkKind.Speed]);
            Assert.AreEqual(0f, PerkTotals.Of(null, book)[PerkKind.Speed]);
        }

        [Test]
        public void FreedPigsMakeTheOinkRechargeFaster()
        {
            var plain = NewSim();
            var helped = NewSim("Rosie", "Amy");
            Assert.AreEqual(15f, plain.BlastRecharge, 0.001f);
            Assert.AreEqual(13.5f, helped.BlastRecharge, 0.001f);
            Assert.AreEqual(145f * 1.05f, NewSim("Maya").BlastReach, 0.01f);
        }

        [Test]
        public void SpeedAndSlowerHungerPerksShowInPlay()
        {
            config.hungerDrain = 3.5f;
            var plain = NewSim();
            var helped = NewSim("Tina", "Lucy", "Jane", "Grace");
            plain.Step(1f, Vector2.right);
            helped.Step(1f, Vector2.right);
            Assert.Greater(helped.PlayerPosition.x - 240f, plain.PlayerPosition.x - 240f);
            Assert.Greater(helped.Hunger, plain.Hunger);
        }

        [Test]
        public void ThickSkinMakesStrikesHurtLess()
        {
            var plain = NewSim();
            var helped = NewSim("Hazel", "Sara", "Kate");
            foreach (var sim in new[] { plain, helped }) sim.AddButcher(sim.PlayerPosition + new Vector2(10, 0));
            Run(plain, 0.1f);
            Run(helped, 0.1f);
            Assert.AreEqual(85f, plain.Life, 0.001f);
            Assert.AreEqual(100f - 15f * 0.88f, helped.Life, 0.001f);
        }

        [Test]
        public void BabyAndVisitorTimersStretch()
        {
            var helped = NewSim("Lola", "Pearl", "Clara");
            helped.AddFarmer(helped.PlayerPosition + new Vector2(20, 0));
            Run(helped, 0.1f);
            Assert.AreEqual(90f * 1.12f, helped.BabyDuration, 0.001f);
            Assert.Greater(helped.TakenBabies[0].timer, 90f);

            var visitor = helped.Visit(book.quests.Find(q => q.id == "sanctuary-founder"), new Vector2(100, 100));
            Assert.AreEqual(15f * 1.05f, visitor.duration, 0.001f);
        }
    }
}
