using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class UiTests
    {
        const string Key = "hh_progress_test";

        [TearDown]
        public void TearDown() => ProgressStore.Clear(Key);

        [Test]
        public void ASaveFromBeforeTheRenamingKeepsEveryPig()
        {
            const string key = "hh_test_renamed";
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                var old = new[] { "Maya", "Hazel", "Rosie", "Cedar", "Bella", "Oink", "Clover", "Willow", "River", "Pip", "Sage", "Pearl",
                    "Bruno", "Acorn", "Storm", "Fern", "Ash", "Milo", "Bramble", "Nova" };
                var progress = new Progress { livesLived = 4 };
                foreach (var name in old) progress.freedPigs.Add(new FreedPig { name = name, story = "s", life = 1, age = 1f });
                PlayerPrefs.SetString(key, JsonUtility.ToJson(progress));
                var loaded = ProgressStore.Load(key);
                CollectionAssert.AreEquivalent(book.quests.ConvertAll(q => q.pigName), loaded.freedPigs.ConvertAll(p => p.name), "all twenty, by their new names");
                Assert.AreEqual("Clara", loaded.freedPigs[3].name, "in the order they were freed");
                foreach (var quest in book.quests) Assert.LessOrEqual(quest.pigName.Length, 5, quest.pigName + " is a short name");
            }
            finally { ProgressStore.Clear(key); Object.DestroyImmediate(book); }
        }

        [Test]
        public void ProgressSurvivesSaveAndLoad()
        {
            var progress = new Progress { livesLived = 3 };
            progress.completedQuests.Add("child-bond");
            progress.freedPigs.Add(new FreedPig { name = "Bella", story = "s", life = 2, age = 0.6f });
            ProgressStore.Save(progress, Key);

            var loaded = ProgressStore.Load(Key);
            Assert.AreEqual(3, loaded.livesLived);
            CollectionAssert.AreEqual(progress.completedQuests, loaded.completedQuests);
            Assert.AreEqual("Bella", loaded.freedPigs[0].name);
            Assert.AreEqual(0.6f, loaded.freedPigs[0].age, 0.0001f);
        }

        [Test]
        public void MissingOrBrokenSaveStartsFresh()
        {
            Assert.AreEqual(0, ProgressStore.Load(Key).livesLived);
            PlayerPrefs.SetString(Key, "not json");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, "Happy Herd: saved progress was unreadable, starting fresh.");
            Assert.AreEqual(0, ProgressStore.Load(Key).freedPigs.Count);
        }

        [TestCase(1280, 720)]
        [TestCase(2560, 1440)]
        [TestCase(1024, 768)]
        [TestCase(2400, 800)]
        [TestCase(540, 960)]
        [TestCase(1170, 2532)]
        [TestCase(1000, 1001)]
        public void PanelsStayOnScreenAndClearOfTheField(int width, int height)
        {
            var layout = ScreenLayout.For(width, height);
            var screen = new Rect(-0.5f, -0.5f, layout.size.x + 1, layout.size.y + 1);
            foreach (var rect in new[] { layout.field, layout.first, layout.second, layout.news })
            {
                Assert.IsTrue(screen.Contains(rect.min) && screen.Contains(rect.max), rect.ToString());
                Assert.GreaterOrEqual(rect.width, 250f);
            }
            Assert.IsFalse(layout.field.Overlaps(layout.first));
            Assert.IsFalse(layout.field.Overlaps(layout.second));
            Assert.IsFalse(layout.news.Overlaps(layout.field), "the news never covers the field");
            Assert.IsFalse(layout.news.Overlaps(layout.first) || layout.news.Overlaps(layout.second));
        }
    }
}
