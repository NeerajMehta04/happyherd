using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Helping opens the road: enough freed pigs open a place's gate, and she leaves when she likes.</summary>
    public class GateTests
    {
        GameConfig config;
        QuestBook book;
        HerdSim sim;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.hungerDrain = 0f;
            config.questIntroSeconds = 0f;
            book = ScriptableObject.CreateInstance<QuestBook>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(book);
        }

        HerdSim New(Progress progress, int place = -1, int seed = 2)
        {
            sim = new HerdSim(config, new System.Random(seed), book, progress) { HuntersEnabled = false, StartPlace = place };
            sim.Start();
            return sim;
        }

        void Run(float seconds, Vector2 direction = default)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) sim.Step(0.05f, direction);
        }

        void Free(Progress progress, params string[] pigs)
        {
            foreach (var name in pigs)
            {
                progress.completedQuests.Add(book.quests.First(q => q.pigName == name).id);
                progress.freedPigs.Add(new FreedPig { name = name });
            }
        }

        int ToGo(Progress progress, int place) => Gate.ToGo(config, book.quests, progress, place);

        [Test]
        public void AboutHalfOfAPlacesPigsOpenItsGate()
        {
            CollectionAssert.AreEqual(new[] { 4, 4, 3 }, new[] { 1, 2, 3 }.Select(p => ToGo(new Progress(), p)));
            foreach (int p in new[] { 1, 2, 3 })
            {
                int pigs = book.quests.Count(q => Gate.Home(config, q) == p);
                Assert.That(Gate.Needed(config, book.quests, p) / (float)pigs, Is.InRange(0.5f, 0.65f), config.Place(p).name);
            }
        }

        [Test]
        public void TheShedsPigsCountWithTheFarmsAndRubyWithTheTowns()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Bella");
            Assert.AreEqual(1, ToGo(progress, 1));
            Assert.AreEqual(1, ToGo(progress, 0), "asked in the Shed, it is the Farm's gate");
            Free(progress, "Ruby");
            Assert.AreEqual(1, ToGo(progress, 1));
            Assert.AreEqual(3, ToGo(progress, 2));
            Free(progress, "Rosie");
            Assert.IsTrue(Gate.IsOpen(config, book.quests, progress, 1));
        }

        [Test]
        public void WhatIsOpenStaysOpen()
        {
            Assert.AreEqual(0, ToGo(new Progress { furthestPlace = 2 }, 1), "an older save has been to the Town");
            Assert.AreEqual(4, ToGo(new Progress { furthestPlace = 2 }, 2));
            Assert.AreEqual(0, ToGo(new Progress { reachedSanctuary = true }, 3));
        }

        [Test]
        public void ANewLifeCanBeginInAPlaceAsSoonAsItsGateIsOpen()
        {
            var progress = new Progress();
            CollectionAssert.AreEqual(new[] { 1 }, FreshStart.Reached(config, book.quests, progress));
            Free(progress, "Maya", "Hazel", "Rosie", "Clara");
            CollectionAssert.AreEqual(new[] { 1, 2 }, FreshStart.Reached(config, book.quests, progress));
            var road = FreshStart.Road(config, book.quests, progress);
            CollectionAssert.AreEqual(new[] { true, true, false }, road.Select(s => s.reached));
            CollectionAssert.AreEqual(new[] { 0, 4, 3 }, road.Select(s => s.toGo));
        }

        [Test]
        public void TheTruckComesOnceTheGateIsOpenAndWaitsForHer()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Rosie");
            New(progress);
            int opened = 0;
            sim.RoadOpened += () => opened++;
            sim.PlayerPosition = config.Place(1).roadOut;
            Run(6f);
            Assert.IsFalse(sim.RoadOpen, "one more is missing");
            Assert.AreEqual("Farm · 1 more friend to the Town", sim.WhereLine);

            Free(progress, "Clara");
            sim.PlayerPosition = config.playerStart;
            for (int i = 0; i < 2000 && !sim.RoadOpen; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(1, opened);
            Run(60f);
            Assert.IsNull(sim.Getaway, "it waits: leaving is hers to choose");
            Assert.AreEqual("Farm", sim.Place.name);
            Assert.AreEqual(1, opened, "said once");
            TestWorld.GoOn(sim, 200f);
            Assert.AreEqual("Town", sim.Place.name);
        }

        [Test]
        public void SheIsAskedBeforeSheLeavesAndMayStay()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Rosie", "Clara");
            config.visitorFirstSeconds = config.childFirstSeconds = 1000f;
            New(progress);
            int asked = 0;
            sim.AskedToLeave += () => asked++;
            Assert.AreEqual(4, sim.StillWaitingHere, "the Farm has eight, the Shed's with them");
            Run(config.roadOpenSeconds + 0.2f);
            sim.PlayerPosition = sim.RoadOut;
            Run(config.leaveSeconds + 0.1f);
            Assert.AreEqual(1, asked);
            Assert.IsNull(sim.Getaway, "she has not answered yet");
            sim.Stay();
            Run(5f);
            Assert.AreEqual(1, asked, "not again while she stands there");
            sim.PlayerPosition = config.playerStart;
            Run(0.2f);
            sim.PlayerPosition = sim.RoadOut;
            Run(config.leaveSeconds + 0.1f);
            Assert.AreEqual(2, asked, "she came back to it");
            sim.Leave();
            Run(0.2f);
            Assert.IsNotNull(sim.Getaway);
        }

        [TestCase(Difficulty.Easy)]
        [TestCase(Difficulty.Medium)]
        [TestCase(Difficulty.Hard)]
        public void SheCanAlwaysOutrunThem(Difficulty level)
        {
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/HappyHerd/Data/GameConfig.asset");
            foreach (var tuning in new[] { config, saved })
            {
                float most = tuning.For(level).chaseMost, before = 0f;
                Assert.That(most, Is.InRange(0.6f, 0.9f));
                // The Town at its worst: old, and hunters as alert as they get.
                foreach (float age in new[] { 1f, 3f, 5f, 8f, 11f, 14f, 20f })
                {
                    var town = new HerdSim(tuning, new System.Random(3), book, new Progress()) { Difficulty = level, StartPlace = 2 };
                    town.Start();
                    typeof(HerdSim).GetProperty("Age").SetValue(town, age);
                    typeof(HerdSim).GetProperty("FreedThisLife").SetValue(town, tuning.alertMostPigs);
                    float speed = town.ChaseSpeed();
                    Assert.Greater(speed, before, "older is still harder");
                    before = speed;
                    foreach (var shop in tuning.Place(2).shops)
                        Assert.Less(town.ChaseSpeed(shop.speed), tuning.playerSpeed * most, $"{shop.name} at {age}");
                    if (age <= 1f) Assert.AreEqual(town.HunterSpeed, speed, 0.001f, "a young pig's hunters are as they were");
                }
            }
        }

        [Test]
        public void PassingByDoesNotTakeHerAndNeitherDoesAStepWhileAVisitorWaits()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Rosie", "Clara");
            config.visitorFirstSeconds = 1000f;
            New(progress);
            Run(config.roadOpenSeconds + 0.2f);
            Assert.IsTrue(sim.RoadOpen);
            sim.PlayerPosition = sim.RoadOut + new Vector2(-60f, 0f);
            Run(1f, Vector2.right);
            Assert.IsNull(sim.Getaway);
            sim.PlayerPosition = sim.RoadOut;
            var said = new List<string>();
            sim.Popped += pop => said.Add(pop.text);
            sim.Visit(book.quests.First(q => q.pigName == "Nina"), new Vector2(200f, 200f));
            Run(config.leaveSeconds + 1f);
            Assert.IsNull(sim.Getaway, "someone is waiting for her");
            Assert.AreEqual(0f, sim.LeavingShare);
            Assert.AreEqual(1, said.Count(s => s == "Someone needs her!"), "she is told why, once");
        }

        [Test]
        public void VisitorsComeInARowAndOneSheFailsComesAgainThisLife()
        {
            New(new Progress());
            var came = new List<string>();
            var at = new List<float>();
            float t = 0f;
            sim.VisitorArrived += v => { came.Add(v.quest.pigName); at.Add(t); };
            for (; t < 400f && came.Count < 5; t += 0.05f) sim.Step(0.05f, Vector2.zero);
            CollectionAssert.AreEquivalent(new[] { "Bella", "Nina", "Dolly", "Lola" }, came.Take(4));
            Assert.AreEqual("Bella", came[0]);
            Assert.AreEqual("Bella", came[4], "she is back when the others have been");
            Assert.AreEqual(config.childFirstSeconds, at[0], 0.2f);
            for (int i = 1; i < 5; i++) Assert.AreEqual(config.visitorEverySeconds, at[i] - at[i - 1], 0.2f, "one a minute, as before the gates");
        }

        [Test]
        public void WithoutTheChildTheFirstVisitorTakesLonger()
        {
            foreach (int p in new[] { 1, 2, 3 })
            {
                var progress = new Progress { furthestPlace = 3 };
                Free(progress, "Bella", "Ruby");
                New(progress, p);
                float t = 0f;
                for (; t < 100f && sim.Visitor == null; t += 0.05f) sim.Step(0.05f, Vector2.zero);
                Assert.AreEqual(config.visitorFirstSeconds, t, 0.2f, sim.Place.name);
            }
        }

        [Test]
        public void ALongStayOnTheFarmNeverMakesHerTooOldForFarmers()
        {
            New(new Progress());
            Run(60f);
            Assert.That(sim.Age, Is.InRange(1f, 2f), "at first she grows as before");
            Run(900f);
            Assert.That(sim.Age, Is.InRange(4.5f, config.farmerMaxAge - 0.001f));
        }

        [Test]
        public void SheCanStandAtEveryWayOutAndNothingLiesUnderIt()
        {
            foreach (int p in new[] { 1, 2, 3 })
                for (int seed = 0; seed < 12; seed++)
                {
                    var progress = new Progress { furthestPlace = 3, completedQuests = { "filmmaker" } };
                    TestWorld.OpenGate(config, book, progress, p);
                    if (book.quests.First(q => q.pigName == "Ruby").id is string ruby && !progress.completedQuests.Contains(ruby)) progress.completedQuests.Add(ruby);
                    New(progress, p, seed);
                    Assert.AreEqual(p, sim.PlaceIndex);
                    var road = config.Place(p).roadOut;
                    Run(config.roadOpenSeconds + 0.2f);
                    Assert.IsTrue(sim.RoadOpen, sim.Place.name);
                    Assert.IsTrue(sim.Map.Fits(road, config.bodyRadius), sim.Place.name);
                    Assert.GreaterOrEqual(sim.Map.Steps(road, sim.PlayerPosition), 0);
                    if (sim.Place.regrowSeconds > 0f) continue;   // the bushes have their own spots
                    sim.SpawnFood(20);
                    foreach (var food in sim.Foods)
                    {
                        Assert.Greater(Vector2.Distance(food.position, road), config.leaveReach, "no food where standing takes her away");
                        Assert.IsTrue(sim.Map.Fits(food.position, config.bodyRadius), "nor under the truck");
                        Assert.IsFalse(sim.Covered(food.position), "nor half behind it");
                    }
                }
        }

        [Test]
        public void SheWalksRoundTheTruck()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Rosie", "Clara");
            config.visitorFirstSeconds = 1000f;
            New(progress);
            Run(config.roadOpenSeconds + 0.2f);
            sim.PlayerPosition = sim.RoadOut + new Vector2(2f, -110f);
            float nearest = float.MaxValue;
            for (int i = 0; i < 80 && sim.PlayerPosition.y < sim.RoadOut.y; i++)
            {
                sim.Step(0.05f, new Vector2(0f, 1f));
                nearest = Mathf.Min(nearest, (sim.PlayerPosition + new Vector2(0f, config.playerRadius) - (sim.RoadOut - new Vector2(0f, 32f))).magnitude);
            }
            Assert.GreaterOrEqual(sim.PlayerPosition.y, sim.RoadOut.y - 1f, "she gets past");
            Assert.Greater(nearest, 24f, "but not through it");
        }

        [Test]
        public void AfterTheLastPigOfAPlaceTheNewsSaysSo()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel", "Rosie", "Clara", "Bella", "Nina", "Dolly", "Lola");
            sim = new HerdSim(config, new System.Random(2), book, progress) { HuntersEnabled = false };
            var said = new List<string>();
            sim.Message += (text, _) => said.Add(text);
            sim.Start();
            Run(config.roadOpenSeconds + 0.2f);
            CollectionAssert.Contains(said, "The truck is here! Everyone here has been helped.");
            foreach (var line in said) Assert.LessOrEqual(line.Length, 72, line);
        }

        [Test]
        public void EachPigFreedInThisLifeMakesTheHuntersMoreAlert()
        {
            var progress = new Progress();
            Free(progress, "Maya", "Hazel");
            New(progress);
            Assert.AreEqual(1f, sim.AlertSpeed, "pigs freed in earlier lives don't count: every life starts calm");
            float calm = sim.HunterSpeed;
            var free = typeof(HerdSim).GetMethod("Free", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var waiting = book.quests.Where(p => !progress.completedQuests.Contains(p.id)).ToList();
            foreach (var quest in waiting.Take(2)) free.Invoke(sim, new object[] { quest });
            Assert.AreEqual(2, sim.FreedThisLife);
            Assert.AreEqual(calm * (1f + 2f * config.alertSpeedPerPig), sim.HunterSpeed, 0.01f);
            Assert.AreEqual(1f + 2f * config.alertRatePerPig, sim.AlertRate, 0.001f);
            foreach (var quest in waiting.Skip(2).Take(10)) free.Invoke(sim, new object[] { quest });
            Assert.AreEqual(1f + config.alertMostPigs * config.alertSpeedPerPig, sim.AlertSpeed, 0.001f, "it stops rising");
        }
    }
}
