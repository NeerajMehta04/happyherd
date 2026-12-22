using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Forest, ages 14 to 20, and the Sanctuary at the end of the road.</summary>
    public class ForestTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            var forest = GameConfig.DefaultPlaces()[3];
            forest.startAge = 0f;
            config.places = new[] { forest };   // a life spent in the Forest, to test it on its own
            sim = new HerdSim(config, new System.Random(4)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        List<Vector2Int> Bushes() => new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Trough));

        [Test]
        public void TheForestHasBushesARiverALogAndFerns()
        {
            var forest = GameConfig.DefaultPlaces()[3];
            Assert.AreEqual("Forest", forest.name);
            Assert.AreEqual(PlaceLook.Forest, forest.look);
            Assert.IsFalse(forest.farmers || forest.hay || forest.mud);
            Assert.IsTrue(forest.nightButchers && forest.butchers);
            Assert.Greater(Bushes().Count, 5);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Water)).Count, 10);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Log)).Count, 0);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Hide)).Count, 5);
            Assert.IsFalse(sim.Map.Fits(new Vector2(12f, 12f), config.bodyRadius), "trees are solid");
        }

        [Test]
        public void FoodGrowsOnlyOnTheBushes()
        {
            sim.Start();
            Assert.Greater(sim.Foods.Count, 0);
            foreach (var food in sim.Foods)
            {
                Assert.AreEqual(MapGrid.Trough, sim.Map.KindAt(food.position));
                Assert.IsTrue(food.type == FoodType.Berry || food.type == FoodType.Mushroom);
            }
        }

        [Test]
        public void AnEatenBushRegrowsSlowly()
        {
            sim.Start();
            var food = sim.Foods[0];
            var bush = sim.Map.SquareOf(food.position);
            sim.PlayerPosition = food.position;
            Run(0.1f);
            Assert.IsFalse(Contains(bush), "eaten");
            Run(config.Place(0).regrowSeconds * 0.5f);
            Assert.IsFalse(Contains(bush), "nothing yet: there is no quick refill here");
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(240f, 240f), config.bodyRadius);
            Run(config.Place(0).regrowSeconds * 0.6f + 1f);
            Assert.IsTrue(Contains(bush), "grown back");
        }

        bool Contains(Vector2Int bush)
        {
            foreach (var food in sim.Foods) if (sim.Map.SquareOf(food.position) == bush) return true;
            return false;
        }

        Vector2 InTheRiver()
        {
            foreach (var square in sim.Map.SquaresOf(MapGrid.Water)) if (square.x == 4) return sim.Map.Centre(square);
            Assert.Fail("a river");
            return default;
        }

        [Test]
        public void WadingIsSlowButTheLogIsNot()
        {
            sim.PlayerPosition = InTheRiver();
            var from = sim.PlayerPosition;
            Run(0.5f, Vector2.right);
            float wading = sim.PlayerPosition.x - from.x;
            Assert.IsTrue(sim.InWater);

            Vector2 log = default;
            foreach (var square in sim.Map.SquaresOf(MapGrid.Log)) { log = sim.Map.Centre(square); break; }
            sim.PlayerPosition = log + new Vector2(0f, -10f);
            from = sim.PlayerPosition;
            Run(0.3f, new Vector2(0f, 1f));   // down the field (y down)
            Assert.IsFalse(sim.InWater, "on the log");
            float onLog = (sim.PlayerPosition.y - from.y) / 0.3f;
            Assert.AreEqual(config.waterSpeed, wading / 0.5f / onLog, 0.1f);
        }

        [Test]
        public void HuntersAreSlowInTheRiver()
        {
            sim.HuntersEnabled = true;
            sim.PlayerPosition = InTheRiver() + new Vector2(140f, 0f);
            var butcher = sim.AddButcher(InTheRiver());
            var dry = sim.AddButcher(InTheRiver() + new Vector2(0f, 140f));
            var start = butcher.position;
            var dryStart = dry.position;
            for (int i = 0; i < 5; i++) sim.Step(0.05f, Vector2.zero);
            Assert.Less((butcher.position - start).magnitude, (dry.position - dryStart).magnitude * 0.7f);
        }

        [Test]
        public void NightsAreLongerAndDarkerHere()
        {
            Assert.IsFalse(sim.IsNight);
            Run(config.dayLength * 0.55f);
            Assert.IsTrue(sim.IsNight, "half the day is night in the Forest");
            Run(config.dayLength * 0.44f);
            Assert.Greater(sim.NightShade, config.nightDarkness, "darker than the usual night");
        }

        [Test]
        public void TheLanternButcherComesAtNightAndLeavesAtDawn()
        {
            sim.HuntersEnabled = true;
            Run(config.dayLength * 0.45f);
            Assert.AreEqual(0, sim.Butchers.Count, "no butcher by day");
            Run(config.dayLength * 0.1f + config.nightButcherDelay + 0.5f);
            Assert.IsTrue(sim.IsNight);
            Assert.Greater(sim.Butchers.Count, 0, "he comes at night");
            var butcher = sim.Butchers[0];
            sim.PlayerPosition = sim.Map.NearestOpen(new Vector2(240f, 300f), config.bodyRadius);
            while (sim.IsNight) sim.Step(0.05f, Vector2.zero);
            Assert.AreNotEqual(HunterState.Chasing, butcher.state, "he heads home at dawn");
        }

        [Test]
        public void TheSanctuaryNamesWhoLivesThere()
        {
            Assert.That(Journey.LivingHere(new List<string>()), Does.Contain("first"));
            Assert.AreEqual("Pip lives here with her.", Journey.LivingHere(new List<string> { "Pip" }));
            Assert.AreEqual("Pip, Sage and Pearl live here with her.", Journey.LivingHere(new List<string> { "Pip", "Sage", "Pearl" }));
            Assert.That(Journey.LivingHere(new List<string> { "A", "B", "C", "D", "E", "F" }), Does.Contain("3 more"));
        }

        [Test]
        public void EveryFreedPigHasASpotOnTheMeadow()
        {
            foreach (int count in new[] { 0, 1, 6, 13, 20 })
            {
                var spots = SanctuaryArt.Spots(count, out float size);
                Assert.AreEqual(count, spots.Count);
                foreach (var spot in spots)
                {
                    Assert.GreaterOrEqual(spot.y, SanctuaryArt.Meadow - 1f, "on the ground, not in the sky");
                    Assert.LessOrEqual(spot.x + size, SanctuaryArt.Width);
                    Assert.GreaterOrEqual(spot.x, 0f);
                }
            }
            Assert.IsNotNull(SanctuaryArt.Backdrop());
        }

        [Test]
        public void LivingToTheEndReachesTheSanctuary()
        {
            config.lifespanYears = 0.02f;   // a short life: under a second
            Run(1f);
            Assert.AreEqual(Phase.Nirvana, sim.Phase);
            Assert.That(Journey.HowFar(config, sim.PlaceIndex, sim.Age), Does.Contain(Journey.End));
        }

        [Test]
        public void TheForestIsPainted()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            Assert.IsNotNull(PlaceArt.Map(sim.Map, sim.Place, config.fieldSize, ppu));
            Assert.IsNotNull(PlaceArt.Hedges(sim.Map, config.fieldSize, ppu, ferns: true));
            Assert.IsNotNull(PlaceholderArt.Berries(config.foodRadius, ppu));
            Assert.IsNotNull(PlaceholderArt.Mushroom(config.foodRadius, ppu));
        }
    }
}
