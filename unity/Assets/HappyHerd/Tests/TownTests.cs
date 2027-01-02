using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>The Town: streets between houses, hedges to hide in, posters when a butcher sees her.</summary>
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
        public void TheTownHasHedgesAndShopsButNoHayOrMud()
        {
            var town = GameConfig.DefaultPlaces()[2];
            Assert.AreEqual("Town", town.name);
            Assert.AreEqual(PlaceLook.Town, town.look);
            Assert.IsTrue(town.butchers);
            Assert.AreEqual(6, town.shops.Length);
            Assert.IsFalse(town.hay || town.mud);
            Assert.AreEqual(2, sim.MaxButchers, "two butchers at once");
        }

        [Test]
        public void ThereIsTimeToLookRoundBeforeSheIsHungry()
        {
            var usual = ScriptableObject.CreateInstance<GameConfig>();
            foreach (var season in new[] { usual.spring, usual.summer, usual.autumn, usual.winter })
            {
                float seconds = 100f / (usual.hungerDrain * GameConfig.DefaultPlaces()[2].hungerPace * season.hungerDrain);
                Assert.That(seconds, Is.InRange(34f, 46f), "a full Food bar");
            }
            Assert.AreEqual(1f, GameConfig.DefaultPlaces()[1].hungerPace, "the Farm is as it was");
            config.hungerDrain = usual.hungerDrain;
            float before = sim.Hunger;
            Run(2f);
            Assert.AreEqual(2f * usual.hungerDrain * 0.65f, before - sim.Hunger, 0.1f);
            Object.DestroyImmediate(usual);
        }

        [Test]
        public void FoodIsNeverHalfUnderAHedge()
        {
            sim.SpawnFood(200);
            foreach (var food in sim.Foods) Assert.IsFalse(sim.Covered(food.position), $"{food.position}");
            Assert.IsTrue(sim.Covered(AHedge() + new Vector2(28f, 0f)));
        }

        [Test]
        public void TheCardSaysWhatMattersNow()
        {
            sim.HuntersEnabled = true;
            string Said() { var now = Hud.Now(sim, false); return now.what; }
            string soon = null, sold = null, hide = null;
            bool rang = false;
            sim.RunningOut += _ => rang = true;
            for (int i = 0; i < 20 * 120 && hide == null; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                string said = Said();
                if (said == "1 parcel left!") { soon = said; Assert.IsTrue(rang, "the bell rang first"); }
                if (said == "Sold out!") { sold = said; Assert.IsNotNull(soon, "the last parcel was told first"); }
                if (said == "Hide in a hedge!") hide = said;
                if (said != "All quiet") Assert.IsNotNull(PanelIcons.Portrait(Hud.Now(sim, false).picture), said);
            }
            Assert.IsNotNull(sold);
            Assert.IsNotNull(hide, "a butcher came out");
            config.hungerDrain = 10000f;
            Run(0.1f);
            Assert.IsTrue(sim.Starving);
            Assert.AreEqual("Find food!", Said(), "food comes first");
        }

        [Test]
        public void TheDotsTurnRedAtTheLastParcel()
        {
            Assert.AreEqual(ShopViews.DotColour(5), ShopViews.DotColour(3));
            Assert.AreNotEqual(ShopViews.DotColour(3), ShopViews.DotColour(2));
            Assert.Greater(ShopViews.DotColour(1).r, ShopViews.DotColour(1).g * 2f);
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
            sim.Place.posters = true;
            sim.PlayerPosition = new Vector2(240f, 156f);   // the upper street (row 6)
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
            sim.Place.posters = true;
            sim.PlayerPosition = new Vector2(36f, 84f);    // west lane, beside the first shop (rows 2-4)
            sim.AddButcher(new Vector2(168f, 84f));        // the alley between two shops
            Assert.IsFalse(sim.Map.Clear(new Vector2(168f, 84f), sim.PlayerPosition));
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

        Shop TheShop(string key)
        {
            sim.Step(0.05f, Vector2.zero);
            foreach (var shop in sim.Shops) if (shop.settings.key == key) return shop;
            Assert.Fail(key);
            return null;
        }

        [Test]
        public void EveryShopStandsOnItsHouseWithItsDoorOnTheStreet()
        {
            TheShop("green");
            foreach (var shop in sim.Shops)
            {
                for (int y = 0; y < Shop.Deep; y++)
                    for (int x = 0; x < Shop.Wide; x++)
                        Assert.IsTrue(sim.Map.SolidAt(shop.settings.square.x + x, shop.settings.square.y + y), shop.settings.name);
                foreach (var spot in new[] { shop.Door, shop.Counter, shop.Back })
                    Assert.Greater(sim.Map.Steps(sim.Map.NearestOpen(spot, config.bodyRadius), config.playerStart), -1, shop.settings.name);
                Assert.IsTrue(sim.Map.Fits(shop.Door, config.bodyRadius));
            }
        }

        [Test]
        public void EachCustomerTakesAParcelUntilTheShopIsSoldOut()
        {
            var shop = TheShop("mart");
            sim.PlayerPosition = AHedge();
            Assert.AreEqual(config.shopParcels, shop.parcels);
            string soldOut = null;
            float at = 0f, time = 0f;
            sim.SoldOut += s => { soldOut ??= s.settings.key; if (at == 0f) at = time; };
            int before = shop.parcels;
            for (; time < 60f && soldOut == null; time += 0.05f)
            {
                sim.Step(0.05f, Vector2.zero);
                Assert.That(before - shop.parcels, Is.InRange(0, 1), "one at a time");
                before = shop.parcels;
            }
            Assert.AreEqual("mart", soldOut, "the busy discount shop is the first");
            Assert.That(at, Is.InRange(15f, 40f), "there is time to look round first");
            Assert.AreEqual(ShopState.SoldOut, shop.state);
        }

        [Test]
        public void ButchersComeOnlyOutOfShopsThatHaveSoldOut()
        {
            sim.HuntersEnabled = true;
            sim.PlayerPosition = AHedge();
            var shop = TheShop("mart");
            Run(12f);
            Assert.AreEqual(0, sim.Butchers.Count, "no hunter turns up from nowhere");
            int most = 0;
            bool cameOut = false;
            sim.ButcherSteppedOut += s =>
            {
                cameOut = true;
                Assert.AreEqual(0, s.parcels);
                Assert.Less((s.butcher.position - s.Door).magnitude, 20f, "out of his own door");
            };
            for (int i = 0; i < 20 * 80; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                most = Mathf.Max(most, sim.Butchers.Count);
            }
            Assert.IsTrue(cameOut);
            Assert.LessOrEqual(most, config.Place(0).maxButchers);
        }

        [Test]
        public void HeGoesBackWithNothingAndTheShopIsShutUntilTheVanComes()
        {
            sim.HuntersEnabled = true;
            sim.PlayerPosition = AHedge();
            var shop = TheShop("mart");
            for (int i = 0; i < 1500 && shop.butcher == null; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsNotNull(shop.butcher);
            Run(1f);
            Assert.AreEqual(100f, sim.Life);
            for (int i = 0; i < 400 && shop.butcher != null; i++) sim.Step(0.05f, Vector2.zero);
            Assert.AreEqual(ShopState.Shut, shop.state, "he lost her in the hedge");
            Run(config.shopDeliverySeconds + 0.2f);
            Assert.AreEqual(ShopState.Open, shop.state);
            Assert.Greater(shop.parcels, config.shopParcels - 2);
        }

        [Test]
        public void AnOinkSendsHimBackToHisShop()
        {
            sim.HuntersEnabled = true;
            var shop = TheShop("family");
            var butcher = sim.AddButcher(shop.Door + new Vector2(60f, 40f));
            butcher.shop = shop;
            sim.PlayerPosition = butcher.position + new Vector2(40f, 0f);
            Assert.IsTrue(sim.Blast());
            Run(2.5f);
            CollectionAssert.DoesNotContain(sim.Butchers, butcher);
        }

        GreenRoom GoIn(out Shop green)
        {
            green = TheShop("green");
            sim.PlayerPosition = green.Door + new Vector2(0f, 60f);
            for (int i = 0; i < 200 && !green.DoorOpen; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(green.DoorOpen, "its owner looks out, sees her and opens");
            sim.PlayerPosition = green.Door;
            sim.Step(0.05f, Vector2.zero);
            Assert.IsNotNull(sim.Room);
            return sim.Room;
        }

        [Test]
        public void TheGreenShopLetsHerInForTenPlantFoodsAndOneLifeEach()
        {
            typeof(HerdSim).GetProperty("Life").SetValue(sim, 50f);
            var room = GoIn(out var green);
            Assert.AreEqual(10, room.snacks.Count);
            Assert.IsFalse(sim.Blast(), "no Oink in here");
            float life = sim.Life;
            for (int i = 0; i < 600 && sim.Room != null; i++)
            {
                var to = room.snacks.Count > 0 ? room.snacks[0].position - sim.PlayerPosition : Vector2.zero;
                sim.Step(0.05f, new Vector2(Mathf.Abs(to.x) > 3f ? Mathf.Sign(to.x) : 0f, Mathf.Abs(to.y) > 3f ? Mathf.Sign(to.y) : 0f));
            }
            Assert.IsNull(sim.Room, "she leaves by the back door");
            Assert.AreEqual(life + 10f, sim.Life, 0.01f, "all ten can be eaten in one visit");
            Assert.Less((sim.PlayerPosition - green.Back).magnitude, 15f);
            sim.PlayerPosition = green.Door + new Vector2(0f, 60f);
            Run(config.greenRestSeconds * 0.8f);
            Assert.IsFalse(green.DoorOpen, "it rests for a while");
        }

        [Test]
        public void InTheGreenShopSheIsSafeAndTheStreetWaits()
        {
            sim.HuntersEnabled = true;
            var green = TheShop("green");
            var family = TheShop("family");
            var butcher = sim.AddButcher(family.Door);
            butcher.shop = family;
            family.butcher = butcher;
            var room = GoIn(out green);
            float age = sim.Age, life = sim.Life;
            Run(3f);
            Assert.AreEqual(age, sim.Age, "the street stands still");
            Assert.AreEqual(life, sim.Life, 0.01f);
            Run(config.greenRoomSeconds);
            Assert.IsNull(sim.Room, "she can't stay for ever");
            CollectionAssert.DoesNotContain(sim.Butchers, butcher, "he lost her");
        }

        [Test]
        public void EachShopHasItsOwnKindOfCustomersAndNoTwoAlikeInARow()
        {
            var last = new Dictionary<Shop, Townsperson>();
            int kind = 0, others = 0, followed = 0;
            for (float t = 0f; t < 90f; t += 0.1f)
            {
                sim.Step(0.1f, Vector2.zero);
                foreach (var person in sim.Townspeople)
                {
                    if (last.TryGetValue(person.shop, out var before) && person.look <= before.look) continue;
                    Assert.AreEqual(person.shop.settings.plant, person.Kind);
                    if (person.Kind) kind++; else others++;
                    if (before != null) { followed++; Assert.AreEqual(before.look + 1, person.look, "someone else each time"); }
                    last[person.shop] = person;
                }
            }
            Assert.Greater(kind, 0);
            Assert.Greater(others, kind, "most people buy at the butchers'");
            Assert.Greater(followed, 0);
        }

        [Test]
        public void TheFirstCustomersOnTheStreetAreNotTheSamePerson()
        {
            var looks = new HashSet<int>();
            int butchers = 0;
            foreach (var shop in sim.Shops)
                foreach (var person in sim.Townspeople)
                    if (person.shop == shop && !person.Kind) { butchers++; looks.Add(person.look % 4); }
            Assert.AreEqual(5, butchers, "one at each butcher's as she arrives");
            Assert.AreEqual(4, looks.Count, "all four faces are there");
        }

        [Test]
        public void AnOinkBesideTheQueueChangesTheirMinds()
        {
            Run(1f);
            var person = sim.Townspeople.First(p => p.shop.settings.key == "mart" && p.place == 0);
            var mart = person.shop;
            sim.PlayerPosition = person.position + new Vector2(0f, 120f);
            Assert.IsNull(sim.Listener, "too far away");
            sim.PlayerPosition = person.position + new Vector2(10f, 30f);
            Assert.AreSame(person, sim.Listener);
            Assert.AreEqual("Oink at them!", Hud.Now(sim, false).what);
            // From inside a planter beside them it works as well.
            var hedge = sim.Map.SquaresOf(MapGrid.Hide).Select(s => sim.Map.Centre(s)).OrderBy(c => (c - person.position).magnitude).First();
            sim.PlayerPosition = hedge;
            Assert.AreEqual((hedge - person.position).magnitude < config.mindReach, sim.Listener != null, "hidden or not, only how close she is counts");
            sim.PlayerPosition = person.position + new Vector2(10f, 30f);
            int heard = 0, parcels = mart.parcels;
            sim.MindChanged += _ => heard++;
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(1, heard);
            Assert.AreEqual(1, sim.MindsChanged);
            Assert.AreEqual(parcels, mart.parcels, "no parcel sold");
            Assert.IsTrue(person.shop.settings.plant && person.wonOver);
            Assert.IsFalse(person.Kind, "their picture stays their own");
            sim.PlayerPosition = new Vector2(240f, 400f);
            bool served = false;
            for (int i = 0; i < 20 * 40 && !person.gone; i++)
            {
                sim.Step(0.05f, Vector2.zero);
                Assert.IsTrue(sim.Map.Fits(person.position, 2f), $"not through a house: {person.position}");
                served |= person.carries;
            }
            Assert.IsTrue(served, "they buy at the green shop");
            Assert.IsTrue(person.gone, "and go home");
        }

        [Test]
        public void FromThePlanterBesideAShopThereIsOftenSomeoneToWinOver()
        {
            foreach (var key in new[] { "family", "prime", "sausage", "mart" })
            {
                SetUp();
                var shop = TheShop(key);
                sim.PlayerPosition = sim.Map.SquaresOf(MapGrid.Hide).Select(s => sim.Map.Centre(s)).OrderBy(c => (c - shop.Counter).magnitude).First();
                int open = 0, listening = 0;
                for (int i = 0; i < 20 * 60; i++)
                {
                    sim.Step(0.05f, Vector2.zero);
                    if (shop.state != ShopState.Open) break;
                    open++;
                    if (sim.Listener != null) listening++;
                }
                Assert.Greater(listening, open * 0.3f, $"{key}: an Oink should seldom be wasted");
            }
        }

        [Test]
        public void EveryThirdMindBringsTheGreenShopsOwnerToTheWindow()
        {
            var green = TheShop("green");
            green.doorRest = 40f;
            int won = 0;
            for (int i = 0; i < 20 * 90 && won < config.mindsForDoor; i++)
            {
                typeof(HerdSim).GetProperty("BlastCooldown").SetValue(sim, 0f);
                var person = sim.Townspeople.FirstOrDefault(p => p.place >= 0 && !p.shop.settings.plant && p.shop.state == ShopState.Open);
                if (person != null) { sim.PlayerPosition = person.position; sim.Blast(); won = sim.MindsChanged; }
                if (won < config.mindsForDoor) sim.Step(0.05f, Vector2.zero);
            }
            Assert.GreaterOrEqual(won, config.mindsForDoor);
            Assert.AreEqual(0f, green.doorRest);
            Assert.IsTrue(green.looking);
        }

        [Test]
        public void ButchersTurnGreenOnceThePigsOfTheTownAreFree()
        {
            var own = ScriptableObject.CreateInstance<GameConfig>();
            own.hungerDrain = 0f;
            var book = ScriptableObject.CreateInstance<QuestBook>();
            var town = book.quests.Where(q => Gate.Home(own, q) == 2).ToList();
            Assert.AreEqual(7, town.Count);
            foreach (var (free, green) in new[] { (0, 1), (1, 1), (2, 2), (3, 2), (4, 3), (7, 3) })
            {
                var progress = new Progress { startPlace = 2, furthestPlace = 3 };
                foreach (var quest in town.OrderBy(q => q.id == "filmmaker" ? 0 : 1).Take(free)) progress.completedQuests.Add(quest.id);
                var life = new HerdSim(own, new System.Random(3), book, progress) { HuntersEnabled = false };
                typeof(HerdSim).GetProperty("PlaceIndex").SetValue(life, 2);
                Assert.AreEqual(green, life.Shops.Count(s => s.settings.plant), $"{free} pigs free");
                foreach (var shop in life.Shops) Assert.IsNotNull(Resources.Load<Texture2D>("Places/town-shop-" + shop.settings.key), shop.settings.key);
                if (free != 1) continue;
                // The second one is freed while she is here: a shop turns at once.
                string was = null;
                life.TurnedGreen += (shop, name) => was = name;
                progress.completedQuests.Add(town.First(q => !progress.completedQuests.Contains(q.id)).id);
                typeof(HerdSim).GetMethod("UpdateShops", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(life, new object[] { 0.05f });
                Assert.AreEqual("Pig Grill", was);
                Assert.AreEqual(2, life.Shops.Count(s => s.settings.plant));
            }
            Object.DestroyImmediate(own);
            Object.DestroyImmediate(book);
        }

        [Test]
        public void AParcelIsFetchedBroughtAndHeldOut()
        {
            var start = CounterWork.Serving(0f, 240f, 180f);
            Assert.AreEqual(240f, start.column, 0.01f, "first to the parcel");
            Assert.IsFalse(start.holds);
            var onTheWay = CounterWork.Serving(0.45f, 240f, 180f);
            Assert.IsTrue(onTheWay.holds);
            Assert.That(onTheWay.column, Is.InRange(181f, 239f));
            var end = CounterWork.Serving(1f, 240f, 180f);
            Assert.AreEqual(180f, end.column, 0.01f, "in front of the customer");
            Assert.AreEqual(1f, end.givesOut, 0.01f);
            for (float t = 0f; t < 20f; t += 0.1f) Assert.That(CounterWork.Pottering(t), Is.InRange(CounterWork.From, CounterWork.To));
        }
    }
}
