using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Forest, the last place on the road, and the Sanctuary at the end of the road.</summary>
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

        List<Vector2Int> Stands() => new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Stand));

        [Test]
        public void TheForestHasBushesARiverALogFernsAndTreeStands()
        {
            var forest = GameConfig.DefaultPlaces()[3];
            Assert.AreEqual("Forest", forest.name);
            Assert.AreEqual(PlaceLook.Forest, forest.look);
            Assert.IsFalse(forest.farmers || forest.butchers || forest.hay || forest.mud, "no farmers or butchers in the woods");
            Assert.IsTrue(forest.treeStands);
            Assert.Greater(forest.deer, 0);
            Assert.AreEqual(3, Stands().Count);
            foreach (var stand in Stands())
            {
                Assert.IsTrue(sim.Map.SolidAt(stand.x, stand.y), "a stand is up a tree");
                var hunter = sim.TakeStand(stand);
                bool watchesCorn = false;
                foreach (var bait in sim.Map.SquaresOf(MapGrid.Bait)) watchesCorn |= sim.StandCovers(hunter, sim.Map.Centre(bait));
                Assert.IsTrue(watchesCorn, $"the stand at {stand} looks over its corn");
            }
            Assert.Greater(Bushes().Count, 5);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Water)).Count, 10);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Log)).Count, 0);
            Assert.Greater(new List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Hide)).Count, 5);
            Assert.IsFalse(sim.Map.Fits(new Vector2(12f, 12f), config.bodyRadius), "trees are solid");
        }

        [Test]
        public void FoodGrowsOnlyOnTheBushesAndTheHuntersCorn()
        {
            sim.Start();
            Assert.Greater(sim.Foods.Count, 0);
            foreach (var food in sim.Foods)
            {
                char kind = sim.Map.KindAt(food.position);
                if (kind == MapGrid.Bait) { Assert.AreEqual(FoodType.Corn, food.type); continue; }
                Assert.AreEqual(MapGrid.Trough, kind);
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
            Run(config.dayLength * 0.65f);
            Assert.IsTrue(sim.IsNight, "the night comes earlier in the Forest");
            Assert.Greater(config.Place(0).nightShare, config.nightShare);
            Run(config.dayLength * 0.34f);
            Assert.Greater(sim.NightShade, config.nightDarkness, "darker than the usual night");
        }

        [Test]
        public void EveryStandLooksSidewaysSoTheRifleFitsThePicture()
        {
            foreach (var stand in Stands())
                Assert.Greater(Mathf.Abs(sim.TakeStand(stand).facing.x), 0.95f, $"the stand at {stand} looks left or right");
        }

        [Test]
        public void HeLeansOnlyALittleTowardsHer()
        {
            Assert.AreEqual(0f, ForestViews.AimTilt(Vector2.right, new Vector2(100f, 0f)), 0.01f);
            Assert.Less(ForestViews.AimTilt(Vector2.right, new Vector2(100f, 20f)), 0f, "looking right at her lower down: he tips clockwise");
            Assert.Greater(ForestViews.AimTilt(Vector2.left, new Vector2(-100f, 20f)), 0f, "looking left: the other way");
            Assert.AreEqual(-ForestViews.MaxTilt, ForestViews.AimTilt(Vector2.right, new Vector2(10f, 100f)), 0.01f, "never more than the most");
            Assert.AreEqual(ForestViews.MaxTilt, ForestViews.AimTilt(Vector2.right, new Vector2(10f, -100f)), 0.01f);
        }

        /// <summary>Somewhere no stand can see: in a fern.</summary>
        Vector2 InAFern()
        {
            foreach (var fern in sim.Map.SquaresOf(MapGrid.Hide)) return sim.Map.Centre(fern);
            Assert.Fail("a fern");
            return default;
        }

        [Test]
        public void HuntersSitInTheStandsAtDawnAndDuskAndGoHomeAtNight()
        {
            sim.HuntersEnabled = true;
            sim.PlayerPosition = InAFern();
            Run(0.1f);
            Assert.IsTrue(sim.HuntingHours, "dawn");
            Assert.AreEqual(config.huntersInStands, sim.StandHunters.Count, "hunters up in the stands at dawn");
            Run(config.dayLength * 0.3f - 0.1f);
            Assert.IsFalse(sim.HuntingHours);
            foreach (var hunter in sim.StandHunters) Assert.IsTrue(hunter.onFoot, "the stands are empty by the middle of the day");
            Run(config.dayLength * 0.15f);
            Assert.IsTrue(sim.HuntingHours, "dusk");
            Assert.AreEqual(config.huntersInStands, sim.StandHunters.Count, "back for dusk");
            Run(config.dayLength * 0.2f);
            Assert.IsTrue(sim.IsNight);
            Assert.AreEqual(0, sim.StandHunters.Count, "the night is dark but safe");
            Assert.AreEqual(0, sim.Butchers.Count);
        }

        StandHunter HunterOverCorn(out Vector2 corn)
        {
            sim.HuntersEnabled = true;
            var hunter = sim.AddStandHunter(Stands()[0]);
            corn = default;
            foreach (var bait in sim.Map.SquaresOf(MapGrid.Bait))
                if (sim.StandCovers(hunter, sim.Map.Centre(bait))) corn = sim.Map.Centre(bait);
            return hunter;
        }

        [Test]
        public void AHunterWhoKeepsHerInSightShoots()
        {
            var hunter = HunterOverCorn(out var corn);
            sim.PlayerPosition = corn;
            float life = sim.Life;
            bool shot = false;
            sim.Shot += (h, damage) => shot = true;
            Run(0.3f);
            Assert.Greater(hunter.aim, 0f, "he takes aim");
            Assert.AreEqual(life, sim.Life, "not straight away: there is time to move");
            for (int i = 0; i < 100 && !shot; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(shot);
            Assert.Less(sim.Life, life);
            Assert.Greater(hunter.reload, 0f, "then he reloads");
        }

        [Test]
        public void MovingOutOfHisSightSpoilsHisAim()
        {
            var hunter = HunterOverCorn(out var corn);
            sim.PlayerPosition = corn;
            float life = sim.Life;
            Run(config.standAimSeconds * 0.4f);
            Assert.Greater(hunter.aim, 0f);
            sim.PlayerPosition = InAFern();
            Run(3f);
            Assert.AreEqual(0f, hunter.aim);
            Assert.AreEqual(life, sim.Life);
        }

        [Test]
        public void TreesAndFernsHideHerFromAStand()
        {
            var hunter = sim.TakeStand(Stands()[0]);
            sim.PlayerPosition = InAFern();
            sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.Hidden);
            Assert.IsFalse(sim.StandSees(hunter), "not in the ferns");

            int behindTrees = 0;
            foreach (var stand in Stands())
            {
                var watcher = sim.TakeStand(stand);
                bool fernInView = false;
                for (int y = 0; y < MapGrid.Squares; y++)
                    for (int x = 0; x < MapGrid.Squares; x++)
                    {
                        var point = sim.Map.Centre(new Vector2Int(x, y));
                        var to = point - watcher.position;
                        if (sim.Map.SolidAt(x, y) || to.magnitude > config.standRange || Vector2.Angle(watcher.facing, to) > config.standAngle) continue;
                        if (sim.Map.At(x, y) == MapGrid.Hide) fernInView = true;
                        if (sim.Map.Clear(watcher.position, point, fromInside: true)) continue;
                        behindTrees++;
                        Assert.IsFalse(sim.StandCovers(watcher, point), "he can't see through trees");
                    }
                Assert.IsTrue(fernInView, $"a fern to hide in within sight of the stand at {stand}");
            }
            Assert.Greater(behindTrees, 0, "some of their view is blocked by trees");
        }

        [Test]
        public void HerOinkSpoilsTheAimOfAHunterInAStand()
        {
            var hunter = HunterOverCorn(out var corn);
            sim.PlayerPosition = sim.Map.NearestOpen(hunter.position + new Vector2(0f, 30f), config.bodyRadius);
            hunter.aim = 0.9f;
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(0f, hunter.aim, "he jumped");
            sim.PlayerPosition = corn;
            Run(config.standStartleSeconds * 0.5f);
            Assert.AreEqual(0f, hunter.aim, "he can't aim for a while, even with her in front of him");
            CollectionAssert.Contains(new List<StandHunter>(sim.StandHunters), hunter, "but he stays up his tree");
            Run(config.standStartleSeconds * 0.5f + 0.3f);
            Assert.Greater(hunter.aim, 0f, "then he takes aim again");
        }

        [Test]
        public void HeLooksOneWayAndThenTheOther()
        {
            var hunter = HunterOverCorn(out var corn);
            config.standSearchSeconds = 0f;   // he stays up
            sim.PlayerPosition = InAFern();
            Assert.IsTrue(hunter.turns, "there are open squares on the other side");
            float first = Mathf.Sign(hunter.facing.x);
            Run(config.standTurnSeconds + 0.1f);
            Assert.AreEqual(-first, Mathf.Sign(hunter.facing.x), "no blind side for ever");
            Run(config.standTurnSeconds);
            Assert.AreEqual(first, Mathf.Sign(hunter.facing.x), "and back");
        }

        [Test]
        public void SittingInOneFernIsNotSafeForEver()
        {
            config.dayLength = 200f;   // a long dawn
            var hunter = HunterOverCorn(out var corn);
            sim.PlayerPosition = InAFern();
            Run(config.standSearchSeconds + 0.2f);
            Assert.IsTrue(hunter.onFoot, "no one has seen her: he climbs down to look");
            bool shot = false;
            sim.Shot += (h, damage) => shot = true;
            for (int i = 0; i < 600 && !shot; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(shot, "her tracks lead him to the fern");
        }

        [Test]
        public void AnOinkSendsTheHunterOnFootHome()
        {
            config.dayLength = 200f;
            var hunter = HunterOverCorn(out var corn);
            sim.SendOnFoot(hunter);
            sim.PlayerPosition = sim.Map.NearestOpen(hunter.position + new Vector2(30f, 0f), config.bodyRadius);
            float before = (hunter.position - sim.PlayerPosition).magnitude;
            Assert.IsTrue(sim.Blast());
            Run(1f);
            Assert.Greater((hunter.position - sim.PlayerPosition).magnitude, before, "he runs");
            Run(1f);
            CollectionAssert.DoesNotContain(new List<StandHunter>(sim.StandHunters), hunter, "and is gone");
        }

        [Test]
        public void HeCannotSeeHerInAFernUntilHeIsRightBesideIt()
        {
            config.dayLength = 200f;
            var hunter = HunterOverCorn(out var corn);
            sim.SendOnFoot(hunter);
            sim.PlayerPosition = InAFern();
            hunter.position = sim.Map.NearestOpen(sim.PlayerPosition + new Vector2(60f, 0f), config.bodyRadius);
            hunter.tracks = hunter.position;
            Run(0.2f);
            Assert.IsTrue(sim.Hidden);
            Assert.IsFalse(hunter.sees);
        }

        [Test]
        public void CornLiesUnderTheStandsAndIsPutOutAgainSoon()
        {
            sim.Start();
            foreach (var bait in sim.Map.SquaresOf(MapGrid.Bait)) Assert.IsTrue(Contains(bait), $"corn at {bait}");
            Food corn = null;
            foreach (var food in sim.Foods) if (food.type == FoodType.Corn) corn = food;
            var square = sim.Map.SquareOf(corn.position);
            sim.PlayerPosition = corn.position;
            Run(0.1f);
            Assert.IsFalse(Contains(square), "eaten");
            sim.PlayerPosition = InAFern();
            Run(config.baitSeconds + 0.5f);
            Assert.IsTrue(Contains(square), "put out again, much sooner than a bush regrows");
            Assert.Less(config.baitSeconds, config.Place(0).regrowSeconds);
        }

        [Test]
        public void DeerBoltFromAHunterInHisStand()
        {
            Run(0.1f);
            Assert.AreEqual(config.Place(0).deer, sim.Herd.Count);
            foreach (var d in sim.Herd) Assert.AreEqual(DeerState.Grazing, d.state);
            var stand = sim.Map.Centre(Stands()[0]);
            var deer = sim.Herd[0];
            deer.position = deer.target = sim.Map.NearestOpen(stand + new Vector2(0f, 50f), config.bodyRadius);
            float before = (deer.position - stand).magnitude;
            sim.HuntersEnabled = true;
            sim.AddStandHunter(Stands()[0]);
            sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(DeerState.Alert, deer.state, "she stamps and flashes her tail");
            Run(1.5f);
            Assert.Greater((deer.position - stand).magnitude, before, "then bounds away from him");
            Assert.AreEqual(config.Place(0).deer, sim.Herd.Count, "no deer is ever shot");
        }

        [Test]
        public void TheSanctuaryNamesWhoLivesThere()
        {
            Assert.That(Journey.LivingHere(new List<string>()), Does.Contain("first"));
            Assert.AreEqual("Tina lives here with her.", Journey.LivingHere(new List<string> { "Tina" }));
            Assert.AreEqual("Tina, Sara and Pearl live here with her.", Journey.LivingHere(new List<string> { "Tina", "Sara", "Pearl" }));
            Assert.That(Journey.LivingHere(new List<string> { "A", "B", "C", "D", "E", "F" }), Does.Contain("3 more"));
        }

        [Test]
        public void EveryFreedPigHasASpotOnTheMeadow()
        {
            foreach (int count in new[] { 0, 1, 6, 13, 20 })
            {
                var spots = SanctuaryArt.Spots(count, out float size);
                Assert.AreEqual(count, spots.Count);
                var (tagHeight, tagDown) = SanctuaryArt.Tag(count, size);
                foreach (var behind in spots)
                    foreach (var front in spots)
                        if (front.y > behind.y + 1f) Assert.LessOrEqual(behind.y + tagDown + tagHeight, front.y + 2f, count + " pigs: a name never covers the face in front");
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
        public void TheWayOutOfTheForestLeadsToTheSanctuary()
        {
            Run(config.roadOpenSeconds + 0.2f);
            Assert.IsTrue(sim.RoadOpen);
            Assert.AreEqual("Sanctuary", sim.RoadLeadsTo);
            Assert.IsTrue(sim.Map.Fits(sim.RoadOut, config.bodyRadius));
            Assert.GreaterOrEqual(sim.Map.Steps(sim.RoadOut, config.playerStart), 0, "she can walk there");
            TestWorld.GoOn(sim);
            Assert.AreEqual(Phase.Nirvana, sim.Phase);
            Assert.IsTrue(sim.Progress.reachedSanctuary);
            Assert.That(Journey.HowFar(config, sim.PlaceIndex, 0, sanctuary: true), Does.Contain(Journey.End));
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
