using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd.Tests
{
    public class SanctuaryTests
    {
        QuestBook quests;
        SanctuaryBook book;
        readonly List<GameObject> made = new();

        [SetUp]
        public void SetUp()
        {
            quests = ScriptableObject.CreateInstance<QuestBook>();
            book = ScriptableObject.CreateInstance<SanctuaryBook>();
            book.ApplyDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in made) Object.DestroyImmediate(thing);
            made.Clear();
            Object.DestroyImmediate(quests);
            Object.DestroyImmediate(book);
        }

        List<(string, float)> Names(int count) => quests.quests.Take(count).Select(q => (q.pigName, q.size)).ToList();
        Sanctuary With(int freed, ICollection<string> welcomed = null, float chance = 0.5f) => new Sanctuary(book, Names(freed), welcomed, quests.quests.Count, () => chance);

        static void Run(Sanctuary land, float seconds, Vector2 push = default)
        {
            for (float t = 0f; t < seconds; t += 0.05f) land.Step(0.05f, push);
        }

        static void StandAt(Sanctuary land, Vector2 spot)
        {
            land.GoTo(new Sanctuary.Place { name = "?", spot = spot });
            land.Step(0.02f, Vector2.zero);
        }

        [Test]
        public void EveryPigHasAHomeOfHerOwn()
        {
            CollectionAssert.AreEquivalent(quests.quests.Select(q => q.pigName), book.homes.Select(h => h.pig));
            foreach (var home in book.homes)
            {
                Assert.IsNotEmpty(home.line, home.pig);
                Assert.IsNotEmpty(home.gift, home.pig);
                Assert.LessOrEqual(home.line.Length, 90, home.pig + "'s line fits under the land");
                foreach (var other in book.homes)
                    if (other != home) Assert.Greater((other.spot - home.spot).magnitude, 60f, $"{home.pig} and {other.pig} have room");
                foreach (var thing in home.things.Concat(book.always)) Assert.IsNotNull(Resources.Load<Texture2D>(thing.picture), thing.picture);
            }
        }

        [Test]
        public void EveryoneStandsWhereSheLivesAndNotInATree()
        {
            var land = With(20);
            Assert.AreEqual(20, land.Friends.Count);
            Assert.IsTrue(land.Whole);
            foreach (var friend in land.Friends)
            {
                if (friend.home.life == HomeLife.Swim) Assert.IsTrue(Sanctuary.IsWater(friend.at), friend.name);
                else Assert.IsFalse(Sanctuary.IsWater(friend.at), friend.name + " stands dry");
                if (friend.home.life == HomeLife.Mud) Assert.IsTrue(land.IsMud(friend.at), friend.name);
                if (friend.home.life == HomeLife.Wander) Assert.Less((land.Free(friend.at) - friend.at).magnitude, 1f, friend.name);
            }
        }

        [Test]
        public void TheFirstTimeEveryoneIsThereAndLaterTheNewOnesComeOneByOne()
        {
            Assert.AreEqual(5, With(5).Friends.Count, "the first visit: everyone waits for her");
            var welcomed = Names(4).Select(n => n.Item1).ToList();
            var land = With(6, welcomed);
            Assert.AreEqual(4, land.Friends.Count);
            Assert.AreEqual(2, land.Coming);
            var home = new List<string>();
            land.CameHome += f => home.Add(f.name);
            string said = "";
            land.Said += s => said = s;
            Run(land, 3f);
            Assert.AreEqual(1, home.Count);
            Assert.That(said, Does.Contain(home[0] + " is home!"));
            Run(land, 7f);
            Assert.AreEqual(2, home.Count);
            Assert.AreEqual(0, land.Coming);
            land = With(12, new List<string>());
            Assert.AreEqual(book.arrivalMost, land.Coming, "never a long wait: the others are there already");
            Assert.AreEqual(12 - book.arrivalMost, land.Friends.Count);
        }

        [Test]
        public void TheButtonFitsThePlaceSheIsIn()
        {
            var land = With(0);
            Assert.AreEqual(Deed.LookUp, At(land, new Vector2(1400f, 1425f)));
            Assert.AreEqual(Deed.Rest, At(land, new Vector2(1210f, 915f)));
            Assert.AreEqual(Deed.Splash, At(land, new Vector2(640f, 1690f)));
            Assert.AreEqual(Deed.Oink, At(land, new Vector2(1800f, 1250f)));
            land = With(20);
            var deeds = new HashSet<Deed>();
            foreach (var thing in land.Things)
            {
                deeds.Add(At(land, thing.Foot - new Vector2(0f, thing.height / 2f)));
                deeds.Add(At(land, thing.Foot + new Vector2(0f, 20f)));
            }
            foreach (var deed in new[] { Deed.Roll, Deed.Dig, Deed.Munch, Deed.Pull, Deed.Road, Deed.Nuzzle, Deed.Push, Deed.Pick }) Assert.IsTrue(deeds.Contains(deed), deed.ToString());
            static Deed At(Sanctuary land, Vector2 spot) { StandAt(land, spot); return land.Offer; }
        }

        [Test]
        public void SheWalksSlowerInWaterRollsInMudAndWashes()
        {
            var land = With(20);
            StandAt(land, new Vector2(1800f, 1250f));
            var from = land.Her;
            Run(land, 1f, Vector2.right);
            float dry = (land.Her - from).magnitude;
            StandAt(land, new Vector2(520f, 1690f));
            from = land.Her;
            Run(land, 1f, Vector2.right);
            Assert.Less((land.Her - from).magnitude, dry * 0.7f);
            var mud = land.Things.First(t => t.picture == SanctuaryBook.Mud);
            StandAt(land, mud.Foot - new Vector2(0f, mud.height / 2f));
            Assert.IsTrue(land.Muddy);
            int washed = 0;
            land.Washed += () => washed++;
            StandAt(land, new Vector2(640f, 1690f));
            Assert.IsFalse(land.Muddy);
            Assert.AreEqual(1, washed);
        }

        [Test]
        public void ApplesBringTheFriendsAndAreEaten()
        {
            var land = With(8);
            var friend = land.Friends.First(f => f.home.life == HomeLife.Wander);
            Assert.IsTrue(land.Drop(friend.at + new Vector2(150f, 30f)) || land.Drop(friend.at - new Vector2(150f, 30f)));
            Assert.IsFalse(land.Drop(new Vector2(640f, 1690f)), "none in the pond");
            int munched = 0;
            land.Munched += (_, _) => munched++;
            Run(land, 9f);
            Assert.AreEqual(1, munched);
            Assert.IsEmpty(land.Apples);
            for (int i = 0; i < 60; i++) land.Drop(new Vector2(1700f + i * 8f, 1300f));
            Assert.LessOrEqual(land.Apples.Count, book.mostApples);
        }

        [Test]
        public void HerNoseFindsWhatIsInTheSoil()
        {
            var land = With(20);
            var found = new List<string>();
            land.Found += (_, picture) => found.Add(picture);
            var treat = land.Treats[0];
            StandAt(land, treat);
            Assert.AreEqual(Deed.Dig, land.Offer);
            land.Act();
            Run(land, 3f);
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(book.treats, land.Treats.Count, "another one is hidden: nothing runs out");
        }

        [Test]
        public void SheCallsNuzzlesAndGoesOnFromTheTruck()
        {
            var land = With(11);
            var friend = land.Friends.First(f => f.home.life == HomeLife.Wander);
            friend.at = friend.to = new Vector2(1800f, 1250f);   // out on the open grass
            StandAt(land, friend.at + new Vector2(60f, 0f));
            string said = "";
            land.Said += s => said = s;
            if (land.Offer == Deed.Nuzzle) { land.Act(); Assert.AreEqual(land.Near.home.line, said); }
            else Assert.Fail("no one to nuzzle beside " + friend.name + " but " + land.Offer);
            bool road = false;
            land.RoadAsked += () => road = true;
            StandAt(land, land.Places().First(p => p.name == "The road").spot);
            Assert.AreEqual(Deed.Road, land.Offer);
            Assert.That(said, Does.Contain("9 friends still wait"));
            land.Act();
            Assert.IsTrue(road);
        }

        [Test]
        public void EveryPlaceOnTheFarViewCanBeVisited()
        {
            var land = With(20);
            foreach (var place in land.Places())
            {
                StandAt(land, place.spot);
                Assert.Less((land.Her - place.spot).magnitude, 120f, place.name);
                Assert.IsNotEmpty(place.name);
            }
            Assert.AreEqual(land.Places().Count, land.Places().Select(p => p.name).Distinct().Count());
        }

        [TestCase(1170, 2370, true)]
        [TestCase(1080, 1920, true)]
        [TestCase(2200, 1115, true)]
        [TestCase(1920, 1080, false)]
        [TestCase(765, 753, false)]
        public void TheInterfaceFitsEveryScreen(int width, int height, bool touch)
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform));
            made.Add(canvas);
            ((RectTransform)canvas.transform).sizeDelta = Vector2.zero;
            var layout = ScreenLayout.For(width, height, touch);
            var hud = UiKit.Node("Sanctuary HUD", canvas.transform, 0, 0, 0, 0).gameObject.AddComponent<SanctuaryHud>();
            hud.pressed = hud.far = hud.menu = () => { };
            hud.Apply(layout);
            Assert.Greater(hud.Window.width, 300f);
            Assert.Greater(hud.Window.height, 300f);
            var corners = new Vector3[4];
            foreach (var image in canvas.GetComponentsInChildren<Image>())
            {
                if (image.name == "Face" && image.GetComponentInParent<Mask>() != null) continue;
                image.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Assert.GreaterOrEqual(corner.x, -6f, image.name);
                    Assert.LessOrEqual(corner.x, layout.size.x + 6f, image.name);
                    Assert.LessOrEqual(corner.y, 6f, image.name);
                    Assert.GreaterOrEqual(corner.y, -layout.size.y - 6f, image.name);
                }
            }
            // The plates of a dinner lie where the stick was, and reach neither past the screen nor under the big button.
            var plates = canvas.GetComponentsInChildren<Transform>(true).First(t => t.name == "Plates");
            plates.gameObject.SetActive(true);
            var act = new Vector3[4];
            ((RectTransform)canvas.GetComponentsInChildren<Transform>(true).First(t => t.name == "Oink")).GetWorldCorners(act);
            var buttons = plates.GetComponentsInChildren<Button>();
            Assert.AreEqual(6, buttons.Length);
            foreach (var button in buttons)
            {
                var plate = (RectTransform)button.transform;
                plate.GetWorldCorners(corners);
                Assert.GreaterOrEqual(plate.rect.height, 60f, "a thumb can hit it");
                Assert.GreaterOrEqual(corners[0].y, -layout.size.y);
                Assert.GreaterOrEqual(corners[0].x, 0f);
                Assert.IsFalse(corners[2].x > act[0].x + 8f && corners[0].x < act[2].x && corners[2].y > act[0].y && corners[0].y < act[2].y, "clear of the big button");
            }
            foreach (var home in book.homes)
            {
                hud.Say(home.line);
                hud.Say($"{home.pig} is home! She brought {home.gift}.");
            }
        }

        [TestCase(520f, 700f)]
        [TestCase(700f, 540f)]
        public void TheCameraStaysOnTheLand(float width, float height)
        {
            var window = new Vector2(width, height);
            float scale = Mathf.Min(window.x, window.y * 1.15f) / book.across;
            foreach (var at in new[] { Vector2.zero, new Vector2(2800f, 2600f), new Vector2(1400f, 1300f) })
            {
                var middle = SanctuaryView.Inside(at, window, scale);
                Assert.GreaterOrEqual(middle.x - window.x / 2f / scale, -0.5f);
                Assert.LessOrEqual(middle.y + window.y / 2f / scale, Sanctuary.Height + 0.5f);
            }
        }

        [Test]
        public void TheFacesHangInTheTreeEachInItsPlace()
        {
            var tree = book.always.First(t => t.picture == SanctuaryBook.FriendshipTree);
            var spots = Enumerable.Range(0, 20).Select(i => SanctuaryView.MedalAt(i, tree)).ToList();
            for (int i = 0; i < 20; i++)
            {
                Assert.Less(spots[i].y, tree.y - tree.height * 0.25f);
                for (int j = 0; j < i; j++) Assert.Greater((spots[i] - spots[j]).magnitude, 50f);
            }
        }

        [Test]
        public void SheCrossesTheRiverOnTheBridgeWithDryFeet()
        {
            var land = With(0);
            StandAt(land, Sanctuary.Bridge + new Vector2(-230f, -64f));
            bool wet = false, lifted = false;
            for (float t = 0f; t < 4f && land.Her.x < Sanctuary.Bridge.x + 200f; t += 0.05f)
            {
                land.Step(0.05f, Vector2.right);
                wet |= Sanctuary.IsWater(land.Her);
                lifted |= Sanctuary.BridgeLift(land.Her) > 12f;
            }
            Assert.Greater(land.Her.x, Sanctuary.Bridge.x + 190f);
            Assert.IsTrue(lifted);
            Assert.IsFalse(wet);
            Assert.IsTrue(Sanctuary.IsWater(Sanctuary.Bridge + new Vector2(0f, 60f)), "beside it is the river");
        }

        [Test]
        public void SheHopsOntoALogAndWalksAlongIt()
        {
            var land = With(20);
            var log = land.Logs.First(l => l.thing.x < 800f);
            StandAt(land, new Vector2(log.thing.x, log.Y + 40f));
            Assert.IsNull(land.LogUnder(land.Her, out _));
            bool up = false, leapt = false;
            for (float t = 0f; t < 1f && land.Her.y > log.Y - 70f; t += 0.02f)
            {
                land.Step(0.02f, Vector2.down);   // y down: this is away from the window
                leapt |= land.Leap > 0f;
                up |= land.LogUnder(land.Her, out float lift) != null && lift > 20f;
            }
            Assert.IsTrue(up && leapt);
            Assert.Less(land.Her.y, log.Y - 60f, "and down on the other side");
            StandAt(land, new Vector2(log.thing.x - 60f, log.Middle));
            Assert.AreNotEqual(Deed.Push, land.Offer, "not the one she stands on");
            for (int i = 0; i < 20; i++) { land.Step(0.02f, Vector2.right); Assert.IsNotNull(land.LogUnder(land.Her, out _)); }
        }

        [Test]
        public void SheRollsALogThereAndBackAndFindsWhatIsUnderIt()
        {
            var land = With(20);
            var log = land.Logs.First(l => l.thing.x < 800f);
            var found = new List<string>();
            land.Found += (_, picture) => found.Add(picture);
            StandAt(land, new Vector2(log.thing.x, log.Y + 20f));
            Assert.AreEqual(Deed.Push, land.Offer);
            land.Act();
            Run(land, 2f);
            Assert.Less(log.shift, -40f, "away from her");
            CollectionAssert.AreEqual(new[] { SanctuaryBook.MushroomFood }, found);
            string popped = "";
            land.Popped += (text, _, _) => popped = text;
            StandAt(land, new Vector2(log.thing.x, log.Y + 20f));
            land.Act();
            Assert.AreEqual("Stuck!", popped);
            Run(land, 1f);
            StandAt(land, new Vector2(log.thing.x, log.Middle - 40f));
            land.Act();
            Run(land, 2f);
            Assert.AreEqual(0f, log.shift, 0.5f);
        }

        [Test]
        public void APulledCarrotGrowsAgain()
        {
            var land = With(20);
            var bed = land.Things.First(t => t.picture == SanctuaryBook.Garden);
            StandAt(land, bed.Foot - new Vector2(0f, bed.height / 2f));
            Assert.AreEqual(Deed.Pull, land.Offer);
            land.Act();
            Run(land, 1.5f);
            var carrots = land.Things.Where(t => SanctuaryBook.IsCarrot(t.picture)).ToList();
            Assert.AreEqual(1, carrots.Count(c => land.Size(c) < 1f));
            Run(land, 20f);
            Assert.IsTrue(carrots.All(c => land.Size(c) >= 1f), "nothing runs out");
        }

        [Test]
        public void TheApplesFallFromTheTreeAndGrowAgain()
        {
            var land = With(20);
            foreach (var tree in land.Things.Where(t => t.picture == SanctuaryBook.AppleTree).ToList())
            {
                land.Apples.Clear();
                StandAt(land, tree.Foot + new Vector2(0f, 60f));
                Assert.AreEqual(Deed.Munch, land.Offer);
                land.Act();
                Assert.AreEqual(Sanctuary.ApplesInTree, land.Apples.Count);
                Assert.IsTrue(land.Hangs(tree, 4));
                foreach (var apple in land.Apples)
                {
                    Assert.AreEqual(tree, apple.tree);
                    Assert.Less((apple.Now - apple.from).magnitude, 1f, "it begins where it hung");
                    Assert.Less(apple.from.y, tree.y - tree.height * 0.3f);
                    Assert.Less(Mathf.Abs(apple.from.x - tree.x), tree.height * 0.5f);
                    Assert.Less((apple.at - tree.Foot).magnitude, 190f, "and lands under it");
                    Assert.IsFalse(Sanctuary.IsWater(apple.at));
                }
                land.Step(0.3f, Vector2.zero);
                Assert.IsFalse(land.Hangs(tree, 0));
                Assert.Less(land.Size(tree), 0.1f, "the tree is empty");
                StandAt(land, tree.Foot + new Vector2(0f, 60f));
                Assert.AreNotEqual(Deed.Munch, land.Offer);
                Run(land, 20f);
                Assert.AreEqual(1f, land.Size(tree));
            }
        }

        [Test]
        public void SheGoesRoundEveryRock()
        {
            var land = With(20);
            var rocks = land.Woods.Where(t => SanctuaryBook.IsRock(t.picture)).ToList();
            Assert.Greater(rocks.Count, 15);
            foreach (var rock in rocks)
            {
                // Straight at it: past it in the end, and never on it.
                StandAt(land, rock.Foot + new Vector2(-90f, -6f));
                for (float t = 0f; t < 2.5f; t += 0.05f)
                {
                    land.Step(0.05f, Vector2.right);
                    Assert.Greater(new Vector2(land.Her.x - rock.x, (land.Her.y - rock.y + 8f) * 1.5f).magnitude, rock.height * 0.62f, $"on the rock at {rock.Foot}");
                }
                Assert.Greater(land.Her.x, rock.x + 30f, $"stuck at the rock at {rock.Foot}");
            }
            foreach (var stone in Sanctuary.Stones) Assert.Greater((land.Free((Vector2)stone + Vector2.one) - (Vector2)stone).magnitude, stone.z);
            foreach (var friend in land.Friends) Assert.Less((land.Free(friend.home.spot) - friend.home.spot).magnitude, 60f);
        }

        [Test]
        public void WhatLooksGoodToEatCanBeEatenAndGrowsAgain()
        {
            var land = With(20);
            var eaten = new List<string>();
            land.Munched += (_, food) => eaten.Add(food);
            foreach (var thing in land.Things.Where(t => t.picture == SanctuaryBook.Berries || SanctuaryBook.IsMushroom(t.picture)).ToList())
            {
                string food = SanctuaryBook.FoodOf(thing.picture);
                StandAt(land, thing.Foot + new Vector2(0f, 30f));
                Assert.AreEqual(Deed.Pick, land.Offer, $"{thing.picture} at {thing.Foot}");
                Assert.AreEqual("Munch!", Sanctuary.Word(land.Offer));
                var snack = land.Snack;
                Assert.AreEqual(food, SanctuaryBook.FoodOf(snack.picture));
                eaten.Clear();
                land.Act();
                Run(land, 1f);
                CollectionAssert.Contains(eaten, food);
                Assert.Less(land.Size(snack), 1f, "it is gone");
                Run(land, 20f);
                Assert.AreEqual(1f, land.Size(snack), "and grows again");
            }
        }

        [Test]
        public void SheEatsAMushroomSheWalksOverAndWhatSheDigsUp()
        {
            var land = With(20);
            var eaten = new List<string>();
            land.Munched += (_, food) => eaten.Add(food);
            var mushroom = land.Things.First(t => SanctuaryBook.IsMushroom(t.picture));
            StandAt(land, mushroom.Foot - new Vector2(50f, 0f));
            Run(land, 0.5f, Vector2.right);
            CollectionAssert.Contains(eaten, SanctuaryBook.MushroomFood);
            var bed = land.Things.First(t => t.picture == SanctuaryBook.Garden);
            StandAt(land, bed.Foot - new Vector2(0f, bed.height / 2f));
            eaten.Clear();
            land.Act();
            Run(land, 2.6f);
            CollectionAssert.Contains(eaten, SanctuaryBook.CarrotFood);
        }

        [Test]
        public void NoTreeStandsOverTheMushrooms()
        {
            var land = With(20);
            foreach (var mushroom in land.Things.Where(t => SanctuaryBook.IsMushroom(t.picture)))
            {
                Assert.IsFalse(Sanctuary.IsWater(mushroom.Foot, 10f));
                foreach (var tree in land.Things.Where(t => t.picture == SanctuaryBook.Oak || t.picture == SanctuaryBook.AppleTree))
                    Assert.IsFalse(mushroom.y < tree.y && mushroom.y > tree.y - tree.height && Mathf.Abs(mushroom.x - tree.x) < tree.height * 0.45f, $"{mushroom.Foot} is behind the tree at {tree.Foot}");
            }
        }

        [Test]
        public void TheStrawHouseIsOpenInFrontAndHasWalls()
        {
            var land = With(20);
            var house = land.Things.First(t => t.picture == SanctuaryBook.Shelter);
            StandAt(land, house.Foot + new Vector2(-43f, -30f));
            Assert.Less((land.Her - house.Foot - new Vector2(-43f, -30f)).magnitude, 1f);
            Assert.AreEqual(Deed.Rest, land.Offer);
            StandAt(land, house.Foot + new Vector2(100f, -60f));
            Assert.Greater((land.Her - house.Foot - new Vector2(100f, -60f)).magnitude, 30f);
        }

        [Test]
        public void EveryPoseIsDrawnAndPaintedForEveryFriend()
        {
            foreach (var (picture, wide, tall, _) in PigSheet.Drawn)
            {
                var texture = Resources.Load<Texture2D>(picture);
                Assert.IsNotNull(texture, picture);
                Assert.AreEqual((float)texture.height / texture.width, (float)tall / wide, 0.01f, picture);
                Assert.LessOrEqual(wide, PigSheet.PoseWide);
                Assert.LessOrEqual(tall + PigSheet.Foot, PigSheet.Cell);
            }
            int pigs = quests.quests.Count;
            foreach (int size in new[] { PigSheet.Columns * PigSheet.Cell, Mathf.CeilToInt(pigs * PigSheet.PerPig / (float)PigSheet.Columns) * PigSheet.Cell,
                PigSheet.PoseColumns * PigSheet.PoseWide })
                Assert.LessOrEqual(size, 2048, "a bigger sheet is shrunk when it is imported");
            int next = 0;
            foreach (var (_, first, count) in PigSheet.PoseSheets)
            {
                Assert.AreEqual(next, first);
                next += count;
                Assert.LessOrEqual(Mathf.CeilToInt(pigs * count / (float)PigSheet.PoseColumns) * PigSheet.Cell, 2048);
            }
            Assert.AreEqual(next, PigSheet.Drawn.Length);
            Assert.AreEqual(next, System.Enum.GetValues(typeof(PigPose)).Length);
        }

        [Test]
        public void TheFounderGreetsHer()
        {
            Assert.That(HappyHerdGame.Welcome(true, 0, 11), Does.Contain("your friends are waiting"));
            Assert.That(HappyHerdGame.Welcome(false, 3, 14), Does.Contain("3 friends"));
            Assert.That(HappyHerdGame.Welcome(false, 1, 14), Does.Contain("A friend"));
        }
    }
}
