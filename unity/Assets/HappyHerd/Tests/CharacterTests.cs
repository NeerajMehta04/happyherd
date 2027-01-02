using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class CharacterTests
    {
        [Test]
        public void TheButcherSwingsOnlyWhenClose()
        {
            Assert.IsTrue(HunterViews.Swinging(50f, 0f));
            Assert.IsFalse(HunterViews.Swinging(50f, 0.3f));
            Assert.IsFalse(HunterViews.Swinging(120f, 0f));
        }

        [Test]
        public void ALostBabyTurnsGreyAndLeavesOnlyItsTag()
        {
            Assert.Less(Vector3.Distance(new Vector3(1f, 0f, 0f), HunterViews.MemorialFade(0f)), 0.001f);
            Assert.Less(Vector3.Distance(new Vector3(0f, 1f, 0f), HunterViews.MemorialFade(1.5f)), 0.001f);
            Assert.Less(Vector3.Distance(new Vector3(0f, 0f, 1f), HunterViews.MemorialFade(3f)), 0.001f);
            Assert.Less(Vector3.Distance(Vector3.zero, HunterViews.MemorialFade(HunterViews.MemorialSeconds)), 0.001f);
        }

        [Test]
        public void TheBadgeFaceGrowsWithThePiglet()
        {
            Assert.AreEqual("piglet-face-newborn", HunterViews.FaceFor(HerdSim.BabyPhase(90f, 90f)));
            Assert.AreEqual("piglet-face", HunterViews.FaceFor(HerdSim.BabyPhase(60f, 90f)));
            Assert.AreEqual("piglet-face-worried", HunterViews.FaceFor(HerdSim.BabyPhase(10f, 90f)));
        }

        [Test]
        public void EveryCratePictureLoads()
        {
            foreach (var name in CrateView.Pictures)
                Assert.IsNotNull(CharacterArt.Load(name, 140f, 70f), name);
        }

        [Test]
        public void TheCratedSowBlinksWhileNursingAndShovesWhenWeaned()
        {
            Assert.AreEqual(0, CrateView.Frame(CrateStage.Nursing, 0.1f));
            Assert.AreEqual(1, CrateView.Frame(CrateStage.Nursing, 0.4f));
            Assert.AreEqual(4, CrateView.Frame(CrateStage.Nursing, 4f));
            Assert.AreEqual(5, CrateView.Frame(CrateStage.Weaned, 0.1f));
            Assert.AreEqual(6, CrateView.Frame(CrateStage.Weaned, 1f));
        }

        [Test]
        public void CapeFlutterSwingsThroughTheMiddle()
        {
            var frames = new[] { 0, 1, 2, 3, 4 };
            for (int i = 0; i < frames.Length; i++) frames[i] = CharacterArt.Flutter((i + 0.5f) / 6f);
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 2, 0 }, frames);
        }

        [Test]
        public void EveryCharacterPictureLoads()
        {
            foreach (var name in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "sow-oink", "sow-sneak", "sow-charge",
                "farmer-lantern", "farmer-spotted", "investigator", "vet", "journalist", "whistleblower", "sow-super", "sow-super-up", "sow-super-down", "piglet-face", "piglet-face-newborn", "piglet-face-worried", "piglet-face-lost", "ear-tag", "crate-empty", "butcher-raised", "butcher", "farmer", "chef", "child", "child-run-1", "child-run-2", "piglet",
                "hunter-stand", "hunter-aim", "deer-graze", "deer-alert", "jay", "jay-scold" })
                Assert.IsNotNull(CharacterArt.Load(name, 40f, 16f), name);
        }

        [TestCase(58f, 58f)]
        [TestCase(422f, 58f)]
        [TestCase(200f, 100f)]
        [TestCase(200f, 300f)]
        public void AVisitorsNameAndBubbleStayInTheField(float x, float y)
        {
            foreach (var id in QuestViews.Pictures.Keys)
            {
                var v = new Visitor { quest = new Quest { id = id }, position = new Vector2(x, y) };
                Vector2 name = QuestViews.NameSpot(v), bubble = QuestViews.BubbleSpot(v, 480f);
                foreach (var at in new[] { name, bubble })
                {
                    Assert.GreaterOrEqual(at.y, 20f, id);
                    Assert.That(at.x, Is.InRange(20f, 460f), id);
                }
                Assert.Greater((name - bubble).magnitude, 25f, id + ": neither covers the other");
            }
        }

        [Test]
        public void EveryVisitorIsDrawnAndTheirNamesSitAboveThem()
        {
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                foreach (var pair in QuestViews.Pictures)
                {
                    Assert.IsTrue(book.quests.Exists(q => q.id == pair.Key), pair.Key + " is a quest");
                    Assert.IsNotNull(CharacterArt.Load(pair.Value.picture, pair.Value.height, 19f), pair.Value.picture);
                    Assert.AreEqual(pair.Value.height - 2f, QuestViews.LabelHeight(pair.Key), 0.01f, pair.Key);
                }
                Assert.IsNull(book.quests.Find(q => !QuestViews.Pictures.ContainsKey(q.id)), "all 20 have a picture");
                Assert.AreEqual(30f, QuestViews.LabelHeight("someone new"), "a painted visitor's name sits lower");
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void APictureIsDrawnAtTheAskedHeight()
        {
            var sprite = CharacterArt.Load("butcher", 48f, 16f);
            Assert.AreEqual(48f, sprite.bounds.size.y * HappyHerdGame.PixelsPerUnit, 0.1f);
            Assert.AreEqual(-16f, sprite.bounds.min.y * HappyHerdGame.PixelsPerUnit, 0.1f);
        }

        [Test]
        public void DangerShowsOverPleasureAndTiredness()
        {
            Assert.AreEqual(Mood.Scared, CharacterArt.SowMood(false, true, true, true));
            Assert.AreEqual(Mood.Oink, CharacterArt.SowMood(true, true, false, false));
            Assert.AreEqual(Mood.Sleepy, CharacterArt.SowMood(false, false, false, true));
            Assert.AreEqual(Mood.Calm, CharacterArt.SowMood(false, false, false, false));
        }

        [Test]
        public void SheSneaksInTheDarkAndChargesAtTheDoor()
        {
            Assert.AreEqual(Mood.Sneak, CharacterArt.SowMood(false, false, false, true, sneaking: true));
            Assert.AreEqual(Mood.Scared, CharacterArt.SowMood(false, true, false, false, sneaking: true));
            Assert.AreEqual(Mood.Happy, CharacterArt.SowMood(false, false, true, false, sneaking: true));
            Assert.AreEqual(Mood.Charge, CharacterArt.SowMood(false, true, false, false, sneaking: true, charging: true));
            Assert.AreEqual(Mood.Oink, CharacterArt.SowMood(true, false, false, false, charging: true));
        }

        [Test]
        public void TheFarmerCarriesALanternInTheDarkAndPointsWhenHeSeesHer()
        {
            Assert.AreEqual("farmer", HunterViews.FarmerPicture(false, HunterState.Chasing));
            Assert.AreEqual("farmer-lantern", HunterViews.FarmerPicture(true, HunterState.Patrolling));
            Assert.AreEqual("farmer-spotted", HunterViews.FarmerPicture(true, HunterState.Chasing));
            Assert.AreEqual("farmer-lantern", HunterViews.FarmerPicture(true, HunterState.Fleeing));
        }

        [Test]
        public void TheShedHasDrawnCratesTroughsAndADoor()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            var shed = config.Place(0);
            var pieces = PlaceArt.Pieces(new MapGrid(shed.map, config.fieldSize), shed, HappyHerdGame.PixelsPerUnit);
            // Its crates hold the pigs waiting there, so CrateSowViews draws them, one per row of crate squares.
            Assert.IsTrue(CrateSowViews.Drawn(shed));
            Assert.AreEqual(0, pieces.FindAll(p => p.kind == MapGrid.Crate).Count, "not drawn twice");
            var sim = TestWorld.LockIn(new HerdSim(config, new System.Random(1), UnityEngine.ScriptableObject.CreateInstance<QuestBook>()) { HuntersEnabled = false });
            Assert.AreEqual(4, sim.CratedSows.Count, "one crate per row of crate squares");
            Assert.AreEqual(4, pieces.FindAll(p => p.kind == MapGrid.Trough).Count);
            var door = pieces.Find(p => p.kind == MapGrid.Door);
            Assert.IsNotNull(door);
            Assert.AreEqual(3, door.frames.Length);
            foreach (var frame in door.frames) Assert.IsNotNull(frame);
            Assert.AreEqual(192f, door.centre.x, 0.01f, "centred on the door squares");
        }

        [Test]
        public void TheRescuersTruckWaitsLoadedAndTheSnowLiesOnIt()
        {
            var truck = RoadOutView.Loaded("farm-truck", HappyHerdGame.PixelsPerUnit);
            var snow = RoadOutView.Loaded("farm-truck-snow", HappyHerdGame.PixelsPerUnit);
            Assert.IsNotNull(truck, "farm-truck");
            Assert.IsNotNull(snow, "farm-truck-snow");
            Assert.AreEqual(truck.rect.size, snow.rect.size, "the snow lies where it should");
        }

        [Test]
        public void TheTownTheForestTheGetawayAndTheSanctuaryHaveDrawnPieces()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            float ppu = HappyHerdGame.PixelsPerUnit;
            var town = config.Place(2);
            var forest = config.Place(3);
            Assert.AreEqual(PlaceLook.Town, town.look);
            Assert.AreEqual(PlaceLook.Forest, forest.look);
            Assert.IsNotNull(PlaceArt.HidePicture(town, 24f, ppu), "town-hedge");
            Assert.IsNotNull(PlaceArt.HidePicture(forest, 24f, ppu), "forest-fern");
            Assert.IsNotNull(PlaceArt.Poster(town, ppu));
            Assert.IsNotNull(PlaceArt.FloorPicture(forest, config.fieldSize, ppu), "forest-floor");
            Assert.IsNotNull(PlaceArt.FloorPicture(config.Place(1), config.fieldSize, ppu), "farm-floor");
            foreach (var name in new[] { "pickup", "farmer-pickup", "film-car", "straw", "straw-top" })
                Assert.IsNotNull(GetawayArt.Drawn(name, 0f, 400f, 200f, ppu), name);
            var bale = GetawayArt.Drawn("bale", 40f, ppu);
            Assert.IsNotNull(bale);
            Assert.AreEqual(40f / ppu, bale.bounds.size.x, 0.01f);
            var sky = GetawayArt.DrawnSky(config.fieldSize, ppu);
            Assert.IsNotNull(sky, "getaway-sky");
            Assert.AreEqual((GetawayArt.RoadTop + 4f) / ppu, sky.bounds.size.y, 0.01f, "the sky reaches down to the road");
            Assert.GreaterOrEqual(sky.bounds.size.x, config.fieldSize / ppu - 0.01f, "and covers the field's width");
            Assert.AreEqual(config.fieldSize / 2f / ppu, sky.bounds.center.x, 0.01f, "centred");
            foreach (bool far in new[] { true, false })
            {
                var hills = GetawayArt.DrawnHills(far, ppu);
                Assert.IsNotNull(hills, far ? "getaway-hills-far" : "getaway-hills-near");
                Assert.AreEqual(-GetawayArt.HillsBottom / ppu, hills.bounds.min.y, 0.01f, "the hills stand behind the road");
                Assert.IsTrue(hills.texture.isReadable == false || hills.texture.GetPixel(4, hills.texture.height - 4).a < 0.1f, "the sky above them is cut away");
            }
            var road = GetawayArt.DrawnRoad(ppu, out float roadWidth);
            Assert.IsNotNull(road, "getaway-road");
            float asphaltTop = -road.bounds.max.y * ppu + GetawayArt.RoadPictureTop * road.bounds.size.y * ppu;
            Assert.AreEqual(GetawayArt.RoadTop, asphaltTop, 0.5f, "the asphalt starts where the painted road did");
            Assert.AreEqual(roadWidth / ppu, road.bounds.size.x, 0.01f);
            Assert.GreaterOrEqual(GetawayArt.BandTiles(roadWidth, config.fieldSize) * roadWidth, 2f * roadWidth + config.fieldSize, "enough road to slide a whole period");
            var meadow = SanctuaryArt.Backdrop();
            Assert.AreEqual(SanctuaryArt.Width / ppu, meadow.bounds.size.x, 0.01f);
            Assert.AreEqual(SanctuaryArt.Height / ppu, meadow.bounds.size.y, 0.05f, "the meadow is cut to the Sanctuary's shape");
        }

        [Test]
        public void TheForestHasDrawnTreesBushesAndLogs()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            float ppu = HappyHerdGame.PixelsPerUnit;
            var forest = config.Place(3);
            var map = new MapGrid(forest.map, config.fieldSize);
            var pieces = PlaceArt.Pieces(map, forest, ppu);
            int trees = 0, bushes = 0, logs = 0;
            foreach (var piece in pieces)
            {
                if (piece.kind == MapGrid.Wall) trees++;
                if (piece.kind == MapGrid.Trough) bushes++;
                if (piece.kind == MapGrid.Log)
                {
                    logs++;
                    Assert.AreEqual(23f, piece.frames[0].bounds.size.x * piece.widen * ppu, 0.5f, "each log fills its column");
                }
                var half = piece.frames[0].bounds.size * ppu / 2f;
                if (piece.kind == MapGrid.Wall)
                    Assert.IsTrue(piece.centre.x - half.x >= -0.01f && piece.centre.x + half.x <= config.fieldSize + 0.01f
                        && piece.centre.y - half.y >= -0.01f && piece.centre.y + half.y <= config.fieldSize + 0.01f, "trees stay inside the field");
            }
            Assert.AreEqual(new System.Collections.Generic.List<Vector2Int>(map.SquaresOf(MapGrid.Wall)).Count, trees);
            Assert.AreEqual(new System.Collections.Generic.List<Vector2Int>(map.SquaresOf(MapGrid.Trough)).Count, bushes);
            Assert.AreEqual(2, logs, "two logs side by side across the river");
            Assert.AreEqual(1, pieces.FindAll(p => p.kind == MapGrid.Water).Count, "one river right across");
            Assert.AreEqual(new System.Collections.Generic.List<Vector2Int>(map.SquaresOf(MapGrid.Bait)).Count, pieces.FindAll(p => p.kind == MapGrid.Bait).Count, "a corn pile under each stand");
            Assert.IsNotNull(PlaceArt.Picture(forest, "stand"), "the empty stand");

            var town = config.Place(2);
            var streets = new MapGrid(town.map, config.fieldSize);
            var townPieces = PlaceArt.Pieces(streets, town, ppu);
            Assert.AreEqual(0, townPieces.FindAll(p => p.kind == MapGrid.Wall).Count, "the Town's roofs stay painted");
            // Its shop fronts are ShopViews' (they change); every shop has its own picture and people to buy there.
            Assert.AreEqual(0, townPieces.FindAll(p => p.kind == PlaceArt.Shop).Count);
            foreach (var shop in town.shops) Assert.IsNotNull(Resources.Load<Texture2D>("Places/town-shop-" + shop.key), shop.name);
            foreach (var piece in new[] { "shop-green-open", "parcel", "soldout", "closed", "doorway", "green-room", "green-bag" })
                Assert.IsNotNull(Resources.Load<Texture2D>("Places/town-" + piece), piece);
            Assert.GreaterOrEqual(ShopViews.Looks("shopper-").Count, 4, "the butchers' customers");
            Assert.GreaterOrEqual(ShopViews.Looks("shopper-kind-").Count, 2, "the green shop's own, kind customers");
            Assert.IsNotNull(ShopViews.OwnerFace(17f));
            Assert.IsNotNull(Resources.Load<Texture2D>("Characters/butcher-serving"), "he smiles as he serves");
            Assert.AreNotSame(ShopViews.SellerFace("family", 20f).texture, ShopViews.CrossFace("family", 18f).texture, "and not once all is sold");
            // Each of the other butchers is a man of his own, behind his counter and on the street.
            foreach (var key in new[] { "prime", "mart", "grill", "sausage" })
            {
                foreach (var pose in new[] { "", "-raised", "-walk-1", "-walk-2", "-serving" })
                    Assert.IsNotNull(Resources.Load<Texture2D>($"Characters/butcher-{key}{pose}"), key + pose);
                Assert.AreNotSame(ShopViews.SellerFace("family", 20f).texture, ShopViews.SellerFace(key, 20f).texture);
            }
            foreach (var key in new[] { "mart-green", "grill-green" }) Assert.IsNotNull(Resources.Load<Texture2D>($"Characters/butcher-{key}-serving"), key);
            foreach (var key in new[] { "family", "green", "prime", "mart", "grill", "sausage" }) Assert.IsNotNull(Resources.Load<Texture2D>($"Places/town-shop-{key}-snow"), key);
            var roofs = townPieces.FindAll(p => p.kind == PlaceArt.RoofPiece);
            Assert.AreEqual(town.shops.Length, roofs.Count, "a roof on every shop");
            Assert.AreNotEqual(roofs[0].tint, roofs[1].tint, "each house its own colour");
            Assert.IsNotNull(PlaceArt.FloorPicture(town, config.fieldSize, ppu), "town-floor");
        }

        [Test]
        public void TheFarmHasADrawnWinterAndHay()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            float ppu = HappyHerdGame.PixelsPerUnit;
            var farm = config.Place(1);
            var trees = PlaceArt.Pieces(new MapGrid(farm.map, config.fieldSize), farm, ppu).FindAll(p => p.kind == MapGrid.Wall);
            Assert.IsNotEmpty(trees);
            foreach (var tree in trees)
            {
                Assert.IsNotNull(tree.winter, "farm-tree-winter");
                Assert.AreEqual(tree.frames[0].bounds.size.x, tree.winter.bounds.size.x, 0.01f, "the snow fits the tree under it");
            }
            var ground = PlaceArt.WinterFloor(config.fieldSize, ppu);
            Assert.IsNotNull(ground, "farm-floor-winter");
            Assert.AreEqual(config.fieldSize, ground.bounds.size.x * ppu, 0.1f);
            var back = NatureArt.DrawnHay("farm-hay", config.hayRadius, ppu);
            var front = NatureArt.DrawnHay("farm-hay-front", config.hayRadius, ppu);
            Assert.IsNotNull(back, "farm-hay");
            Assert.IsNotNull(front, "farm-hay-front");
            Assert.AreEqual(back.bounds.min.y, front.bounds.min.y, 0.001f, "the front half lies exactly over the pile");
            Assert.AreEqual(back.bounds.size.x, front.bounds.size.x, 0.001f);
        }

        [Test]
        public void TheFarmHasADrawnFenceAndTrees()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            float ppu = HappyHerdGame.PixelsPerUnit;
            var farm = config.Place(1);
            Assert.AreEqual(PlaceLook.Field, farm.look);
            var pieces = PlaceArt.Pieces(new MapGrid(farm.map, config.fieldSize), farm, ppu);
            var fence = pieces.FindAll(p => p.kind == PlaceArt.FencePiece);
            Assert.AreEqual(16, fence.Count, "four stretches on each side");
            // Each stretch reaches from post to post: next to each other they leave no gap.
            float length = fence[0].frames[0].bounds.size.x * ppu;
            Assert.AreEqual((config.fieldSize - 68f) / 4f, length * (1f - 0.105f), 0.5f);
            Assert.AreEqual(PlaceholderArt.Trees.Length - 3, pieces.FindAll(p => p.kind == MapGrid.Wall).Count, "a tree on every spot but the barn's corner");
            foreach (var piece in pieces)
            {
                var half = piece.frames[0].bounds.size * ppu / 2f;
                if (piece.kind == MapGrid.Wall)
                    Assert.IsTrue(piece.centre.x - half.x >= -0.01f && piece.centre.y - half.y >= -0.01f
                        && piece.centre.x + half.x <= config.fieldSize + 0.01f && piece.centre.y + half.y <= config.fieldSize + 0.01f, "trees stay inside the field");
            }
        }

        [Test]
        public void HerOutlineLinesUpWithEachPicture()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            foreach (var name in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "sow-oink", "sow-sneak", "sow-charge", "sow-super", "sow-super-up", "sow-super-down" })
            {
                var picture = CharacterArt.Load(name, 51f, 16f);
                var outline = CharacterArt.Rim(picture, 1.6f, Color.white);
                Assert.IsNotNull(outline, name + " can be read");
                Assert.AreEqual(picture.bounds.size.x + 3.2f / ppu, outline.bounds.size.x, 0.6f / ppu, name);
                Assert.AreEqual(picture.bounds.center.x, outline.bounds.center.x, 0.2f / ppu, name + " stays centred");
                Assert.AreEqual(picture.bounds.min.y - 1.6f / ppu, outline.bounds.min.y, 0.4f / ppu, name + " stays on her feet");
            }
            Assert.IsNull(CharacterArt.Rim(CharacterArt.Load("sow-calm", 51f, 16f), 0f, Color.white), "a width of 0 turns it off");
        }

        [Test]
        public void SheWalksWithAnyFaceOnHerWalkingLegs()
        {
            var calm = CharacterArt.Load("sow-calm", 51f, 16f);
            foreach (var step in new[] { "sow-walk-1", "sow-walk-2" })
            {
                var legs = CharacterArt.Load(step, 51f, 16f);
                Assert.IsNotNull(legs, step);
                foreach (var face in new[] { "sow-calm", "sow-happy", "sow-scared", "sow-sleepy", "sow-oink", "sow-sneak" })
                {
                    var picture = CharacterArt.Load(face, 51f, 16f);
                    var walking = CharacterArt.WithLegs(picture, legs, CharacterArt.SowLegLine);
                    Assert.IsNotNull(walking, face + " on " + step);
                    Assert.AreEqual(picture.bounds.size, walking.bounds.size, face + " keeps its size");
                    Assert.AreEqual(picture.bounds.center, walking.bounds.center, face + " stays in place");
                    Assert.IsNotNull(CharacterArt.Rim(walking, 1.6f, Color.white), "and gets an outline");
                }
            }
            Assert.IsNull(CharacterArt.WithLegs(calm, CharacterArt.Load("farmer", 51f, 16f), CharacterArt.SowLegLine), "pictures of other sizes don't mix");
            Assert.AreNotEqual(CharacterArt.WalkFrame(0.5f), CharacterArt.WalkFrame(0.5f + Mathf.PI), "the feet take turns");
        }

        /// <summary>How many pixels differ between two pictures of one size, in the rows from <paramref name="y0"/> to <paramref name="y1"/>.</summary>
        static int Different(Sprite a, Sprite b, float y0, float y1)
        {
            var one = a.texture.GetPixels32();
            var two = b.texture.GetPixels32();
            Assert.AreEqual(one.Length, two.Length);
            int w = a.texture.width, h = a.texture.height, count = 0;
            for (int y = (int)(y0 * h); y < (int)(y1 * h); y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 p = one[y * w + x], q = two[y * w + x];
                    if (Mathf.Abs(p.a - q.a) > 60 || (p.a > 100 && Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) > 90)) count++;
                }
            return count;
        }

        [Test]
        public void HerFeetTakeTurnsWhileSheSneaksAndCharges()
        {
            Sprite left = CharacterArt.Load("sow-walk-1", 51f, 16f), right = CharacterArt.Load("sow-walk-2", 51f, 16f);
            var sneak = CharacterArt.Load("sow-sneak", 51f, 16f);
            Assert.Greater(Different(CharacterArt.WithLegs(sneak, left, CharacterArt.SowLegLine), CharacterArt.WithLegs(sneak, right, CharacterArt.SowLegLine), 0f, 0.23f), 300, "sneaking");

            var leap = CharacterArt.Load("sow-charge", 51f, 16f);
            var gathered = CharacterArt.WithLegs(leap, right, CharacterArt.ChargeLegLine);
            Assert.Greater(Different(leap, gathered, 0f, 0.23f), 300, "charging");
            Assert.AreEqual(0, Different(leap, gathered, 0.35f, 1f), "her face stays");
        }

        [Test]
        public void AFreedPigWalksInHerCoatAndHerMarkingsStayPut()
        {
            var steps = new[] { Resources.Load<Texture2D>("Characters/sow-walk-1-large"), Resources.Load<Texture2D>("Characters/sow-walk-2-large") };
            var book = ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                // One of each kind of coat is enough: spots, patches, streaks, a band, a plain one.
                foreach (var pig in book.quests.GroupBy(q => q.pattern).Select(g => g.First()))
                {
                    var standing = CharacterArt.Recoat(PigCoats.Drawing, pig, PigLayout.Standing, pig.id, true);
                    var walk = CoatArt.Walk(PigCoats.Drawing, steps, 0.26f, pig, PigLayout.Standing, pig.id, true);
                    Assert.IsNotNull(walk, pig.pigName);
                    var still = standing.GetPixels32();
                    var left = walk[0].GetPixels32();
                    var right = walk[1].GetPixels32();
                    int w = standing.width, legs = 0, moved = 0;
                    for (int i = 0; i < still.Length; i++)
                    {
                        bool above = i / w >= standing.height * 0.27f;
                        int d = Mathf.Abs(left[i].a - right[i].a) + Mathf.Abs(left[i].r - right[i].r) + Mathf.Abs(left[i].g - right[i].g) + Mathf.Abs(left[i].b - right[i].b);
                        if (!above && d > 90) legs++;
                        if (above && (d > 0 || Mathf.Abs(left[i].r - still[i].r) > 0)) moved++;
                    }
                    Assert.AreEqual(0, moved, pig.pigName + "'s face, body and markings stay as they are");
                    Assert.Greater(legs, 1000, pig.pigName + "'s feet take turns");
                    foreach (var texture in walk) Object.DestroyImmediate(texture);
                    Object.DestroyImmediate(standing);
                }
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void TheFarmerTheButcherAndTheDeerHaveStepsOnOneCrop()
        {
            foreach (var who in new[] { "farmer", "butcher", "deer-run" })
            {
                var first = CharacterArt.Load(who == "deer-run" ? "deer-run-1" : who + "-walk-1", 60f, 20f);
                var second = CharacterArt.Load(who == "deer-run" ? "deer-run-2" : who + "-walk-2", 60f, 20f);
                Assert.IsNotNull(first, who);
                Assert.IsNotNull(second, who);
                Assert.AreEqual(first.bounds.size, second.bounds.size, who + " doesn't jump between steps");
                if (who != "deer-run") Assert.AreEqual(CharacterArt.Load(who, 60f, 20f).bounds.size, first.bounds.size, who + " steps from where he stands");
            }
        }

        [Test]
        public void TheEffectsAreDrawn()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            foreach (var name in new[] { "sparkle", "heart", "puff" })
            {
                var shape = Effects.Drawn(name, 16f);
                Assert.IsNotNull(shape, name);
                Assert.AreEqual(16f / ppu, Mathf.Max(shape.bounds.size.x, shape.bounds.size.y), 0.01f, name + " is as big as a dot");
            }
            var swoosh = Effects.Drawn("swoosh", Effects.SwooshLength);
            Assert.IsNotNull(swoosh, "swoosh");
            Assert.Greater(swoosh.bounds.size.x, swoosh.bounds.size.y, "the swoosh lies along the swing");
            var wave = Effects.DrawnWave();
            Assert.IsNotNull(wave, "oink-wave");
            Assert.AreEqual(200f / Effects.WaveRing / ppu, wave.bounds.size.x, 0.01f, "its ring is where the painted ring was");
            Assert.Greater(Effects.ParticleOrder, 30, "the bits fly in front of her");
            Assert.Less(Effects.ParticleOrder, 32, "but hedges and ferns still hide them");
        }

        [Test]
        public void ThePanelsHaveDrawnIcons()
        {
            foreach (var name in PanelIcons.Seasons) Assert.IsNotNull(PanelIcons.Load(name), name);
            foreach (var name in new[] { "happy", "age", "tag" }) Assert.IsNotNull(PanelIcons.Load(name), name);
            Assert.IsNotNull(PanelIcons.Apple(), "Hunger and Fed use the drawn apple");
            Assert.IsNotNull(PanelIcons.Heart(), "Life uses the effect heart");
            var logo = PanelIcons.Load("logo");
            Assert.IsNotNull(logo, "logo");
            Assert.LessOrEqual(36f * logo.rect.width / logo.rect.height, ScreenLayout.PanelWidth - 124f + 4f, "the logo fits beside the sound button");
        }

        [Test]
        public void TheShedsCratesHoldDrawnSowsInTheirOwnCoats()
        {
            var shed = GameConfig.DefaultPlaces()[0];
            Assert.IsTrue(CrateSowViews.Drawn(shed), "the Shed's crate pictures are there");
            var calm = PlaceArt.Picture(shed, "crate-sow");
            foreach (var piece in new[] { "crate-sow-blink", "crate-sow-up", "crate-open" })
            {
                var picture = PlaceArt.Picture(shed, piece);
                Assert.IsNotNull(picture, piece);
                Assert.AreEqual(new Vector2(calm.width, calm.height), new Vector2(picture.width, picture.height), piece + " shares one crop, so they swap in place");
            }
            Assert.IsTrue(calm.isReadable, "readable, to be recoloured");
            var coat = SuperArt.CoatColor("Hazel");
            var coated = CharacterArt.Recoat(calm, coat, readable: true);
            try
            {
                int pink = 0, turned = 0;
                var before = calm.GetPixels32();
                var after = coated.GetPixels32();
                for (int i = 0; i < before.Length; i++)
                {
                    Color c = before[i];
                    if (c.a < 0.5f || !(c.r > 0.55f && c.r - c.g > 0.05f && c.b > c.g * 0.82f)) continue;
                    pink++;
                    if (!before[i].Equals(after[i])) turned++;
                }
                Assert.Greater(pink, 2000, "she is drawn pink");
                Assert.Greater(turned, pink * 0.9f, "and the pink turns to her coat");
            }
            finally { Object.DestroyImmediate(coated); }
        }

        [Test]
        public void EachBreedsMarkingsLandOnHerShouldersFeetOrFace()
        {
            var sow = PigCoats.Drawing;
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                // How much of her skin in a part of the picture took the marking colour.
                float Share(string quest, System.Func<Vector2, bool> inside)
                {
                    var pig = book.quests.Find(q => q.id == quest);
                    var coated = CharacterArt.Recoat(sow, pig, PigLayout.Standing, pig.id, readable: true);
                    var plain = CharacterArt.Recoat(sow, new Quest { coat = pig.coat, skin = pig.skin, pattern = CoatPattern.Plain }, PigLayout.Standing, "", readable: true);
                    var before = sow.GetPixels32();
                    var after = coated.GetPixels32();
                    var unmarked = plain.GetPixels32();
                    int skin = 0, marked = 0;
                    for (int i = 0; i < before.Length; i++)
                    {
                        if (!CharacterArt.IsSkin(before[i])) continue;
                        var point = new Vector2((i % sow.width + 0.5f) / sow.width, 1f - (i / sow.width + 0.5f) / sow.height);
                        if (!inside(point)) continue;
                        skin++;
                        // Marked: it differs from the same coat with no markings.
                        if (!after[i].Equals(unmarked[i])) marked++;
                    }
                    Object.DestroyImmediate(coated);
                    Object.DestroyImmediate(plain);
                    return skin == 0 ? 0f : marked / (float)skin;
                }
                var layout = PigLayout.Standing;
                float aspect = (float)sow.width / sow.height;
                bool In(PigLayout.Oval oval, Vector2 p, float grown) =>
                    new Vector2((p.x - oval.middle.x) * aspect / oval.half.x, (p.y - oval.middle.y) / oval.half.y).magnitude < grown;
                bool OnBand(Vector2 p) => layout.band.Contains(p) && !In(layout.head, p, 1f);
                bool Feet(Vector2 p) => p.y > layout.feet + 0.02f;
                foreach (var belted in new[] { "journalist", "author" })
                    Assert.Greater(Share(belted, OnBand), 0.9f, belted + ": the band is white");
                Assert.Less(Share("author", p => !layout.band.Contains(p) && p.x < 0.95f && p.x > layout.band.xMax + 0.06f), 0.02f, "the Hampshire is black behind her belt");
                Assert.AreEqual(0f, Share("author", p => In(layout.snout, p, 0.9f)), "with a black snout");
                Assert.Greater(Share("journalist", p => In(layout.snout, p, 0.9f)), 0.95f, "the Saddleback's snout is white, so the two are told apart");
                foreach (var socks in new[] { "photographer", "corp-ethics", "filmmaker" })
                    Assert.Greater(Share(socks, Feet), 0.9f, socks + " has white feet");
                Assert.Greater(Share("filmmaker", p => In(layout.face, p, 0.85f)), 0.9f, "the Hereford has a white face");
                Assert.Greater(Share("chef", p => In(layout.snout, p, 0.9f)), 0.95f, "the Mangalica's snout is dark");
                Assert.That(Share("investigator", p => true), Is.InRange(0.03f, 0.35f), "the Old Spots has a few spots, not a black coat");
                Assert.AreEqual(0f, Share("child-bond", p => p.y < 0.6f), "the Red Wattle's flecks are only on her belly");
                Assert.AreEqual(0f, Share("kind-vet", p => true), "the Tamworth is plain ginger");
                Assert.That(Share("lawyer", p => true), Is.InRange(0.25f, 0.75f), "the Ossabaw is part black, part tan");
                Assert.AreEqual(0f, Share("lawyer", p => p.x > 0.8f && Mathf.Abs(p.y - layout.tail.y) < 0.03f), "and her tail is black");
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void HerMarkingsStayOnTheSamePartsOfHerWhateverSheDoes()
        {
            var book = ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                var poses = PigSheet.Drawn.Select(d => (d.picture, d.layout)).ToList();
                poses.Add(("Characters/sow-calm-large", PigLayout.Standing));
                poses.Add(("Characters/sow-happy-large", PigLayout.Laughing));
                foreach (var (file, layout) in poses)
                {
                    // Her own pictures are kept as files the game can't read.
                    var drawing = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    drawing.LoadImage(System.IO.File.ReadAllBytes("Assets/HappyHerd/Resources/" + file + ".png"));
                    int w = drawing.width, h = drawing.height;
                    Color32[] Coat(string id)
                    {
                        var coated = CoatArt.Paint(drawing, book.quests.Find(q => q.id == id), layout, id, true);
                        var pixels = coated.GetPixels32();
                        Object.DestroyImmediate(coated);
                        return pixels;
                    }
                    Color32 At(Color32[] pixels, Vector2 p) => pixels[Mathf.Clamp((int)((1f - p.y) * h), 0, h - 1) * w + Mathf.Clamp((int)(p.x * w), 0, w - 1)];
                    Vector2 Place(PigPlace place) => layout.places[(int)place];
                    bool Shown(PigPlace place) => Place(place) != Vector2.zero;

                    foreach (var id in new[] { "journalist", "author" })
                    {
                        var coat = Coat(id);
                        Assert.Greater(At(coat, Place(PigPlace.Foreleg)).g, 130, $"{file}, {id}: her front leg is white");
                        if (Shown(PigPlace.Shoulder)) Assert.Greater(At(coat, Place(PigPlace.Shoulder)).g, 130, $"{file}, {id}: and her shoulder");
                        foreach (var black in new[] { PigPlace.Loin, PigPlace.Rump, PigPlace.Haunch, PigPlace.LeftEar, PigPlace.RightEar })
                            if (Shown(black)) Assert.Less(At(coat, Place(black)).g, 110, $"{file}, {id}: her {black} is black");
                    }
                    foreach (var id in new[] { "investigator", "schoolteacher" })
                    {
                        var coat = Coat(id);
                        var own = Breeds.Spots[id];
                        foreach (var place in new[] { PigPlace.LeftEar, PigPlace.RightEar, PigPlace.Shoulder, PigPlace.Foreleg, PigPlace.Back, PigPlace.Rump, PigPlace.Haunch })
                        {
                            if (!Shown(place)) continue;
                            bool marked = own.Any(s => s.place == place);
                            // Only a place with nothing of a neighbour's over it says that she has none there.
                            if (marked) Assert.Less(At(coat, Place(place)).b, 110, $"{file}, {id}: the mark on her {place}");
                            else if (place == PigPlace.LeftEar || place == PigPlace.RightEar || place == PigPlace.Foreleg)
                                Assert.Greater(At(coat, Place(place)).b, 110, $"{file}, {id}: no mark on her {place}");
                        }
                    }
                    // The marks of her head go by her eyes.
                    Assert.Less((layout.OnStandingHead(layout.leftEye.middle) - PigLayout.Standing.leftEye.middle).magnitude, 0.03f, file);
                    Assert.Less((layout.OnStandingHead(layout.rightEye.middle) - PigLayout.Standing.rightEye.middle).magnitude, 0.03f, file);
                    Assert.IsTrue(layout.OnHead(layout.snout.middle), file);
                    Assert.IsFalse(layout.OnHead(Place(PigPlace.Foreleg)), file);
                    Object.DestroyImmediate(drawing);
                }
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void ThePigletsInTheCrateHaveMarkingsOfTheirOwn()
        {
            var shed = GameConfig.DefaultPlaces()[0];
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                var rosie = book.quests.Find(q => q.id == "journalist");
                foreach (var (piece, layout) in new[] { ("crate-sow", PigLayout.Lying), ("crate-sow-blink", PigLayout.Lying), ("crate-sow-up", PigLayout.LookingUp) })
                {
                    var picture = PlaceArt.Picture(shed, piece);
                    var coated = CharacterArt.Recoat(picture, rosie, layout, rosie.id, readable: true);
                    var before = picture.GetPixels32();
                    var after = coated.GetPixels32();
                    Object.DestroyImmediate(coated);
                    int w = picture.width, h = picture.height;
                    // How much of the pink in a box (in the picture's pixels, y down) turned white.
                    float White(float left, float top, float right, float bottom)
                    {
                        int pink = 0, white = 0;
                        for (int y = (int)top; y < bottom; y++)
                            for (int x = (int)left; x < right; x++)
                            {
                                int i = (h - 1 - y) * w + x;
                                if (!CharacterArt.IsSkin(before[i])) continue;
                                pink++;
                                if (after[i].r > 130) white++;
                            }
                        return pink == 0 ? -1f : white / (float)pink;
                    }
                    foreach (int x in new[] { 318, 352, 390, 422 })
                    {
                        Assert.That(White(x, 166, x + 20, 180), Is.InRange(0f, 0.15f), piece + ": the piglet at " + x + " has a black head");
                        Assert.Greater(White(x, 192, x + 20, 201), 0.85f, piece + ": and a white belt");
                    }
                    var snout = layout.snout.middle;
                    Assert.Greater(White(snout.x * w - 8, snout.y * h - 8, snout.x * w + 8, snout.y * h + 8), 0.9f, piece + ": the white is on her snout");
                    for (int i = 0; i < before.Length; i++)
                        if (!layout.OnPigs(new Vector2((i % w + 0.5f) / w, 1f - (i / w + 0.5f) / h)))
                            Assert.IsTrue(before[i].Equals(after[i]), piece + ": the crate and its rust keep their colours");
                }
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void TheBreedsShareOneDrawingAndNoTwoLookAlike()
        {
            var sow = PigCoats.Drawing;
            Assert.Greater(sow.width, Resources.Load<Texture2D>("Characters/sow-calm").width, "cut out larger, so the markings are fine");
            var book = UnityEngine.ScriptableObject.CreateInstance<QuestBook>();
            try
            {
                var before = sow.GetPixels32();
                var painted = new System.Collections.Generic.List<(string name, Color32[] pixels)>();
                foreach (var pig in book.quests)
                {
                    var coated = CharacterArt.Recoat(sow, pig, PigLayout.Standing, pig.id, readable: true);
                    var after = coated.GetPixels32();
                    Object.DestroyImmediate(coated);
                    int moved = 0;
                    for (int i = 0; i < before.Length; i++) if (after[i].a != before[i].a) moved++;
                    Assert.AreEqual(0, moved, pig.pigName + " keeps the drawing's shape");
                    painted.Add((pig.pigName, after));
                }
                for (int a = 0; a < painted.Count; a++)
                    for (int b = a + 1; b < painted.Count; b++)
                    {
                        long apart = 0; int seen = 0;
                        for (int i = 0; i < before.Length; i += 7)
                        {
                            if (before[i].a < 200) continue;
                            Color32 x = painted[a].pixels[i], y = painted[b].pixels[i];
                            apart += Mathf.Abs(x.r - y.r) + Mathf.Abs(x.g - y.g) + Mathf.Abs(x.b - y.b);
                            seen++;
                        }
                        Assert.Greater(apart / (float)seen, 8f, painted[a].name + " and " + painted[b].name + " look different");
                    }
            }
            finally { Object.DestroyImmediate(book); }
        }

        [Test]
        public void TheTownRingIsDrawnBrick()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            var town = config.Place(2);
            Assert.IsNotNull(PlaceArt.Picture(town, "wall"), "town-wall");
            Assert.IsTrue(PlaceArt.Picture(town, "wall").isReadable, "the wall piece can be read, to cut the bricks from");
            var map = new MapGrid(town.map, config.fieldSize);
            Assert.IsNotNull(PlaceArt.Map(map, town, config.fieldSize, HappyHerdGame.PixelsPerUnit, false));
        }

        [Test]
        public void SheMovesLikeABodyNotACard()
        {
            var landing = CharacterArt.Gait(Mathf.PI, 0f);          // a foot comes down
            var midStride = CharacterArt.Gait(Mathf.PI * 1.5f, 0f);
            Assert.Less(landing.scaleY, 1f, "a small squash as each foot lands");
            Assert.Greater(landing.scaleX, 1f, "and she fills out sideways, keeping her size");
            Assert.Greater(midStride.lift, landing.lift, "she rises mid-stride");
            Assert.LessOrEqual(midStride.lift, 2f, "only a little");
            for (float t = 0f; t < 3f; t += 0.1f)
            {
                var still = CharacterArt.Gait(0f, t);
                Assert.AreEqual(0f, still.lift, "standing, she stays on the ground");
                Assert.AreEqual(1f, still.scaleY, 0.02f, "and only breathes");
            }
            Assert.AreNotEqual(CharacterArt.Gait(0f, 0.3f).scaleY, CharacterArt.Gait(0f, 1.6f).scaleY, "the breath moves");
            Assert.Less(CharacterArt.Turn(0f), 1f, "turning round, she narrows for a moment");
            Assert.AreEqual(1f, CharacterArt.Turn(CharacterArt.TurnSeconds), "then fills out again");
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            Assert.AreEqual(0f, config.sowRimWidth, "no paper-sticker outline");
            Assert.That(config.playerSpeed / config.sowStepLength, Is.InRange(4f, 8f), "four to eight steps a second at her usual speed, so her feet keep up");
            Assert.AreEqual(Color.white, config.Place(1).sowTint, "the Farm leaves her as drawn");
            Assert.Less(config.Place(0).sowTint.b, config.Place(0).sowTint.r, "the Shed's lantern light is warm");
        }

        [Test]
        public void BusyFloorsAreDimmedALittle()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            Assert.AreEqual(1f, config.Place(0).floorShade, "the dark Shed is left as it is");
            for (int i = 1; i < 4; i++) Assert.Less(config.Place(i).floorShade, 1f, config.Place(i).name);
            Assert.Less(config.Place(3).floorShade, config.Place(1).floorShade, "the Forest's floor is the busiest");
        }

        [Test]
        public void AllTheFoodIsDrawn()
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            foreach (var name in new[] { "apple", "carrot", "berries", "mushroom", "corn" })
            {
                var sprite = FoodArt.Drawn(name, 9f, ppu);
                Assert.IsNotNull(sprite, name);
                Assert.AreEqual(9f * FoodArt.Size, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) * ppu, 0.1f, name);
            }
            Assert.IsNotNull(FoodArt.Drawn("golden", 9f, ppu));
            Assert.IsNotNull(FoodArt.Glow(9f, ppu));
            Assert.IsNull(FoodArt.Drawn("no-such-food", 9f, ppu));
        }

        [Test]
        public void TheWaddleStopsWhenStandingStill()
        {
            float step = CharacterArt.Step(0f, 2f, 0.02f);
            Assert.Greater(step, 0f);
            Assert.AreEqual(0f, CharacterArt.Step(step, 0f, 0.02f));
        }

        [Test]
        public void AFriendGetsHerOwnCoat()
        {
            var sprite = CharacterArt.Coat(new Color(0.72f, 0.73f, 0.79f), 40f, 16f);
            Assert.IsNotNull(sprite);
            Assert.AreEqual(40f, sprite.bounds.size.y * HappyHerdGame.PixelsPerUnit, 0.1f);
        }
    }
}
