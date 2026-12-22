using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class CharacterTests
    {
        [Test]
        public void TheButcherSwingsOnlyWhenClose()
        {
            Assert.IsTrue(HunterViews.Swinging(50f, 0f));
            Assert.IsFalse(HunterViews.Swinging(50f, 0.3f));
            Assert.IsFalse(HunterViews.Swinging(120f, 0f));
        }

        [Test]
        public void ALostBabyTurnsGreyAndLeavesOnlyItsTag()
        {
            Assert.Less(Vector3.Distance(new Vector3(1f, 0f, 0f), HunterViews.MemorialFade(0f)), 0.001f);
            Assert.Less(Vector3.Distance(new Vector3(0f, 1f, 0f), HunterViews.MemorialFade(1.5f)), 0.001f);
            Assert.Less(Vector3.Distance(new Vector3(0f, 0f, 1f), HunterViews.MemorialFade(3f)), 0.001f);
            Assert.Less(Vector3.Distance(Vector3.zero, HunterViews.MemorialFade(HunterViews.MemorialSeconds)), 0.001f);
        }

        [Test]
        public void TheBadgeFaceGrowsWithThePiglet()
        {
            Assert.AreEqual("piglet-face-newborn", HunterViews.FaceFor(HerdSim.BabyPhase(90f, 90f)));
            Assert.AreEqual("piglet-face", HunterViews.FaceFor(HerdSim.BabyPhase(60f, 90f)));
            Assert.AreEqual("piglet-face-worried", HunterViews.FaceFor(HerdSim.BabyPhase(10f, 90f)));
        }

        [Test]
        public void EveryCratePictureLoads()
        {
            foreach (var name in CrateView.Pictures)
                Assert.IsNotNull(CharacterArt.Load(name, 140f, 70f), name);
        }

        [Test]
        public void TheCratedSowBlinksWhileNursingAndShovesWhenWeaned()
        {
            Assert.AreEqual(0, CrateView.Frame(CrateStage.Nursing, 0.1f));
            Assert.AreEqual(1, CrateView.Frame(CrateStage.Nursing, 0.4f));
            Assert.AreEqual(4, CrateView.Frame(CrateStage.Nursing, 4f));
            Assert.AreEqual(5, CrateView.Frame(CrateStage.Weaned, 0.1f));
            Assert.AreEqual(6, CrateView.Frame(CrateStage.Weaned, 1f));
        }

        [Test]
        public void CapeFlutterSwingsThroughTheMiddle()
        {
            var frames = new[] { 0, 1, 2, 3, 4 };
            for (int i = 0; i < frames.Length; i++) frames[i] = CharacterArt.Flutter((i + 0.5f) / 6f);
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 2, 0 }, frames);
        }

        [Test]
        public void EveryCharacterPictureLoads()
        {
            foreach (var name in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "sow-oink", "sow-sneak", "sow-charge",
                "farmer-lantern", "farmer-spotted", "investigator", "vet", "journalist", "whistleblower", "sow-super", "sow-super-up", "sow-super-down", "piglet-face", "piglet-face-newborn", "piglet-face-worried", "piglet-face-lost", "ear-tag", "crate-empty", "butcher-raised", "butcher", "farmer", "chef", "child", "piglet" })
                Assert.IsNotNull(CharacterArt.Load(name, 40f, 16f), name);
        }

        [Test]
        public void APictureIsDrawnAtTheAskedHeight()
        {
            var sprite = CharacterArt.Load("butcher", 48f, 16f);
            Assert.AreEqual(48f, sprite.bounds.size.y * HappyHerdGame.PixelsPerUnit, 0.1f);
            Assert.AreEqual(-16f, sprite.bounds.min.y * HappyHerdGame.PixelsPerUnit, 0.1f);
        }

        [Test]
        public void DangerShowsOverPleasureAndTiredness()
        {
            Assert.AreEqual(Mood.Scared, CharacterArt.SowMood(false, true, true, true));
            Assert.AreEqual(Mood.Oink, CharacterArt.SowMood(true, true, false, false));
            Assert.AreEqual(Mood.Sleepy, CharacterArt.SowMood(false, false, false, true));
            Assert.AreEqual(Mood.Calm, CharacterArt.SowMood(false, false, false, false));
        }

        [Test]
        public void SheSneaksInTheDarkAndChargesAtTheDoor()
        {
            Assert.AreEqual(Mood.Sneak, CharacterArt.SowMood(false, false, false, true, sneaking: true));
            Assert.AreEqual(Mood.Scared, CharacterArt.SowMood(false, true, false, false, sneaking: true));
            Assert.AreEqual(Mood.Happy, CharacterArt.SowMood(false, false, true, false, sneaking: true));
            Assert.AreEqual(Mood.Charge, CharacterArt.SowMood(false, true, false, false, sneaking: true, charging: true));
            Assert.AreEqual(Mood.Oink, CharacterArt.SowMood(true, false, false, false, charging: true));
        }

        [Test]
        public void TheFarmerCarriesALanternInTheDarkAndPointsWhenHeSeesHer()
        {
            Assert.AreEqual("farmer", HunterViews.FarmerPicture(false, HunterState.Chasing));
            Assert.AreEqual("farmer-lantern", HunterViews.FarmerPicture(true, HunterState.Patrolling));
            Assert.AreEqual("farmer-spotted", HunterViews.FarmerPicture(true, HunterState.Chasing));
            Assert.AreEqual("farmer-lantern", HunterViews.FarmerPicture(true, HunterState.Fleeing));
        }

        [Test]
        public void TheShedHasDrawnCratesTroughsAndADoor()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            var shed = config.Place(0);
            var pieces = PlaceArt.Pieces(new MapGrid(shed.map, config.fieldSize), shed, HappyHerdGame.PixelsPerUnit);
            Assert.AreEqual(4, pieces.FindAll(p => p.kind == MapGrid.Crate).Count, "one crate per row of crate squares");
            Assert.AreEqual(4, pieces.FindAll(p => p.kind == MapGrid.Trough).Count);
            var door = pieces.Find(p => p.kind == MapGrid.Door);
            Assert.IsNotNull(door);
            Assert.AreEqual(3, door.frames.Length);
            foreach (var frame in door.frames) Assert.IsNotNull(frame);
            Assert.AreEqual(192f, door.centre.x, 0.01f, "centred on the door squares");
        }

        [Test]
        public void TheWaddleStopsWhenStandingStill()
        {
            float step = CharacterArt.Step(0f, 2f, 0.02f);
            Assert.Greater(step, 0f);
            Assert.AreEqual(0f, CharacterArt.Step(step, 0f, 0.02f));
        }

        [Test]
        public void AFriendGetsHerOwnCoat()
        {
            var sprite = CharacterArt.Coat(new Color(0.72f, 0.73f, 0.79f), 40f, 16f);
            Assert.IsNotNull(sprite);
            Assert.AreEqual(40f, sprite.bounds.size.y * HappyHerdGame.PixelsPerUnit, 0.1f);
        }
    }
}
