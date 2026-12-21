using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class TerrainTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            config.mudSpots = new[] { new Vector2(100f, 100f) };
            config.places[0].map = "";   // these tests are about mud and hay, so no Shed walls in the way
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        HerdSim Sim(Vector2 at, bool hunters = false)
        {
            var sim = new HerdSim(config, new System.Random(1)) { HuntersEnabled = hunters };
            sim.PlayerPosition = at;
            return sim;
        }

        static void Run(HerdSim sim, float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 10); i++) sim.Step(0.1f, direction);
        }

        [Test]
        public void MudCheersHerUp()
        {
            config.happyAbove = 101f;   // always unhappy, so happiness drains unless something helps
            var dry = Sim(new Vector2(300f, 300f));
            var wet = Sim(new Vector2(100f, 100f));
            Run(dry, 5f);
            Run(wet, 5f);
            Assert.IsTrue(wet.InMud);
            Assert.IsFalse(dry.InMud);
            Assert.Greater(wet.Happy, dry.Happy + 40f);
        }

        [Test]
        public void MudSlowsHerDown()
        {
            var dry = Sim(new Vector2(300f, 300f));
            var wet = Sim(new Vector2(60f, 100f));
            Run(dry, 0.1f); Run(wet, 0.1f);       // let both settle
            float dryStart = dry.PlayerPosition.x, wetStart = wet.PlayerPosition.x;
            Run(dry, 0.5f, Vector2.right);
            Run(wet, 0.5f, Vector2.right);
            Assert.IsTrue(wet.PlayerPosition.x > wetStart);
            // while inside the mud she covers about mudSpeed of the normal distance
            float dryMoved = dry.PlayerPosition.x - dryStart, wetMoved = wet.PlayerPosition.x - wetStart;
            Assert.Less(wetMoved, dryMoved);
        }

        [Test]
        public void HayHidesHerFromButchersUntilItIsGone()
        {
            var sim = Sim(new Vector2(240f, 240f));
            sim.AddHay(new Vector2(240f, 240f));
            sim.AddButcher(new Vector2(260f, 240f));
            Run(sim, 1f);
            Assert.IsTrue(sim.Hidden);
            Assert.AreEqual(100f, sim.Life, "a butcher cannot strike her in the hay");

            sim.PlayerPosition = new Vector2(240f + config.hayRadius + 15f, 240f);   // steps out early
            Run(sim, 6f);
            Assert.IsFalse(sim.Hidden);
            Assert.Less(sim.Life, 100f, "once she is out in the open he finds her");
        }

        [Test]
        public void StandingOutsideTheHayDoesNotHideHer()
        {
            var sim = Sim(new Vector2(240f, 240f));
            sim.AddHay(new Vector2(240f + config.hayRadius + 40f, 240f));
            sim.AddButcher(new Vector2(260f, 240f));
            Run(sim, 3f);
            Assert.IsFalse(sim.Hidden);
            Assert.Less(sim.Life, 100f);
        }

        [Test]
        public void HuntersSlowlyWalkAwayFromAHiddenPigAndThenCarryOn()
        {
            var sim = Sim(new Vector2(240f, 240f));
            sim.AddHay(new Vector2(240f, 240f));
            var farmer = sim.AddFarmer(new Vector2(280f, 240f));
            var butcher = sim.AddButcher(new Vector2(200f, 240f));
            Run(sim, 2f);
            Assert.AreEqual(0, sim.BabiesTaken, "a hidden pig is not found");
            Assert.Greater(farmer.position.x, 280f + 20f);
            Assert.Less(butcher.position.x, 200f - 20f);
            Assert.Less(farmer.position.x, 280f + 2f * config.hideLeaveSpeed + 5f, "slowly");
            // the hay disappears and the chase carries on
            Run(sim, config.haySeconds);
            Assert.IsNull(sim.Hay);
            Assert.AreEqual(HunterState.Chasing, butcher.state);
            Run(sim, 15f);
            Assert.Less(sim.Life, 100f, "once the hay is gone the butcher is back");
        }

        [Test]
        public void HayAppearsWhenAButcherArrives()
        {
            config.butcherMinAge = 0f;
            config.firstButcherDelay = 0f;
            config.farmerMaxAge = 0f;     // lone butchers only
            var sim = Sim(new Vector2(240f, 240f), hunters: true);
            Run(sim, 0.3f);
            Assert.AreEqual(1, sim.Butchers.Count);
            Assert.IsNotNull(sim.Hay);
            Assert.GreaterOrEqual((sim.Hay.position - sim.PlayerPosition).magnitude, 60f);
        }
    }
}
