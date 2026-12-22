using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Town, ages 8 to 14: streets between houses, hedges to hide in, posters when a butcher sees her.</summary>
    public class TownTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            var town = GameConfig.DefaultPlaces()[2];
            town.startAge = 0f;
            config.places = new[] { town };   // a life spent in the Town, to test it on its own
            sim = new HerdSim(config, new System.Random(4)) { HuntersEnabled = false };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, Vector2.zero);
        }

        Vector2 AHedge()
        {
            foreach (var square in sim.Map.SquaresOf(MapGrid.Hide)) return sim.Map.Centre(square);
            Assert.Fail("the Town has hedges");
            return default;
        }

        [Test]
        public void TheTownHasHedgesAndPostersButNoHayOrMud()
        {
            var town = GameConfig.DefaultPlaces()[2];
            Assert.AreEqual("Town", town.name);
            Assert.AreEqual(PlaceLook.Town, town.look);
            Assert.IsTrue(town.posters && town.butchers);
            Assert.IsFalse(town.hay || town.mud);
            Assert.AreEqual(2, sim.MaxButchers, "two butchers at once");
        }

        [Test]
        public void EveryStreetCanBeReached()
        {
            var map = sim.Map;
            var start = map.SquareOf(config.playerStart);
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var s = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                {
                    var t = s + d;
                    if (t.x < 0 || t.y < 0 || t.x >= MapGrid.Squares || t.y >= MapGrid.Squares || map.SolidAt(t.x, t.y) || !seen.Add(t)) continue;
                    queue.Enqueue(t);
                }
            }
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                    if (!map.SolidAt(x, y)) Assert.IsTrue(seen.Contains(new Vector2Int(x, y)), $"square {x},{y} is cut off");
        }

        [Test]
        public void AHedgeHidesHerAndNeverRunsOut()
        {
            sim.PlayerPosition = AHedge();
            Run(0.2f);
            Assert.IsTrue(sim.InHedge);
            Assert.IsTrue(sim.Hidden);
            Run(40f);
            Assert.IsTrue(sim.Hidden, "still hidden: a hedge is always there");
        }

        [Test]
        public void ButchersBackAwayFromHerInAHedge()
        {
            sim.PlayerPosition = AHedge();
            var butcher = sim.AddButcher(sim.Map.NearestOpen(sim.PlayerPosition + new Vector2(40f, 0f), config.bodyRadius));
            Run(0.2f);
            float before = Vector2.Distance(butcher.position, sim.PlayerPosition);
            Run(2f);
            Assert.Greater(Vector2.Distance(butcher.position, sim.PlayerPosition), before);
            Assert.AreEqual(100f, sim.Life);
        }

        [Test]
        public void AButcherWhoSeesHerPutsUpPosters()
        {
            sim.PlayerPosition = new Vector2(240f, 156f);   // the street across the town (row 6)
            float normal = sim.HunterSpeed;
            sim.AddButcher(new Vector2(110f, 156f));
            Run(0.1f);
            Assert.IsTrue(sim.PostersUp);
            Assert.AreEqual(normal * config.postersSpeed, sim.HunterSpeed, normal * 0.05f, "faster by postersSpeed (speed also creeps up with time)");
            Run(config.postersSeconds + 0.2f);
            Assert.IsFalse(sim.PostersUp, "they come down after a while");
        }

        [Test]
        public void NoPostersWhenHousesAreBetween()
        {
            sim.PlayerPosition = new Vector2(60f, 108f);    // west street, beside the first block (rows 3-5)
            sim.AddButcher(new Vector2(180f, 108f));        // the street between two blocks
            Assert.IsFalse(sim.Map.Clear(new Vector2(180f, 108f), sim.PlayerPosition));
            Run(0.1f);
            Assert.IsFalse(sim.PostersUp);
        }

        [Test]
        public void NoFoodUnderAHedge()
        {
            sim.Start();
            sim.SpawnFood(80);
            foreach (var food in sim.Foods) Assert.AreNotEqual(MapGrid.Hide, sim.Map.KindAt(food.position));
        }

        [Test]
        public void TheTownIsPainted()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            Assert.IsNotNull(PlaceArt.Map(sim.Map, sim.Place, config.fieldSize, ppu));
            Assert.IsNotNull(PlaceArt.Hedges(sim.Map, config.fieldSize, ppu));
            Assert.Greater(PlaceArt.PosterSpots(sim.Map).Count, 3);
        }
    }
}
