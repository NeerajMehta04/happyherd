using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class CharacterTests
    {
        [Test]
        public void EveryCharacterPictureLoads()
        {
            foreach (var name in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "butcher", "farmer", "chef", "child", "piglet" })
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
