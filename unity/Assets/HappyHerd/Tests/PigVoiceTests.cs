using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class PigVoiceTests
    {
        const string Key = "hh_sound_test";

        [TearDown]
        public void TearDown() => PlayerPrefs.DeleteKey(Key);

        [Test]
        public void TheChosenModeIsSaved()
        {
            var voice = new GameObject("Voice").AddComponent<PigVoice>();
            try
            {
                voice.SetMode(SoundMode.Gentle, Key);
                Assert.AreEqual(SoundMode.Gentle, voice.Mode);
                Assert.AreEqual(SoundMode.Gentle, PigVoice.LoadMode(Key));
            }
            finally { Object.DestroyImmediate(voice.gameObject); }
        }

        [Test]
        public void GentleModeNeverPlaysTheScreamsAndIsQuieter()
        {
            foreach (Call call in System.Enum.GetValues(typeof(Call)))
            {
                var full = PigVoice.Resolve(call, SoundMode.Full).Value;
                var gentle = PigVoice.Resolve(call, SoundMode.Gentle).Value;
                Assert.AreEqual(call, full.call);
                if (call == Call.Hit || call == Call.Taken)
                {
                    Assert.AreNotEqual(call, gentle.call, call + " should not scream in gentle mode");
                    Assert.Less(gentle.volume, full.volume);
                }
                else Assert.LessOrEqual(gentle.volume, full.volume);
            }
        }

        [Test]
        public void OffModePlaysNothing()
        {
            foreach (Call call in System.Enum.GetValues(typeof(Call)))
                Assert.IsNull(PigVoice.Resolve(call, SoundMode.Off));
        }

        [Test]
        public void SavedModeIsRestoredAndBadValuesFallBack()
        {
            Assert.AreEqual(SoundMode.Full, PigVoice.LoadMode(Key));
            PlayerPrefs.SetInt(Key, (int)SoundMode.Gentle);
            Assert.AreEqual(SoundMode.Gentle, PigVoice.LoadMode(Key));
            PlayerPrefs.SetInt(Key, 99);
            Assert.AreEqual(SoundMode.Off, PigVoice.LoadMode(Key));
        }

        [Test]
        public void EveryCallHasSeveralClips()
        {
            var voice = new GameObject("Voice").AddComponent<PigVoice>();
            // Awake does not run on its own in edit mode tests.
            typeof(PigVoice).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(voice, null);
            foreach (Call call in System.Enum.GetValues(typeof(Call)))
                Assert.GreaterOrEqual(voice.ClipCount(call), 3, call.ToString());
            Object.DestroyImmediate(voice.gameObject);
        }
    }
}
