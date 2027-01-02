using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Gentle starts and stops, and the bones in the one drawing of a pig.</summary>
    public class MotionTests
    {
        GameConfig config;

        [SetUp] public void SetUp() { config = ScriptableObject.CreateInstance<GameConfig>(); config.places = new PlaceSettings[0]; }
        [TearDown] public void TearDown() => Object.DestroyImmediate(config);

        HerdSim Sim()
        {
            var sim = new HerdSim(config, new System.Random(4)) { HuntersEnabled = false };
            return sim;
        }

        [Test]
        public void SheGetsGoingAndStopsSoftlyAndSoonRunsAtFullSpeed()
        {
            var sim = Sim();
            const float dt = 1f / 60f;
            float last = sim.PlayerPosition.x, speed = 0f, first = 0f;
            for (int i = 0; i < 15; i++)
            {
                sim.Step(dt, Vector2.right);
                float now = (sim.PlayerPosition.x - last) / dt;
                if (i == 0) first = now;
                Assert.GreaterOrEqual(now, speed - 0.5f, "never slower again");
                speed = now; last = sim.PlayerPosition.x;
            }
            Assert.Less(first, config.playerSpeed * 0.3f);
            Assert.AreEqual(config.playerSpeed, speed, 2f);
            float from = sim.PlayerPosition.x;
            for (int i = 0; i < 30; i++) sim.Step(dt, Vector2.zero);
            Assert.That(sim.PlayerPosition.x - from, Is.InRange(1f, 8f), "she runs out a few pixels, and no more");
            last = sim.PlayerPosition.x;
            sim.Step(dt, Vector2.zero);
            Assert.AreEqual(last, sim.PlayerPosition.x);
        }

        [Test]
        public void SheRoundsACornerAndTurnsAwayFromAWallAtOnce()
        {
            var sim = Sim();
            const float dt = 1f / 60f;
            for (int i = 0; i < 20; i++) sim.Step(dt, Vector2.right);
            var before = sim.PlayerPosition;
            sim.Step(dt, Vector2.down * -1f);
            var way = sim.PlayerPosition - before;
            Assert.Greater(way.x, 0f);
            Assert.Greater(way.y, 0f);
            for (int i = 0; i < 400; i++) sim.Step(dt, Vector2.right);
            float wall = sim.PlayerPosition.x;
            sim.Step(dt, Vector2.left);
            Assert.Less(sim.PlayerPosition.x, wall, "the wall has taken all her speed");
        }

        static PigMotion Run(PigMotion m, float seconds, bool moving, PigPose? pose = null, System.Action each = null, float phase = 0f)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) { phase += moving ? 0.15f : 0f; m.Update(1f / 60f, moving, phase, pose); each?.Invoke(); }
            return m;
        }

        [Test]
        public void HerLegsStepInPairsAndComeToRest()
        {
            var m = new PigMotion();
            float most = 0f, lift = 0f;
            Run(m, 2f, true, null, () =>
            {
                most = Mathf.Max(most, m.Legs.x); lift = Mathf.Max(lift, m.Legs.y);
                Assert.AreEqual(-m.Legs.x, m.Legs.z, 0.0001f, "one pair goes back as the other comes");
                Assert.AreEqual(0f, Mathf.Min(m.Legs.y, m.Legs.w), 0.0001f, "never all in the air");
            });
            Assert.AreEqual(PigMotion.Stride, most, 0.004f);
            Assert.AreEqual(PigMotion.Lift, lift, 0.004f);
            Run(m, 0.3f, false);
            Assert.AreEqual(Vector4.zero, m.Legs);
        }

        [Test]
        public void SheSinksDownBeforeSheLiesAndRisesAgain()
        {
            var m = new PigMotion();
            Run(m, 0.5f, false);
            Run(m, PigMotion.SinkSeconds * 0.5f, false, PigPose.Asleep);
            Assert.IsNull(m.Shown, "she is still getting down");
            Assert.Greater(m.Low, 0.02f);
            Run(m, 0.4f, false, PigPose.Asleep);
            Assert.AreEqual(PigPose.Asleep, m.Shown);
            Run(m, 0.15f, false);
            Assert.IsNull(m.Shown);
            Assert.Greater(m.Low, 0.03f, "she gets up from low");
            Run(m, 1f, false);
            Assert.AreEqual(0f, m.Low, 0.0001f);
            Run(m, 1f, false, PigPose.Asleep);
            Run(m, 0.05f, true);
            Assert.IsNull(m.Shown, "when she must go she is up at once");
            Run(new PigMotion(), 0.02f, false, PigPose.Swimming);
        }

        [Test]
        public void EverythingStaysWithinHerBodyWhateverHappens()
        {
            var m = new PigMotion(3f);
            var random = new System.Random(2);
            int blinks = 0; float shut = 0f;
            for (int i = 0; i < 6000; i++)
            {
                if (random.Next(20) == 0) m.Bump(1.5f);
                if (random.Next(20) == 0) m.Turned();
                m.Update((float)random.NextDouble() * 0.15f, random.Next(3) > 0, i * 0.4f, random.Next(30) == 0 ? (PigPose?)random.Next(5) : null);
                if (shut < 0.5f && m.Ears.w >= 0.5f) blinks++;
                shut = m.Ears.w;
                Assert.LessOrEqual(Mathf.Abs(m.Ears.x), 0.5f);
                Assert.LessOrEqual(Mathf.Abs(m.Ears.y), 0.5f);
                Assert.Less(Mathf.Abs(m.Head.x), 0.35f);
                Assert.That(m.Shape.y, Is.InRange(0.79f, 1.21f));
                Assert.That(m.Low, Is.InRange(0f, PigMotion.Sunk + 0.001f));
            }
            Assert.Greater(blinks, 40);
        }

        [Test]
        public void TheSkeletonFitsEveryFaceAndLeavesTheDrawingAlone()
        {
            foreach (var name in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "sow-oink", "sow-sneak", "sow-super", "sow-super-up", "sow-super-down" })
            {
                var node = new GameObject(name).AddComponent<SpriteRenderer>();
                node.sprite = CharacterArt.Load(name, 51f, 16f);
                var bounds = node.sprite.bounds;
                var plain = node.sharedMaterial;
                var body = new PigBody(node);
                var m = new PigMotion();
                m.Update(0.05f, true, 1f);
                body.Bend(m);
                Assert.AreEqual("Happy Herd/Pig Body", node.sharedMaterial.shader.name);
                Assert.Greater(node.sprite.vertices.Length, 1000, name + " lies on a net");
                Assert.Less(node.sprite.vertices.Length, 65000);
                Assert.AreEqual(bounds.size.y, node.sprite.bounds.size.y, 0.001f);
                foreach (var uv in node.sprite.uv) { Assert.That(uv.x, Is.InRange(0f, 1f)); Assert.That(uv.y, Is.InRange(0f, 1f)); }
                body.Flat();
                Assert.AreEqual(plain, node.sharedMaterial);
                Object.DestroyImmediate(node.gameObject);
            }
        }
    }
}
