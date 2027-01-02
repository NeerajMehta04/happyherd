using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Being the vet at the Sanctuary: Clara's sore foot, and trimming whoever's hooves have grown long.</summary>
    public class VetTests
    {
        QuestBook quests;
        SanctuaryBook book;
        FoodGuide guide;

        [SetUp]
        public void SetUp()
        {
            quests = ScriptableObject.CreateInstance<QuestBook>();
            book = ScriptableObject.CreateInstance<SanctuaryBook>();
            book.ApplyDefaults();
            guide = ScriptableObject.CreateInstance<FoodGuide>();
            guide.ApplyDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(quests);
            Object.DestroyImmediate(book);
            Object.DestroyImmediate(guide);
        }

        Sanctuary With(IEnumerable<string> pigs, float chance = 0.5f) => new Sanctuary(book, pigs.Select(p => (p, 1f)).ToList(), null, quests.quests.Count, () => chance, guide);
        Sanctuary All(float chance = 0.5f) => With(quests.quests.Select(q => q.pigName), chance);

        static void Run(Sanctuary land, float seconds, Vector2 push = default)
        {
            for (float t = 0f; t < seconds; t += 0.05f) land.Step(0.05f, push);
        }

        static void VetAt(Sanctuary land, Vector2 spot)
        {
            land.Be(Role.Vet);
            land.GoTo(new Sanctuary.Place { name = "?", spot = spot });
            land.Step(0.02f, Vector2.zero);
        }

        Sanctuary AtWork(Sanctuary land)
        {
            Run(land, 3f);
            Assert.IsNotNull(land.Patient);
            VetAt(land, land.Patient.at + new Vector2(70f, 10f));
            Assert.AreEqual(Deed.Treat, land.Offer);
            land.Act();
            Assert.IsNotNull(land.Foot);
            return land;
        }

        static void Clean(Sanctuary land)
        {
            Assert.IsTrue(land.Take(Tool.Brush));
            land.Brushed(0.6f);
            land.Brushed(0.2f);
            if (!land.Foot.stone) return;
            Assert.AreEqual(0, land.Foot.step, "the stone is still in");
            land.Loosen();
            Run(land, 2f);
        }

        static void Trim(Sanctuary land)
        {
            Assert.IsTrue(land.Take(Tool.Trimmer));
            foreach (int hoof in new[] { 0, 0, 1, 1 }) Assert.IsTrue(land.Snip(hoof));
        }

        [Test]
        public void ClaraLimpsUntilTheVetHasHelpedHer()
        {
            var land = All();
            Run(land, 3f);
            Assert.AreEqual("Clara", land.Patient.name);
            Assert.IsTrue(land.Patient.sore);
            // She waits outside her house and walks a few slow steps.
            var clara = land.Patient;
            float most = 0f, far = 0f;
            var before = clara.at;
            Run(land, 8f);
            for (float t = 0f; t < 12f; t += 0.05f)
            {
                before = clara.at;
                land.Step(0.05f, Vector2.zero);
                most = Mathf.Max(most, (clara.at - before).magnitude / 0.05f);
                far = Mathf.Max(far, (clara.at - clara.waits.Value).magnitude);
            }
            Assert.Greater(most, 10f);
            Assert.Less(most, 50f);
            Assert.Less(far, 60f);

            var learned = new List<int>();
            string said = "";
            Sanctuary.Friend healed = null;
            land.LearnedFoot += learned.Add;
            land.Said += line => said = line;
            land.Healed += friend => healed = friend;
            AtWork(land);
            Run(land, 4f);
            Assert.IsTrue(land.Doctor.Kneels);
            Assert.IsTrue(land.Care.Kneels, "the carer rubs her belly");
            Assert.Less(Mathf.Sign(land.Doctor.at.x - clara.at.x) * Mathf.Sign(land.Care.at.x - clara.at.x), 0f, "one on each side");

            Clean(land);
            Assert.AreEqual(1, land.Foot.step);
            Trim(land);
            Assert.AreEqual(2, land.Foot.step);
            Assert.IsTrue(land.Take(Tool.File));
            for (int i = 0; i < 10; i++) land.Filed(0.11f);
            Assert.AreEqual(3, land.Foot.step);
            Assert.IsTrue(land.Take(Tool.Treat));
            Assert.IsTrue(land.Foot.Done);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, learned);
            Run(land, 3f);
            Assert.IsNull(land.Foot);
            Assert.AreEqual(clara, healed);
            Assert.IsFalse(clara.sore);
            StringAssert.Contains("all four feet", said);
            Run(land, 12f);
            Assert.Less((clara.at - clara.home.spot).magnitude, 20f, "back in her straw");
        }

        [Test]
        public void TheWrongToolOnlyGetsAWord()
        {
            var land = AtWork(All());
            string said = "";
            land.Said += line => said = line;
            foreach (var tool in new[] { Tool.Trimmer, Tool.File, Tool.Treat })
            {
                said = "";
                Assert.IsFalse(land.Take(tool));
                StringAssert.StartsWith("Not yet", said);
            }
            Assert.IsNull(land.Foot.held);
            Assert.IsFalse(land.Snip(0));
            land.Filed(1f);
            land.Brushed(0f);
            Assert.AreEqual(0, land.Foot.step);
            Assert.AreEqual(1f, land.Foot.mud);
            Clean(land);
            Assert.IsFalse(land.Take(Tool.Brush), "that is done");
        }

        [Test]
        public void TheStoneComesOutBeforeOrAfterTheMud()
        {
            var land = AtWork(All());
            land.Take(Tool.Brush);
            land.Loosen();
            Assert.AreEqual(0, land.Foot.step, "still muddy");
            land.Brushed(0.1f);
            Assert.AreEqual(1, land.Foot.step);
            Run(land, 3f);
            Assert.AreEqual(1, land.Foot.step);

            land = AtWork(All());
            land.Take(Tool.Brush);
            land.Brushed(0.1f);
            land.Loosen();
            land.Brushed(0.05f);
            Run(land, 3f);
            Assert.AreEqual(1, land.Foot.step, "counted once");
        }

        [Test]
        public void SheCanWaitAndNothingIsLost()
        {
            var land = AtWork(All());
            var clara = land.Patient;
            land.LayDown();
            Assert.IsNull(land.Foot);
            Run(land, 2f);
            Assert.AreEqual(clara, land.Patient);
            Assert.IsTrue(clara.sore);
            Assert.AreEqual(Deed.Treat, land.Offer);
            land.Act();
            land.Be(Role.Pig);
            Assert.IsNull(land.Foot);
            Run(land, 1f);
        }

        [Test]
        public void LaterSomeoneNeedsATrimWithoutMedicine()
        {
            var land = All(0.9f);
            land.LearnedFeet.Add(FoodGuide.Medicine);
            AtWork(land);
            Assert.IsFalse(land.Patient.sore);
            Assert.IsFalse(land.Foot.stone);
            Clean(land);
            Trim(land);
            land.Take(Tool.File);
            land.Filed(1f);
            string said = "";
            land.Said += line => said = line;
            land.Take(Tool.Treat);
            StringAssert.DoesNotContain("edicine", said);
            Run(land, 3f);
            Assert.IsNull(land.Patient);
        }

        [Test]
        public void EveryoneWhoMayWaitHasRoomAndCanBeSeen()
        {
            foreach (var quest in quests.quests)
            {
                var land = With(new[] { quest.pigName });
                Run(land, 3f);
                var home = land.Friends[0].home;
                if (home.life == HomeLife.Swim || home.life == HomeLife.Mud) { Assert.IsNull(land.Patient, quest.pigName); continue; }
                Assert.IsNotNull(land.Patient, quest.pigName);
                var spot = land.Patient.waits.Value;
                Assert.IsFalse(land.Hidden(spot), quest.pigName + " is hidden");
                Assert.IsFalse(Sanctuary.IsWater(spot));
                Assert.Less((spot - home.spot).magnitude, 330f, quest.pigName);

                AtWork(land);
                Run(land, 5f);
                Assert.IsTrue(land.Doctor.Kneels && land.Care.Kneels, quest.pigName);
                Assert.IsFalse(land.Hidden(land.Doctor.at), "the vet at " + quest.pigName);
                Assert.IsFalse(land.Hidden(land.Care.at), "the carer at " + quest.pigName);
            }
        }

        [Test]
        public void TheVetLooksAtTheOthersAndCallsThem()
        {
            var land = All();
            var zoe = land.Friends.Find(f => f.name == "Zoe");
            VetAt(land, zoe.at + new Vector2(80f, 0f));
            Assert.AreEqual(Deed.Listen, land.Offer);
            land.Act();
            Run(land, 1f);
            Assert.IsTrue(land.Doctor.Kneels);
            Run(land, 2f);
            Assert.IsFalse(land.Doctor.Kneels);
            // He keeps his shoes dry, and goes where he is led.
            var before = land.Doctor.at;
            Run(land, 1f, Vector2.left);
            Assert.Less(land.Doctor.at.x, before.x - 100f);
            land.GoTo(new Sanctuary.Place { name = "?", spot = new Vector2(640f, 1690f) });
            Assert.IsFalse(Sanctuary.IsWater(land.Doctor.at));
        }

        [Test]
        public void ThePageAndThePicturesAreThere()
        {
            Assert.AreEqual(5, guide.feet.Count);
            foreach (var row in guide.feet)
            {
                Assert.LessOrEqual(row.text.Length, 72, row.title);
                Assert.LessOrEqual(row.details.Length, 175, row.title);
                foreach (string picture in row.pictures) Assert.IsNotNull(Resources.Load<Texture2D>(picture), picture);
            }
            foreach (string name in new[] { "Characters/vet-stand", "Characters/vet-walk-1", "Characters/vet-walk-2", "Characters/vet-kneel", "Places/foot-hoof-1", "Places/foot-hoof-2", "Places/foot-stone", "Icons/vet-foot", "Places/sanctuary-truck" })
                Assert.IsNotNull(Resources.Load<Texture2D>(name), name);
            foreach (string name in new[] { "Places/foot-well", "Places/foot-sore" })
            {
                var texture = Resources.Load<Texture2D>(name);
                Assert.IsTrue(texture.isReadable, name);
                Assert.AreEqual(465, texture.width);
                Assert.AreEqual(360, texture.height);
            }
            Assert.IsNotNull(SanctuaryBook.Load().always.Find(t => t.picture == SanctuaryBook.Truck), "the truck stands in the saved book");
            Assert.AreEqual(5, FoodGuide.Load().feet.Count);
        }

        [Test]
        public void TheFootHasHerOwnCoat()
        {
            var pink = new Color32(244, 180, 176, 255);
            var hoof = new Color32(122, 86, 62, 255);
            var red = Painter.Hex("#7B2D1D");
            var tinted = FootView.Tint(pink, red);
            Assert.Less(tinted.r, 170);
            Assert.Greater(tinted.r, tinted.g + 40);
            Assert.AreEqual(hoof, FootView.Tint(hoof, red), "a hoof stays a hoof");
            Assert.AreEqual(pink, FootView.Tint(pink, Color.white));
            // Neighbours that are nearly alike stay nearly alike: no squares.
            foreach (var skin in new[] { new Color32(250, 200, 190, 255), new Color32(253, 215, 207, 255), new Color32(226, 140, 134, 255), new Color32(244, 180, 176, 255) })
                foreach (int off in new[] { -6, 6 })
                {
                    var one = FootView.Tint(skin, red);
                    var two = FootView.Tint(new Color32(skin.r, skin.g, (byte)(skin.b + off), 255), red);
                    Assert.Less(Mathf.Abs(one.g - two.g), 12, $"{skin} {off}");
                }
        }

        [Test]
        public void TheBarShowsHowFarSheHasGot()
        {
            var foot = new Sanctuary.Trim { sore = true, stone = true };
            Assert.AreEqual(0f, FootView.HowFar(foot, Tool.Brush));
            foot.mud = 0.65f;
            float half = FootView.HowFar(foot, Tool.Brush);
            Assert.That(half, Is.InRange(0.3f, 0.5f));
            foot.mud = 0f;
            Assert.Less(FootView.HowFar(foot, Tool.Brush, 1f), 1f, "the stone is still in there");
            foot.stone = false;
            Assert.AreEqual(1f, FootView.HowFar(foot, Tool.Brush), 0.001f);
            foot.step = 1;
            Assert.AreEqual(1f, FootView.HowFar(foot, Tool.Brush), "done stays done");
            foot.extra[0] = 0.5f;
            Assert.AreEqual(0.25f, FootView.HowFar(foot, Tool.Trimmer), 0.001f);
            foot.rough = 0.4f;
            Assert.AreEqual(0.6f, FootView.HowFar(foot, Tool.File), 0.001f);
        }
    }
}
