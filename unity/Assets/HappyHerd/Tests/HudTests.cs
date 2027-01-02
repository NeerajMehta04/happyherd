using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd.Tests
{
    /// <summary>The panels round the field: big icons, meters and one big Oink, on a phone and on a wide screen.</summary>
    public class HudTests
    {
        GameObject root;
        Hud hud;
        GameConfig config;
        QuestBook book;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Interface", typeof(Canvas));
            config = ScriptableObject.CreateInstance<GameConfig>();
            book = ScriptableObject.CreateInstance<QuestBook>();
            PigCoats.Use(book);
            hud = UiKit.Node("HUD", root.transform, 0, 0, 0, 0).gameObject.AddComponent<Hud>();
            hud.Init(() => { }, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        void Show(Progress progress, float dt = 0.1f)
        {
            sim = new HerdSim(config, new System.Random(2), book, progress) { HuntersEnabled = false };
            sim.Start();
            hud.Refresh(sim, book.quests.Count - progress.freedPigs.Count, config.fieldSize, Vector2.zero, dt);
        }

        Transform Panel(string name) => hud.transform.Find(name);
        string[] Words(string panel) => Panel(panel).GetComponentsInChildren<Text>().Select(t => t.text).ToArray();

        [TestCase(1080, 1920, true)]
        [TestCase(1170, 2370, true)]
        [TestCase(1920, 1080, false)]
        [TestCase(1024, 768, false)]
        [TestCase(2200, 1115, true)]
        [TestCase(1334, 750, true)]
        public void EveryPieceKeepsInsideItsPanel(int width, int height, bool touch)
        {
            var layout = ScreenLayout.For(width, height, touch);
            hud.Apply(layout);
            Show(new Progress());
            var corners = new Vector3[4];
            foreach (var (panel, at) in new[] { ("Needs", layout.first), ("Quest", layout.second) })
            {
                foreach (var image in Panel(panel).GetComponentsInChildren<Image>())
                {
                    image.rectTransform.GetWorldCorners(corners);
                    var low = hud.transform.InverseTransformPoint(corners[0]);
                    var high = hud.transform.InverseTransformPoint(corners[2]);
                    string what = $"{panel}/{image.transform.parent.name}/{image.name}";
                    Assert.GreaterOrEqual(low.x, at.xMin - 5f, what);
                    Assert.LessOrEqual(high.x, at.xMax + 5f, what);
                    Assert.LessOrEqual(-low.y, at.yMax + 5f, what);
                    Assert.IsFalse(new Rect(low.x, -high.y, high.x - low.x, high.y - low.y).Overlaps(layout.field), what + " lies on the field");
                }
            }
        }

        [Test]
        public void TurningThePhoneBuildsThePanelsAgainOnce()
        {
            foreach (var (width, height) in new[] { (1080, 1920), (1920, 1080), (1080, 1920) })
            {
                hud.Apply(ScreenLayout.For(width, height));
                Show(new Progress());
                Assert.AreEqual(1, hud.transform.Cast<Transform>().Count(t => t.name == "Needs"));
                Assert.AreEqual(1, hud.transform.Cast<Transform>().Count(t => t.name == "Quest"));
                CollectionAssert.IsSubsetOf(new[] { "Farm", "Life", "Food", "Happy" }, Words("Needs"));
                CollectionAssert.IsSubsetOf(new[] { "Oink!", "All quiet" }, Words("Quest"));
            }
        }

        [Test]
        public void EveryFriendWhoOpensTheRoadHasAPlaceOnTheBoard()
        {
            hud.Apply(ScreenLayout.For(1080, 1920));
            var progress = new Progress();
            Show(progress);
            Assert.AreEqual(0, sim.GateFriends(out int needed).Count);
            Assert.AreEqual(config.Place(1).gatePigs, needed);
            Assert.AreEqual(needed, Panel("Needs/Friends").childCount);
            foreach (var name in new[] { "Maya", "Bella" })
            {
                progress.completedQuests.Add(book.quests.First(q => q.pigName == name).id);
                progress.freedPigs.Add(new FreedPig { name = name });
            }
            Show(progress);
            CollectionAssert.AreEquivalent(new[] { "Maya", "Bella" }, sim.GateFriends(out _), "the Shed's count with the Farm's");
            Assert.AreEqual(needed, Panel("Needs/Friends").childCount);
        }

        [Test]
        public void TheWayOnIsWrittenOnOneLine()
        {
            foreach (var (width, height) in new[] { (1080, 1920), (1920, 1080) })
            {
                hud.Apply(ScreenLayout.For(width, height));
                Show(new Progress());
                var caption = Panel("Needs").GetComponentsInChildren<Text>().First(t => t.text.Contains("to the Town"));
                foreach (string text in new[] { "4 more friends to the Sanctuary", "The Sanctuary is open", "On the road to the Town", "Oink at the red door!" })
                {
                    caption.text = text;
                    var made = new TextGenerator();
                    made.Populate(text, caption.GetGenerationSettings(caption.rectTransform.rect.size));
                    Assert.AreEqual(1, made.lineCount, text);
                    Assert.AreEqual(text.Length, made.characterCountVisible, text);
                }
            }
        }

        [Test]
        public void EveryVisitorHasAPortraitForTheCard()
        {
            foreach (var quest in book.quests) Assert.IsNotNull(PanelIcons.Portrait(QuestViews.Pictures[quest.id].picture), quest.id);
            foreach (var other in new[] { "farm-truck", "farm-barn-open", "sow-happy", "sow-calm", "sow-scared", "butcher", "green-owner", "town-shop-family", "town-shop-prime", "town-shop-mart", "town-shop-grill", "town-shop-sausage" }) Assert.IsNotNull(PanelIcons.Portrait(other), other);
            Assert.IsNotNull(PanelIcons.Sow("oink"));
        }

        [Test]
        public void AnEmptyFoodBarIsTheLoudestNotTheQuietest()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            Show(new Progress());
            bool Glows(string name) => root.GetComponentsInChildren<Image>(true).First(i => i.name == "Alarm" && i.transform.parent.parent.name == name).enabled;
            Assert.IsFalse(Glows("Food") || Glows("Life"));
            config.hungerDrain = 10000f;
            sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.Starving);
            hud.Refresh(sim, 20, config.fieldSize, Vector2.zero, 0.1f);
            Assert.IsTrue(Glows("Food") && Glows("Life"), "she is losing life");
        }

        [Test]
        public void LongTasksAreMadeToFit()
        {
            // The phone's strip has one line for the task, the wide screen's narrower card has room for more.
            foreach (var room in new[] { new Vector2(VisitorCard.TaskAcross, 30), new Vector2(156, 72) })
            {
                var word = UiKit.Word(root.transform, 0, 0, room.x, room.y, "", 22, Look.Gold);
                foreach (var quest in book.quests)
                {
                    string task = QuestCues.Verb(quest) + (HerdSim.IsGame(quest.action) && HerdSim.CountOf(config, quest.action) > 1 ? $" 0/{HerdSim.CountOf(config, quest.action)}" : "");
                    UiKit.Refit(word, task, 22);
                    Assert.GreaterOrEqual(word.fontSize, 14, task + " can be read");
                    if (word.horizontalOverflow == HorizontalWrapMode.Overflow) Assert.LessOrEqual(word.preferredWidth, room.x, task);
                    else Assert.LessOrEqual(word.preferredHeight, room.y, task);
                }
            }
        }

        [Test]
        public void WhatHasNoRoomBesideTheThumbsIsCounted()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            Show(new Progress());
            CollectionAssert.DoesNotContain(Words("Quest"), "Fed");
            CollectionAssert.AreEqual(new[] { "Friends", "Spring", "Fed", "Taken" }, hud.Counts(sim, 20).Select(c => c.what).ToArray());
            CollectionAssert.AllItemsAreNotNull(hud.Counts(sim, 20).Select(c => c.icon).ToArray());
            hud.Apply(ScreenLayout.For(1920, 1080));
            Show(new Progress());
            CollectionAssert.IsSubsetOf(new[] { "Fed", "Taken", "Spring", "Friends" }, Words("Quest"), "a computer shows them all the time");
        }

        [TestCase(1170, 2370, true)]
        [TestCase(2200, 1115, true)]
        [TestCase(1920, 1080, false)]
        public void OnTheRoadTheButtonPushesHay(int width, int height, bool touch)
        {
            hud.Apply(ScreenLayout.For(width, height, touch));
            var progress = new Progress();
            TestWorld.OpenGate(config, book, progress, 1);
            Show(progress);
            var oink = Panel("Quest/Oink").GetComponent<Button>();
            for (int i = 0; i < 2000 && sim.Getaway == null; i++)
            {
                // An Oink on the way out: its long recharge stands still during the chase.
                if (sim.RoadOpen) { sim.Blast(); sim.PlayerPosition = sim.RoadOut; }
                sim.Step(0.05f, Vector2.zero);
            }
            void Refresh() => hud.Refresh(sim, 5, config.fieldSize, Vector2.zero, 0.1f);
            Assert.IsNotNull(sim.Getaway);
            Assert.Greater(sim.BlastCooldown, 0f);
            Refresh();
            Assert.IsTrue(oink.interactable, "the field's recharge has nothing to do with the hay");
            CollectionAssert.IsSubsetOf(new[] { "Push!", $"{config.getawayBales} bales left", "Push 3 bales off 0/3" }, Words("Quest"));
            CollectionAssert.DoesNotContain(Words("Quest"), "All quiet");

            Assert.IsTrue(sim.Blast());
            for (int i = 0; i < 20; i++) sim.Step(0.05f, Vector2.zero);
            Refresh();
            CollectionAssert.Contains(Words("Quest"), $"{config.getawayBales - 1} bales left");
            Assert.IsFalse(oink.interactable, "she is getting behind the next one");

            for (int i = 0; i < 2000 && sim.Getaway != null; i++) sim.Step(0.05f, Vector2.zero);
            sim.Step(0.05f, Vector2.zero);
            Refresh();
            CollectionAssert.Contains(Words("Quest"), "Oink!");
        }

        [Test]
        public void EveryHintCanBeReadInTheStrip()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            Show(new Progress());
            var hint = Panel("Quest").GetComponentsInChildren<Text>().First(t => t.text.StartsWith("Eat, and stay safe"));
            foreach (string text in book.quests.Select(q => q.hint).Append("The filmmaker is on the way. Keep 3 bales for the camera!"))
            {
                var made = new TextGenerator();
                made.Populate(text, hint.GetGenerationSettings(new Vector2(hint.rectTransform.rect.width, 19f)));
                Assert.GreaterOrEqual(made.characterCountVisible, text.Length, text);
            }
        }
    }
}
