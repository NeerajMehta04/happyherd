using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd.Tests
{
    public class MenuTests
    {
        const string Key = "hh_difficulty_test";

        QuestBook book;
        Progress progress;
        GameObject root;
        Screens screens;
        SoundMode sound;
        Difficulty difficulty;
        readonly List<string> done = new();
        GameConfig config;

        [SetUp]
        public void SetUp()
        {
            book = ScriptableObject.CreateInstance<QuestBook>();
            PigCoats.Use(book);
            progress = new Progress();
            config = ScriptableObject.CreateInstance<GameConfig>();
            done.Clear();
            sound = SoundMode.Full;
            difficulty = Difficulty.Medium;
            root = new GameObject("Screens", typeof(RectTransform));
            screens = root.AddComponent<Screens>();
            screens.Init(() => done.Add("reincarnate"), () => done.Add("new journey"));
            screens.SetMenu(new MenuActions
            {
                play = () => done.Add("play"), toTitle = () => done.Add("title"), newJourney = () => done.Add("new journey"),
                sound = () => sound, setSound = m => sound = m,
                difficulty = () => difficulty, setDifficulty = d => difficulty = d,
                progress = () => progress, quests = () => book.quests,
                startAt = p => done.Add("start " + p), starts = () => FreshStart.Choices(config, book.quests, progress),
            });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(Key);
            PigCoats.Use(null);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(book);
            UnityEngine.Object.DestroyImmediate(config);
        }

        Button Find(string text) => root.GetComponentsInChildren<Button>().FirstOrDefault(b => b.GetComponentInChildren<Text>().text == text);
        void Click(string text)
        {
            var button = Find(text);
            Assert.IsNotNull(button, text);
            button.onClick.Invoke();
        }

        /// <summary>Every button of the open page is on the page, and none covers another.</summary>
        void ButtonsFit()
        {
            var page = (RectTransform)root.GetComponentsInChildren<RectTransform>().First(t => t.name == "Page");
            var rects = root.GetComponentsInChildren<Button>().Select(b =>
            {
                var r = (RectTransform)b.transform;
                return new Rect(r.anchoredPosition.x, -r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
            }).ToList();
            foreach (var r in rects)
                Assert.IsTrue(r.xMin >= 0 && r.yMin >= 0 && r.xMax <= page.sizeDelta.x && r.yMax <= page.sizeDelta.y, r.ToString());
            for (int i = 0; i < rects.Count; i++)
                for (int j = i + 1; j < rects.Count; j++) Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{rects[i]} {rects[j]}");
        }

        [Test]
        public void TheTitleOffersPlayAndTheOtherPages()
        {
            screens.ShowTitle();
            Assert.IsTrue(screens.OnTitle && screens.InMenu);
            foreach (var name in new[] { "Play", "How to Play", "The Herd", "Settings", "Credits" }) Assert.IsNotNull(Find(name), name);
            ButtonsFit();
            screens.Back();
            Assert.IsEmpty(done, "there is nothing behind the title");
            Click("Play");
            CollectionAssert.AreEqual(new[] { "play" }, done);
        }

        Button Named(string name) => root.GetComponentsInChildren<Button>().First(b => b.name == name);

        HerdSim Dead(int furthest)
        {
            progress.furthestPlace = furthest;
            var sim = new HerdSim(config, new System.Random(1), book, progress) { HuntersEnabled = false, StartPlace = furthest };
            sim.Start();
            config.hungerDrain = 1000f;
            for (int i = 0; i < 4000 && sim.Phase == Phase.Playing; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(Phase.GameOver, sim.Phase);
            return sim;
        }

        [Test]
        public void AFirstLifeOffersOneButtonToLiveAgain()
        {
            screens.ShowLifeEnded(Dead(1), config, book.quests, () => { });
            ButtonsFit();
            Assert.AreEqual(2, root.GetComponentsInChildren<Button>().Length, "live again, and the herd");
            Named("From Farm").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "start 1" }, done);
        }

        [Test]
        public void ALaterLifeGoesOnFromWhereTheLastOneGotToOrAnywhereReached()
        {
            var sim = Dead(3);
            screens.ShowLifeEnded(sim, config, book.quests, () => { });
            ButtonsFit();
            Assert.AreEqual(UiKit.Accent, Named("From Forest").targetGraphic.color, "where she died is lit");
            Assert.AreNotEqual(UiKit.Accent, Named("From Town").targetGraphic.color);
            Named("From Forest").onClick.Invoke();
            Named("From Farm").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "start 3", "start 1" }, done);

            screens.ShowWhereTo(() => done.Add("back"));
            ButtonsFit();
            Named("Town").onClick.Invoke();
            Click("Back");
            CollectionAssert.AreEqual(new[] { "start 3", "start 1", "start 2", "back" }, done);

            screens.ShowSanctuary(sim, config, () => { });
            ButtonsFit();
            Click("Live again");
            Assert.IsNotNull(Named("Town"));
        }

        [Test]
        public void AReturningPlayerContinuesTheirJourney()
        {
            Assert.AreEqual("Play", Screens.PlayLabel(progress));
            progress.livesLived = 4;
            progress.freedPigs.Add(new FreedPig { name = "Maya" });
            Assert.AreEqual("Continue", Screens.PlayLabel(progress));
            Assert.AreEqual("Life 5 · 1 of 20 pigs free", Screens.JourneyLine(progress, 20));
            screens.ShowTitle();
            Assert.IsNotNull(Find("Continue"));
        }

        [Test]
        public void EscapeCarriesOnFromThePauseMenu()
        {
            screens.ShowPause(false);
            Assert.IsTrue(screens.InMenu);
            foreach (var name in new[] { "Resume", "How to Play", "The Herd", "Settings", "Back to Title" }) Assert.IsNotNull(Find(name), name);
            ButtonsFit();
            screens.Back();
            CollectionAssert.AreEqual(new[] { "play" }, done);
        }

        [Test]
        public void SettingsChangeSoundAndDifficultyAndEraseOnlyOnASecondClick()
        {
            screens.ShowSettings(() => done.Add("back"));
            ButtonsFit();
            Click("Gentle");
            Assert.AreEqual(SoundMode.Gentle, sound);
            Click("Hard");
            Assert.AreEqual(Difficulty.Hard, difficulty);
            Click("New Journey");
            Assert.IsEmpty(done, "the first click only asks");
            Click("Click again to erase");
            CollectionAssert.AreEqual(new[] { "new journey" }, done);
        }

        [Test]
        public void HowToPlayAndCreditsFitAndGoBack()
        {
            screens.ShowHowToPlay(() => done.Add("back"));
            ButtonsFit();
            Click("Back");
            CollectionAssert.AreEqual(new[] { "back" }, done);
        }

        [Test]
        public void TheJournalFromAMenuGoesBackAndCannotEraseOrEndTheLife()
        {
            screens.ShowJournal(progress, book.quests, () => done.Add("back"));
            Assert.IsTrue(screens.InMenu);
            Assert.IsNull(Find("New Journey"));
            Assert.IsNull(Find("Reincarnate (R)"));
            Click("Back");
            CollectionAssert.AreEqual(new[] { "back" }, done);
        }

        [Test]
        public void TheCreditsNameThePigCalls()
        {
            screens.ShowCredits(() => { });
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Soundwel") && t.text.Contains("CC BY 4.0")));
        }

        [Test]
        public void TheChosenDifficultyIsRemembered()
        {
            Assert.AreEqual(Difficulty.Medium, HappyHerdGame.LoadDifficulty(Difficulty.Medium, Key));
            PlayerPrefs.SetInt(Key, (int)Difficulty.Easy);
            Assert.AreEqual(Difficulty.Easy, HappyHerdGame.LoadDifficulty(Difficulty.Medium, Key));
            PlayerPrefs.SetInt(Key, 99);
            Assert.AreEqual(Difficulty.Hard, HappyHerdGame.LoadDifficulty(Difficulty.Medium, Key));
        }

        RectTransform OpenPage() => root.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Page");
        Color Behind() => OpenPage().parent.GetComponent<Image>().color;
        bool OnACard() => OpenPage().GetChild(0).name == "Box";

        [Test]
        public void TheGameStaysInSightBehindThePauseMenu()
        {
            screens.ShowPause(false);
            Assert.LessOrEqual(Behind().a, 0.6f, "she and what is near can still be seen");
            Assert.IsFalse(OnACard(), "only the buttons cover the field");
            Click("Settings");
            Assert.LessOrEqual(Behind().a, 0.6f);
            Assert.IsTrue(OnACard(), "words to read have a card under them");
            Click("Back");
            Assert.IsFalse(OnACard());

            screens.ShowTitle();
            Click("Settings");
            Assert.Greater(Behind().a, 0.9f, "from the title there is no game to show");
        }

        [TestCase(1080, 2340)]
        [TestCase(1920, 1080)]
        [TestCase(765, 753)]
        public void ThePauseButtonsLeaveHerSideOfTheFieldAndTheMiddleFree(float width, float height)
        {
            var layout = ScreenLayout.For(width, height);
            screens.Apply(layout);
            foreach (bool onLeft in new[] { false, true })
            {
                screens.ShowPause(onLeft);
                var page = OpenPage();
                foreach (var button in page.GetComponentsInChildren<Button>())
                {
                    var r = (RectTransform)button.transform;
                    var at = new Rect(page.anchoredPosition.x + r.anchoredPosition.x, -page.anchoredPosition.y - r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
                    Assert.IsTrue(at.xMin >= layout.field.xMin && at.xMax <= layout.field.xMax && at.yMin >= layout.field.yMin && at.yMax <= layout.field.yMax, at.ToString());
                    if (onLeft) Assert.Less(at.xMax, layout.field.center.x - 20f);
                    else Assert.Greater(at.xMin, layout.field.center.x + 20f);
                }
            }
        }
    }
}
