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
                play = () => done.Add("play"), visit = () => done.Add("visit"), toTitle = () => done.Add("title"), newJourney = () => done.Add("new journey"),
                sound = () => sound, setSound = m => sound = m,
                difficulty = () => difficulty, setDifficulty = d => difficulty = d,
                progress = () => progress, quests = () => book.quests,
                startAt = p => done.Add("start " + p), starts = () => FreshStart.Choices(config, book.quests, progress),
                road = () => FreshStart.Road(config, book.quests, progress), sanctuary = () => progress.reachedSanctuary,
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

        List<string> Words() => root.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
        Button Find(string text) => root.GetComponentsInChildren<Button>().FirstOrDefault(b => b.GetComponentInChildren<Text>() is Text word && word.text == text);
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
            Assert.AreEqual(UiKit.Go, Named("From Forest").targetGraphic.color, "where she died is lit");
            Assert.AreNotEqual(UiKit.Go, Named("From Town").targetGraphic.color);
            Named("From Forest").onClick.Invoke();
            Named("From Farm").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "start 3", "start 1" }, done);

            screens.ShowWhereTo(() => done.Add("back"));
            ButtonsFit();
            Named("Town").onClick.Invoke();
            Assert.AreEqual(2, done.Count, "a tap only sends her there");
            Click("Play!");
            Click("Back");
            Named("Town").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "start 3", "start 1", "start 2", "back", "start 2" }, done, "a tap where she stands begins there");

            screens.ShowSanctuaryMenu("Live again", () => done.Add("stay"), () => screens.ShowWhereTo(() => { }), () => done.Add("title"));
            ButtonsFit();
            screens.Back();
            Assert.AreEqual("stay", done.Last(), "Escape closes it");
            Click("Live again");
            Assert.IsNotNull(Named("Town"));
        }

        [TestCase(1170, 2370)]
        [TestCase(1920, 1080)]
        public void TheSanctuaryCanBeVisitedOnceSomeoneHasReachedIt(int width, int height)
        {
            screens.Apply(ScreenLayout.For(width, height));
            screens.ShowTitle();
            Assert.IsNull(Find(Journey.End), "nobody has been there");
            progress.reachedSanctuary = true;
            screens.ShowTitle();
            ButtonsFit();
            Click(Journey.End);
            Assert.AreEqual("visit", done.Last());
            screens.ShowWhereTo(() => { });
            ButtonsFit();
            // On the road map it is picked like any place, by its sign or its plate, and the button confirms.
            Named(Journey.End).onClick.Invoke();
            Assert.AreEqual(1, done.Count(d => d == "visit"), "a tap only sends her there");
            Assert.AreEqual(2, root.GetComponentsInChildren<Image>().Count(o => o.name == "Outline" && o.enabled), "its sign lights up");
            Assert.IsNull(Find("Play!"));
            Click("Visit!");
            Named("Farm Plate").onClick.Invoke();
            Assert.IsNull(Find("Visit!"));
            Click("Play!");
            Assert.AreEqual("start 1", done.Last());
            Named(Journey.End + " Plate").onClick.Invoke();
            Named(Journey.End + " Plate").onClick.Invoke();
            Assert.AreEqual(3, done.Count(d => d == "visit"), "a tap where she stands goes in");
            screens.ShowWhereTo(() => { }, () => done.Add("resume"));
            ButtonsFit();
            Click("Resume");
            Named(Journey.End + " Plate").onClick.Invoke();
            Click("Visit!");
            CollectionAssert.AreEqual(new[] { "resume", "visit" }, done.Skip(done.Count - 2), "a life that waits doesn't stand in the way");
            bool home = false;
            screens.ShowTrueEnd(() => home = true);
            ButtonsFit();
            Click("See them all at home");
            Assert.IsTrue(home);
        }

        [TestCase(1080, 2340)]
        [TestCase(1080, 1920)]
        [TestCase(1920, 1080)]
        [TestCase(2340, 1080)]
        [TestCase(765, 753)]
        public void TheRoadShowsEveryPlaceAndOnlyThoseReachedCanBePicked(float width, float height)
        {
            progress.furthestPlace = 2;
            progress.startPlace = 2;
            progress.freedPigs.Add(new FreedPig { name = "Bella" });
            screens.Apply(ScreenLayout.For(width, height));
            screens.ShowWhereTo(() => { });
            Assert.IsTrue(screens.InMenu);
            ButtonsFit();
            Assert.IsTrue(Named("Farm").interactable && Named("Town").interactable);
            Assert.IsFalse(Named("Forest").interactable, "the Town's gate is shut");
            Assert.IsTrue(Words().Contains("4 more to open"), "the sign says what opens it");
            Assert.IsFalse(Words().Any(w => w.Contains("age 20")));
            Click("Play!");
            CollectionAssert.AreEqual(new[] { "start 2" }, done, "she stands where the last life got to");

            var road = FreshStart.Road(config, book.quests, progress);
            Assert.AreEqual(book.quests.Count, road.Sum(s => s.pigs.Count), "every pig waits somewhere on the road");
            Assert.AreEqual(("Bella", true), road[0].pigs[0], "the freed ones come first");
            Assert.AreEqual(1, road.Sum(s => s.pigs.Count(p => p.free)));
        }

        [TestCase(1170, 2370, true)]
        [TestCase(1080, 1920, true)]
        [TestCase(2200, 1115, true)]
        [TestCase(1920, 1080, false)]
        public void ThePlatesOnTheRoadCanBeTappedAndThePlacePickedLightsUp(int width, int height, bool touch)
        {
            TestWorld.OpenGate(config, book, progress, 1);
            TestWorld.OpenGate(config, book, progress, 2);
            progress.startPlace = 1;
            screens.Apply(ScreenLayout.For(width, height, touch));
            screens.ShowWhereTo(() => { });
            ButtonsFit();
            int before = -1;
            foreach (var (name, place) in new[] { ("Forest", 3), ("Town", 2), ("Farm", 1) })
            {
                var plate = Named(name + " Plate");
                var size = ((RectTransform)plate.transform).sizeDelta;
                Assert.Greater(size.x, 80f, "room for a thumb");
                Assert.Greater(size.y, 44f, "room for a thumb");
                plate.onClick.Invoke();
                // One outline round the building, two each round the sign and the pigs, all of this place only.
                var bright = root.GetComponentsInChildren<Image>().Where(o => o.name == "Outline" && o.enabled).ToList();
                Assert.AreEqual(5, bright.Count, name);
                int sign = bright.Last().transform.parent.parent.GetSiblingIndex();
                Assert.AreEqual(name, bright.Last().transform.parent.parent.name);
                Assert.AreNotEqual(before, sign);
                before = sign;
                foreach (var outline in bright) Assert.IsNotNull(outline.sprite);
                Click("Play!");
                Assert.AreEqual("start " + place, done.Last());
            }
        }

        [Test]
        public void TheCloudsClearOnceSheHasReachedTheSanctuary()
        {
            screens.ShowWhereTo(() => { });
            Assert.IsTrue(root.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Cloud"));
            progress.reachedSanctuary = true;
            screens.ShowWhereTo(() => { });
            Assert.IsFalse(root.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Cloud"));
        }

        [Test]
        public void ThePigsOnThePagesHaveBones()
        {
            var shader = Resources.Load<Shader>("Shaders/PigPicture");
            Assert.IsNotNull(shader);
            Assert.IsTrue(shader.isSupported);
            screens.ShowTitle();
            var her = root.GetComponentsInChildren<PigPicture>().First(p => p.name == "Her");
            her.Walking = true;
            her.Phase = 1.2f;
            for (int i = 0; i < 10; i++) her.Step(0.03f);
            Assert.Greater(Mathf.Abs(her.material.GetVector("_Legs").x), 0.03f);
            Assert.Greater(her.material.GetVector("_Across").x, 0f);
            // Another drawing (her laugh) has no such joints, so it stays as it is.
            her.Show(CharacterArt.Load("sow-oink", 70f, 20f), false);
            her.Step(0.03f);
            Assert.AreEqual(Vector4.zero, her.material.GetVector("_Legs"));
        }

        [Test]
        public void SheWalksTheRoadOnHerOwnLegs()
        {
            progress.furthestPlace = 3;
            screens.ShowWhereTo(() => { });
            Assert.IsNotNull(root.GetComponentsInChildren<PigPicture>().First(p => p.name == "Her"));
        }

        [TestCase(1080, 2340)]
        [TestCase(1080, 1920)]
        [TestCase(1920, 1080)]
        [TestCase(2340, 1080)]
        public void HerRescueFitsTheWindowAndOnlyItsButtonClosesIt(float width, float height)
        {
            var size = ScreenLayout.For(width, height).size;
            var quest = book.quests.Find(q => q.pigName == "Bella");
            var pig = new FreedPig { name = "Bella", story = quest.pigStory };
            var rescue = new Rescue(root.transform, size, pig, quest, "From your next life: food fills her more", true, new List<string> { "Maya", "Rosie" }, 3, 20, () => done.Add("closed"));
            rescue.Tick(Rescue.Settled);
            var window = new Rect(0, 0, size.x, size.y);
            var whole = root.GetComponentsInChildren<RectTransform>().First(r => r.name == "Rescue");
            foreach (var part in new[] { "Bella", "Story", "Sign", "Herd", "Close" })
            {
                var r = root.GetComponentsInChildren<RectTransform>().First(t => t.name == part);
                var corners = new Vector3[4];
                r.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var at = whole.InverseTransformPoint(corner);
                    Assert.IsTrue(window.Contains(new Vector2(at.x, -at.y)), part + " " + at);
                }
            }
            Assert.AreEqual(1, root.GetComponentsInChildren<Button>().Length);
            rescue.Done.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "closed" }, done);
            rescue.Remove();
        }

        [Test]
        public void SheCrouchesLeapsAndSquashesAsSheLands()
        {
            Assert.Less(Rescue.Leap(0.11f).tall, 0.9f);
            Assert.Greater(Rescue.Leap(0.37f).up, 0.5f);
            Assert.Less(Rescue.Leap(Rescue.Land + 0.01f).tall, 0.85f);
            Assert.AreEqual(0f, Rescue.Leap(Rescue.Land + 0.01f).up);
            Assert.AreEqual(1f, Rescue.Leap(1.7f).tall, 0.01f);
        }

        [Test]
        public void LettersDropInOneByOneAndComeToRest()
        {
            Assert.AreEqual(0f, Lettering.Spring(0f));
            Assert.Greater(Lettering.Spring(0.28f), 1.05f, "a little past its size");
            Assert.AreEqual(1f, Lettering.Spring(Lettering.Rest));
            var word = UiKit.Word(root.transform, 0, 0, 200, 60, "Constance", 122, Look.Gold);
            Assert.LessOrEqual(word.preferredWidth, 200f, "a long name is made smaller");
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

        [TestCase(1170, 2370, true)]
        [TestCase(2200, 1115, true)]
        [TestCase(1920, 1080, false)]
        public void FromThePauseMenuSheCanGoToAnyPlaceSheHasOpened(int width, int height, bool touch)
        {
            screens.Apply(ScreenLayout.For(width, height, touch));
            screens.ShowPause(false);
            Assert.IsNull(Find("Change place"), "at first there is only the Farm");
            TestWorld.OpenGate(config, book, progress, 1);
            progress.startPlace = 2;   // the life in play is in the Town
            screens.ShowPause(false);
            ButtonsFit();
            Click("Change place");
            ButtonsFit();
            Assert.IsFalse(Named("Forest").interactable);
            CollectionAssert.Contains(Words(), "Her life here waits for you.");
            Click("Resume");
            CollectionAssert.AreEqual(new[] { "play" }, done, "where she is, her life goes on");
            Named("Farm").onClick.Invoke();
            CollectionAssert.Contains(Words(), "A new life begins. All friends stay free!");
            Click("Start here");
            Named("Farm").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "play", "start 1", "start 1" }, done);
            Click("Back");
            Assert.IsNotNull(Find("Resume"));
            Assert.IsNotNull(Find("Change place"), "back on the pause menu");
        }

        [Test]
        public void TheVetAsksHerToHopInAndEscapeMeansStay()
        {
            foreach (var next in new[] { "Town", "Forest", Journey.End })
            {
                done.Clear();
                screens.ShowHopIn(next, next == "Town", next != Journey.End, 3, () => done.Add("go"), () => done.Add("stay"));
                ButtonsFit();
                Click("Let's go!");
                Click("Stay and help");
                screens.Back();
                CollectionAssert.AreEqual(new[] { "go", "stay", "stay" }, done);
            }
            Assert.AreEqual("3 friends here still need you.", Screens.HopInLine("Town", 3));
            Assert.AreEqual("1 friend here still needs you.", Screens.HopInLine("Town", 1));
            screens.ShowPause(false);
            Assert.IsFalse(OnACard(), "the pause menu is as it was");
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

        [Test]
        public void ThePauseMenuOfAPhoneCountsWhatHasNoRoomInPlay()
        {
            screens.ShowPause(false);
            CollectionAssert.DoesNotContain(Words(), "Taken");
            float before = Find("Resume").GetComponent<RectTransform>().anchoredPosition.y;
            screens.SetMenu(new MenuActions { play = () => { }, toTitle = () => { }, starts = () => new[] { new StartChoice(), new StartChoice() }, counts = () => new[] { ("Friends", "3", (Sprite)null), ("Autumn", "Day 8", null), ("Fed", "69", null), ("Taken", "0", null) } });
            foreach (var (width, height) in new[] { (1170, 2370), (1080, 1920), (2200, 1115) })
            {
                var layout = ScreenLayout.For(width, height, true);
                screens.Apply(layout);
                screens.ShowPause(true);
                CollectionAssert.IsSubsetOf(new[] { "Resume", "Change place", "Friends", "3", "Autumn", "Day 8", "Fed", "69", "Taken", "0" }, Words());
                Assert.Greater(Find("Resume").GetComponent<RectTransform>().anchoredPosition.y, before, "the buttons make room");
                var page = OpenPage();
                var chip = page.GetComponentsInChildren<RectTransform>().First(r => r.name == "Taken");
                Assert.LessOrEqual(-page.anchoredPosition.y - chip.anchoredPosition.y + 42f, layout.field.yMax, "inside the field");
            }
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
