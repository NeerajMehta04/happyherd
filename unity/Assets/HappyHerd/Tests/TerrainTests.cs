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
            config = TestWorld.OpenField();
            config.hungerDrain = 0f;
            config.mudSpots = new[] { new Vector2(100f, 100f) };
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
            Run(sim, config.haySeconds + config.hayThinSeconds);
            Assert.IsNull(sim.Hay);
            Assert.AreEqual(HunterState.Chasing, butcher.state);
            Run(sim, 15f);
            Assert.Less(sim.Life, 100f, "once the hay is gone the butcher is back");
        }

        [Test]
        public void TheWindTakesTheHay()
        {
            var sim = Sim(new Vector2(240f, 240f));
            sim.AddHay(new Vector2(240f, 240f));
            Run(sim, 0.1f);
            float height = sim.Hay.Height;
            Run(sim, config.haySeconds - 0.4f);
            Assert.IsTrue(sim.Hidden, "still enough to hide in");
            Assert.Less(sim.Hay.Height, height * 0.7f, "but the pile is getting low");
            Run(sim, 0.6f);
            Assert.IsNotNull(sim.Hay, "some of it still lies there");
            Assert.IsFalse(sim.Hidden, "too thin to hide in");
            Run(sim, config.hayThinSeconds);
            Assert.IsNull(sim.Hay, "all blown away");
        }

        [Test]
        public void RocksInTheSnowAreWalkedRound()
        {
            config.places[0].winterRocks = new[] { new Vector3(240f, 240f + config.playerRadius, 18f) };
            float reach = 18f + config.bodyRadius;
            var summer = Sim(new Vector2(170f, 240f));
            Run(summer, 0.1f, Vector2.right);
            Assert.IsTrue(summer.Map.Fits(new Vector2(240f, 240f), config.bodyRadius), "no rocks in spring");

            foreach (float y in new[] { 240f, 232f, 251f })
            {
                var sim = new HerdSim(config, new System.Random(1)) { HuntersEnabled = false };
                sim.BeginIn(Season.Winter);
                sim.PlayerPosition = new Vector2(170f, y);
                float nearest = 999f;
                for (int i = 0; i < 60; i++)
                {
                    sim.Step(0.05f, Vector2.right);
                    nearest = Mathf.Min(nearest, (sim.PlayerPosition - new Vector2(240f, 240f)).magnitude);
                }
                Assert.GreaterOrEqual(nearest, reach - 0.1f, "never on the rock");
                Assert.Greater(sim.PlayerPosition.x, 280f, "but she gets round it");
            }
        }

        [Test]
        public void HuntersGoRoundTheRocksToo()
        {
            config.places[0].winterRocks = new[] { new Vector3(240f, 240f + config.playerRadius, 18f) };
            var sim = Sim(new Vector2(320f, 240f));
            sim.BeginIn(Season.Winter);
            var butcher = sim.AddButcher(new Vector2(160f, 240f));
            float nearest = 999f;
            for (int i = 0; i < 400 && sim.Life >= 100f; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                nearest = Mathf.Min(nearest, (butcher.position - new Vector2(240f, 240f)).magnitude);
            }
            Assert.Less(sim.Life, 100f, "he still finds her");
            Assert.GreaterOrEqual(nearest, 18f + config.bodyRadius - 0.1f);
        }

        [Test]
        public void NothingIsLeftUnderARockWhenWinterComes()
        {
            config.places[0].winterRocks = new[] { new Vector3(240f, 240f + config.playerRadius, 18f) };
            var sim = Sim(new Vector2(238f, 240f));
            sim.BeginIn(Season.Autumn);
            Run(sim, 0.1f);
            Run(sim, config.dayLength * config.seasonDays);
            Assert.AreEqual(Season.Winter, sim.Season);
            foreach (var f in sim.Foods) Assert.IsTrue(sim.Map.Fits(f.position, config.bodyRadius - 0.1f), "food lies beside the rock");
            Run(sim, 1f);
            Assert.IsTrue(sim.Map.Fits(sim.PlayerPosition, config.bodyRadius - 0.1f), "and she is eased off it");
            for (int i = 0; i < 300; i++)
                Assert.IsTrue(sim.Map.Fits(sim.Map.RandomPoint(() => Random.value, 40f, 440f, config.bodyRadius), config.bodyRadius));
        }

        [Test]
        public void TheFarmsRocksLeaveRoomToWalk()
        {
            var fresh = ScriptableObject.CreateInstance<GameConfig>();
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/HappyHerd/Data/GameConfig.asset");
            foreach (var farm in new[] { fresh.Place(1), saved.Place(1) })
            {
                Assert.AreEqual(5, farm.winterRocks.Length);
                var map = new MapGrid(farm.map, 480f);
                map.SetRocks(farm.winterRocks, 15f);
                Assert.IsTrue(map.Fits(farm.barnDoor, 10f), "the barn's doorstep is free");
                // From the doorstep to every corner of the field.
                foreach (var goal in new[] { new Vector2(430f, 60f), new Vector2(430f, 430f), new Vector2(45f, 440f), new Vector2(240f, 240f), new Vector2(160f, 60f) })
                {
                    var at = farm.barnDoor;
                    for (int i = 0; i < 800 && (at - goal).magnitude > 12f; i++) at = map.Slide(at, at + map.Toward(at, goal) * 3f, 10f);
                    Assert.Less((at - goal).magnitude, 13f, $"she can walk to {goal}");
                }
            }
            Object.DestroyImmediate(fresh);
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
