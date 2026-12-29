using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Shed, where a caught sow is locked in: dark, food at the troughs, a farmer on his round, and the break-out.</summary>
    public class ShedTests
    {
        GameConfig config;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();   // the real places
            config.hungerDrain = 0f;
            config.farmerMinAge = 0f;      // caught at once, so she is younger here than in play
            config.insideMinSeconds = 1e6f;   // the door stays shut until a test asks for it
            sim = TestWorld.LockIn(new HerdSim(config, new System.Random(5)) { HuntersEnabled = false });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        [Test]
        public void TheShedIsDarkIndoorsWithNoButchersHayOrMud()
        {
            var shed = sim.Place;
            Assert.AreEqual("Shed", shed.name);
            Assert.IsTrue(shed.dark && shed.indoor && shed.patrol && shed.breakOut && shed.foodAtTroughs);
            Assert.IsFalse(shed.butchers || shed.hay || shed.mud);
            Assert.IsTrue(sim.Door.HasValue, "the Shed has a door");
        }

        [Test]
        public void FoodIsOnlyAtTheTroughs()
        {
            sim.Start();
            sim.SpawnFood(30);
            foreach (var food in sim.Foods)
            {
                float nearest = float.MaxValue;
                foreach (var trough in sim.Map.SquaresOf(MapGrid.Trough))
                    nearest = Mathf.Min(nearest, Vector2.Distance(food.position, sim.Map.Centre(trough)));
                Assert.Less(nearest, 12f, $"food away from the troughs at {food.position}");
            }
        }

        [Test]
        public void TheFarmerComesInAtTheDoorAndWalksHisRound()
        {
            sim.HuntersEnabled = true;
            sim.PlayerPosition = new Vector2(420f, 60f);   // at the far trough, away from the door
            sim.Start();
            for (int i = 0; i < 2000 && sim.Farmers.Count == 0; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsNotEmpty(sim.Farmers, "a farmer came");
            var farmer = sim.Farmers[0];
            Assert.Less(Vector2.Distance(farmer.position, sim.Door.Value), 40f, "he came in at the door");
            Assert.AreEqual(HunterState.Patrolling, farmer.state);
            var start = farmer.position;
            Run(1.5f);
            Assert.Greater(Vector2.Distance(start, farmer.position), 30f, "he walks his round");
        }

        [Test]
        public void NoButcherComesToTheShed()
        {
            sim.HuntersEnabled = true;
            sim.Start();
            for (int i = 0; i < 120 * 20; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                Assert.IsEmpty(sim.Butchers, $"a butcher at age {sim.Age}");
                Assert.IsNull(sim.Hay, "no hay in the Shed");
            }
        }

        Farmer FarmerAt(Vector2 at, Vector2 facing)
        {
            var farmer = sim.AddFarmer(at);
            farmer.state = HunterState.Patrolling;
            farmer.facing = facing;
            return farmer;
        }

        [Test]
        public void HeSeesHerOnlyInHisTorchBeam()
        {
            sim.PlayerPosition = new Vector2(300f, 144f);   // along the open aisle
            Assert.IsTrue(sim.Sees(FarmerAt(new Vector2(180f, 144f), Vector2.right)), "in his beam");
            Assert.IsFalse(sim.Sees(FarmerAt(new Vector2(180f, 144f), Vector2.left)), "behind him");
            Assert.IsFalse(sim.Sees(FarmerAt(new Vector2(60f, 144f), Vector2.right)), "too far");
            Assert.IsTrue(sim.Sees(FarmerAt(new Vector2(270f, 144f), Vector2.left)), "close enough to hear her");
        }

        [Test]
        public void WallsHideHerFromHim()
        {
            // She stands in the pen above the aisle, behind the divider at column 10.
            sim.PlayerPosition = new Vector2(276f, 84f);
            Assert.IsFalse(sim.Sees(FarmerAt(new Vector2(204f, 84f), Vector2.right)), "the pen wall is between them");
        }

        [Test]
        public void HeChasesWhenHeSeesHerAndGoesBackToHisRoundWhenHeLosesHer()
        {
            sim.PlayerPosition = new Vector2(330f, 144f);
            var farmer = FarmerAt(new Vector2(200f, 144f), Vector2.right);
            Run(0.1f);
            Assert.AreEqual(HunterState.Chasing, farmer.state, "he spotted her");

            sim.PlayerPosition = new Vector2(60f, 420f);   // she slips away out of sight
            farmer.position = new Vector2(400f, 84f);
            Run(config.loseSightSeconds + 0.5f);
            Assert.AreEqual(HunterState.Patrolling, farmer.state, "he lost her and went back to his round");
        }

        [Test]
        public void AFleeingFarmerLeavesByTheDoor()
        {
            var farmer = sim.AddFarmer(new Vector2(84f, 144f));
            farmer.state = HunterState.Fleeing;
            farmer.fleeVelocity = new Vector2(-95f, 0f);   // straight at the wall: he still finds the door
            sim.PlayerPosition = new Vector2(400f, 60f);
            Run(15f);
            Assert.IsEmpty(sim.Farmers, "he walked out through the door");
        }

        [Test]
        public void TheCrateStandsOnOpenFloor()
        {
            sim.PlayerPosition = new Vector2(84f, 204f);   // between the crate rows, close to the wall
            var farmer = sim.AddFarmer(new Vector2(84f, 220f));
            farmer.state = HunterState.Chasing;
            Run(0.1f);
            Assert.AreNotEqual(CrateStage.None, sim.CrateStage, "he took a piglet");
            Assert.IsTrue(sim.CrateFits(sim.CratePosition), $"the crate is clear of walls and the other crates at {sim.CratePosition}");
            Assert.Less(Vector2.Distance(sim.CratePosition, new Vector2(84f, 204f)), 40f, "and close to where she stood");
        }

        [Test]
        public void OnceItIsTimeTheDoorGlowsAndHerOinkBreaksHerOut()
        {
            bool started = false, broken = false, byOink = false;
            string arrived = null;
            sim.BreakOutStarted += () => started = true;
            sim.DoorBroken += (door, oink) => { broken = true; byOink = oink; };
            sim.PlaceChanged += place => arrived = place.name;

            config.insideMinSeconds = 0f;
            Run(0.2f);
            Assert.IsTrue(started && sim.BreakingOut, "the door glows");
            Assert.AreEqual("Shed", sim.Place.name, "she stays in the Shed until the door breaks");

            sim.PlayerPosition = sim.Door.Value + new Vector2(0f, 40f);   // just inside, below the door
            Assert.IsTrue(sim.Blast());
            Assert.IsTrue(broken && byOink, "her Oink burst the door");
            Run(0.1f);
            Assert.AreEqual("Farm", arrived);
            Assert.IsFalse(sim.BreakingOut);
        }

        [Test]
        public void AnOinkFarFromTheDoorDoesNotBreakIt()
        {
            config.insideMinSeconds = 0f;
            Run(0.2f);
            sim.PlayerPosition = new Vector2(240f, 400f);   // the far end of the Shed
            sim.Blast();
            Assert.IsTrue(sim.BreakingOut, "still waiting at the door");
        }

        [Test]
        public void TheDoorGivesWayByItselfSoNoOneIsStuck()
        {
            bool byOink = true;
            sim.DoorBroken += (door, oink) => byOink = oink;
            config.insideMinSeconds = 0f;
            Run(config.breakOutSeconds + 0.5f);
            Assert.AreEqual("Farm", sim.Place.name);
            Assert.IsFalse(byOink, "it gave way by itself");
        }
    }
}
