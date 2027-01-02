using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Walls: she stops at them and slides along, hunters find their way round, nothing appears inside one.</summary>
    public class MapTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        /// <summary>A map with a wall down column <paramref name="column"/>, open in the rows from <paramref name="gapFrom"/>.</summary>
        static string WallDown(int column, int gapFrom = MapGrid.Squares)
        {
            var map = new StringBuilder();
            for (int y = 0; y < MapGrid.Squares; y++)
            {
                for (int x = 0; x < MapGrid.Squares; x++) map.Append(x == column && y < gapFrom ? '#' : '.');
                map.Append('\n');
            }
            return map.ToString();
        }

        void Start(string shedMap, int seed = 1)
        {
            config.places = new[] { new PlaceSettings("Walled", 0f) { map = shedMap } };   // one walled place, to test it on its own
            sim = new HerdSim(config, new System.Random(seed)) { HuntersEnabled = false };
        }

        void Walk(Vector2 direction, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 50); i++) sim.Step(0.02f, direction);
        }

        [Test]
        public void SheStopsAtAWall()
        {
            Start(WallDown(10));   // the wall runs from x 240 to 264
            sim.PlayerPosition = new Vector2(180f, 240f);
            Walk(Vector2.right, 3f);
            Assert.AreEqual(240f - config.bodyRadius, sim.PlayerPosition.x, 0.5f, "she walks up to the wall and stops");
        }

        [Test]
        public void SheSlidesAlongAWall()
        {
            Start(WallDown(10));
            sim.PlayerPosition = new Vector2(220f, 240f);
            Walk(new Vector2(1f, 1f), 1.5f);
            Assert.Less(sim.PlayerPosition.x, 240f - config.bodyRadius + 0.5f);
            Assert.Greater(sim.PlayerPosition.y, 300f, "pushing into the wall at an angle, she slides down it");
        }

        [Test]
        public void TheOpenFieldIsUnchanged()
        {
            var open = new MapGrid("", 480f);
            Assert.IsTrue(open.empty);
            Assert.AreEqual(new Vector2(500f, -3f), open.Slide(Vector2.zero, new Vector2(500f, -3f), 10f));
            Assert.AreEqual(Vector2.right, open.Toward(new Vector2(10f, 50f), new Vector2(90f, 50f)));
        }

        [Test]
        public void AHunterGoesRoundAWallToReachHer()
        {
            Start(WallDown(10, gapFrom: 16));   // a wall with a gap at the bottom
            sim.PlayerPosition = new Vector2(330f, 120f);
            var butcher = sim.AddButcher(new Vector2(150f, 120f));
            bool struck = false;
            sim.Struck += (damage, angle) => struck = true;
            for (int i = 0; i < 2400 && !struck; i++)   // he is slow while she is young
            {
                sim.Step(0.05f, Vector2.zero);
                Assert.IsTrue(sim.Map.Fits(butcher.position, config.bodyRadius - 0.5f), $"the butcher went into the wall at {butcher.position}");
            }
            Assert.IsTrue(struck, "the butcher found the gap and reached her");
        }

        [Test]
        public void ThePathGoesRoundTheWall()
        {
            var map = new MapGrid(WallDown(10, gapFrom: 16), 480f);
            var left = new Vector2(150f, 120f);
            var way = map.Toward(left, new Vector2(330f, 120f));
            Assert.Greater(way.y, 0.5f, "heads down towards the gap, not into the wall");
            Assert.IsFalse(map.Clear(left, new Vector2(330f, 120f)));
            Assert.AreEqual(-1, new MapGrid(WallDown(10), 480f).Steps(left, new Vector2(330f, 120f)), "a full wall shuts the way");
        }

        [Test]
        public void NothingAppearsInsideAWall()
        {
            var map = new StringBuilder();
            for (int y = 0; y < MapGrid.Squares; y++)
            {
                for (int x = 0; x < MapGrid.Squares; x++) map.Append((x + y) % 3 == 0 ? '#' : '.');
                map.Append('\n');
            }
            Start(map.ToString(), seed: 7);
            sim.Start();
            sim.SpawnFood(200);
            foreach (var food in sim.Foods)
                Assert.IsTrue(sim.Map.Fits(food.position, config.bodyRadius), $"food in a wall at {food.position}");
            Assert.IsTrue(sim.Map.Fits(sim.PlayerPosition, config.bodyRadius), "she starts on open floor");
        }

        [Test]
        public void HuntersArriveOnOpenFloor()
        {
            Start(GameConfig.ShedMap, seed: 11);
            sim.HuntersEnabled = true;
            sim.Start();
            for (int i = 0; i < 1200 && sim.Farmers.Count == 0; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsNotEmpty(sim.Farmers, "a farmer came");
            Assert.IsTrue(sim.Map.Fits(sim.Farmers[0].position, config.bodyRadius));
        }

        [Test]
        public void EveryOpenSquareOfTheShedCanBeReached()
        {
            var shed = new MapGrid(GameConfig.ShedMap, config.fieldSize);
            Assert.IsFalse(shed.empty);
            var start = config.playerStart;
            float min = config.fenceMargin, max = config.fieldSize - config.fenceMargin;
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                {
                    var centre = shed.Centre(new Vector2Int(x, y));
                    if (shed.SolidAt(x, y) || centre.x < min || centre.x > max || centre.y < min || centre.y > max) continue;
                    Assert.GreaterOrEqual(shed.Steps(centre, start), 0, $"square {x},{y} is shut in");
                }
            Assert.IsTrue(shed.Fits(start, config.bodyRadius), "the middle is open floor");
        }

        [Test]
        public void WallsKeepTheirPlaceAfterSheMovesOn()
        {
            sim = TestWorld.LockIn(new HerdSim(config, new System.Random(1)) { HuntersEnabled = false });
            Assert.IsFalse(sim.Map.empty, "the Shed has walls");
            for (int i = 0; i < 600 && sim.Place.captive; i++) sim.Step(0.1f, Vector2.zero);
            Assert.AreEqual("Farm", sim.Place.name);
            Assert.IsFalse(sim.Map.SolidAt(10, 10), "the Farm is an open field");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void NoOneCatchesOnACornerOnTheirWay(int place)
        {
            // Bodies are wider than a line of sight: a way that only just misses a corner must be walked round.
            var map = new MapGrid(config.places[place].map, config.fieldSize);
            var random = new System.Random(7);
            System.Func<float> next = () => (float)random.NextDouble();
            const float body = 10f, step = 3f;
            for (int i = 0; i < 300; i++)
            {
                Vector2 from = map.RandomPoint(next, 40f, 440f, body), to = map.RandomPoint(next, 40f, 440f, body), at = from;
                if (map.Steps(from, to) < 0) continue;
                for (int s = 0; s < 500 && (at - to).magnitude > 12f; s++) at = map.Slide(at, at + map.Toward(at, to) * step, body);
                Assert.LessOrEqual((at - to).magnitude, 12f, $"from {from} to {to}, stopped at {at}");
            }
        }
    }
}
