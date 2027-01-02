using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>Reads input, steps the simulation and draws it.</summary>
    public partial class HappyHerdGame : MonoBehaviour
    {
        /// <summary>Field pixels per Unity unit: the 480px field is 10 units wide.</summary>
        public const float PixelsPerUnit = 48f;

        [SerializeField] GameConfig config;
        [SerializeField] QuestBook questBook;

        readonly Dictionary<Food, (Transform body, GameObject root)> foodViews = new();
        HerdSim sim;
        Camera view;
        Transform pig, pigShadow;
        SkyLight skyLight;
        Material pigPlain;
        Sprite pinkPig;
        const float SowHeight = 58f;
        Sprite[] moods;   // by Mood; null when there are no sow pictures
        Sprite[] capeFrames;   // the super pig: cape level, up and down; null without the pictures
        /// <summary>Her two walk frames' legs under each face, by mood then frame; null without the pictures.</summary>
        Sprite[][] walkFrames;
        Sprite[][] capeSteps;   // for each cape picture, her two walk frames; null without them
        float flutter;
        float pleased, oinking;
        bool walking, facingRight;
        /// <summary>Her lean into the way she walks (degrees) and the seconds since she last turned round.</summary>
        float lean, sinceTurn = 1f;
        /// <summary>How far she leans into her walk, in degrees.</summary>
        const float WalkLean = 3f;
        float hop;
        Vector2 lastPosition;
        bool paused;
        Effects effects;
        HunterViews hunterViews;
        Difficulty difficulty;
        Progress progress;
        Hud hud;
        PigVoice voice;
        RoadOutView roadOutView;
        CrateView crateView;
        TerrainViews terrainViews;
        DarkView darkView;
        GetawayView getawayView;
        ShopViews shopViews;
        GreenRoomView roomView;
        ForestViews forestViews;
        FriendViews friendViews;
        Transform aura, cape;
        float superFade, morph = 2f, sparkleTimer;
        SeasonView seasonView;
        SpriteRenderer pigRenderer;
        float mudTint, hideFade, splashTimer;
        float tint;
        /// <summary>The dark wash that lifts as she arrives in a new place; seconds since it began (-1: none).</summary>
        SpriteRenderer veil;
        CaptureView captureView;
        float veilTime = -1f;
        public const float VeilSeconds = 1.1f;
        Screens screens;
        Canvas canvas;
        ScreenLayout layout;
        bool lifeOver;
        /// <summary>A screen for fingers: a phone, or one that has been touched.</summary>
        bool touched;
        QuestViews questViews;
        QuestGameViews questGameViews;
        CrateSowViews crateSows;
        FreedomMoment moment;
        Sprite golden, goldenGlow;
        /// <summary>The light outline behind her, one per picture of her, made once.</summary>
        SpriteRenderer rim;
        readonly Dictionary<Sprite, Sprite> rims = new();
        static readonly Color RimColor = new Color(1f, 0.97f, 0.88f, 0.92f);
        Sprite apple, carrot, berry, mushroom, corn, foodShadow;
        SpriteRenderer pigShadowRenderer;

        public HerdSim Sim => sim;

        /// <summary>Converts field pixels (y down) to Unity world space (y up, field centred).</summary>
        public static Vector3 ToWorld(Vector2 field, float fieldSize) =>
            new Vector3(field.x - fieldSize / 2f, fieldSize / 2f - field.y, 0f) / PixelsPerUnit;

        void Awake()
        {
            if (config == null) config = ScriptableObject.CreateInstance<GameConfig>();
            if (questBook == null) questBook = ScriptableObject.CreateInstance<QuestBook>();
            questBook.ApplyDefaultBreeds();
            questBook.ApplyDefaultLines();
            PigCoats.Use(questBook);
            view = Camera.main;
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = UiKit.Paper;

            float ppu = PixelsPerUnit, r = config.playerRadius;
            // The drawn food where there is a picture, else the painted one.
            float fr = config.foodRadius;
            apple = FoodArt.Drawn("apple", fr, ppu) ?? PlaceholderArt.Apple(fr, ppu);
            carrot = FoodArt.Drawn("carrot", fr, ppu) ?? PlaceholderArt.Carrot(fr, ppu);
            berry = FoodArt.Drawn("berries", fr, ppu) ?? PlaceholderArt.Berries(fr, ppu);
            mushroom = FoodArt.Drawn("mushroom", fr, ppu) ?? PlaceholderArt.Mushroom(fr, ppu);
            corn = FoodArt.Drawn("corn", fr, ppu) ?? ForestArt.Corn(fr, ppu);
            foodShadow = PlaceholderArt.Shadow(config.foodRadius * 0.8f, 3f, ppu);

            // Grass at the bottom, winter grass over it, then a place's own floor and walls (TerrainViews).
            // The Farm's drawn grass (TerrainViews) lies between the two, so winter still snows over it; its drawn
            // trees and fence stand on top, so the snowy field leaves out its painted ones.
            var field = Make("Field", PlaceholderArt.Field(config.fieldSize, ppu), -5, transform);
            bool drawnTrees = Resources.Load<Texture2D>("Places/farm-tree") != null, drawnFence = Resources.Load<Texture2D>("Places/farm-fence") != null;
            var snowField = Make("Winter Field", PlaceArt.WinterFloor(config.fieldSize, ppu) ?? PlaceholderArt.Field(config.fieldSize, ppu, winter: true, trees: !drawnTrees, fence: !drawnFence), -3, transform);
            snowField.position = ToWorld(Vector2.zero, config.fieldSize);
            snowField.GetComponent<SpriteRenderer>().color = Color.clear;
            field.position = ToWorld(Vector2.zero, config.fieldSize);
            terrainViews = new GameObject("Terrain").AddComponent<TerrainViews>();
            terrainViews.transform.SetParent(transform, false);
            terrainViews.Init(config);
            roadOutView = new GameObject("Road Out").AddComponent<RoadOutView>();
            roadOutView.transform.SetParent(transform, false);
            roadOutView.Init(config.fieldSize);
            darkView = new GameObject("Darkness").AddComponent<DarkView>();
            darkView.transform.SetParent(transform, false);
            darkView.Init(config);
            // A firmer shadow than the others', so she sits clearly on the ground.
            pigShadow = Make("Pig Shadow", PlaceholderArt.Shadow(r * 0.95f, 4.5f, ppu, 0.28f), 29, transform);
            pigShadowRenderer = pigShadow.GetComponent<SpriteRenderer>();
            pinkPig = PlaceholderArt.Pig(r, ppu);
            moods = LoadMoods(r + 2f);
            capeFrames = LoadCapeFrames(r + 2f);
            walkFrames = LoadWalking(moods, r + 2f);
            capeSteps = LoadCapeSteps(capeFrames, r + 2f);
            pig = Make("Pig", pinkPig, 30, transform);
            aura = Make("Super Aura", SuperArt.Aura(ppu), 28, transform);
            cape = Make("Cape", SuperArt.Cape(r, ppu), 29, transform);
            aura.gameObject.SetActive(false);
            cape.gameObject.SetActive(false);
            friendViews = new GameObject("Friends").AddComponent<FriendViews>();
            friendViews.transform.SetParent(transform, false);
            friendViews.Init(config.fieldSize, r);
            friendViews.Sparkle += at => effects?.Burst(at, FriendViews.Gold, 1, Shape.Sparkle);
            pigRenderer = pig.GetComponent<SpriteRenderer>();
            rim = Make("Rim", null, 29, pig).GetComponent<SpriteRenderer>();
            foreach (var set in new[] { moods, capeFrames })
                if (set != null) foreach (var picture in set) RimFor(picture);
            if (walkFrames != null) foreach (var frames in walkFrames) if (frames != null) foreach (var picture in frames) RimFor(picture);
            effects = new GameObject("Effects").AddComponent<Effects>();
            effects.transform.SetParent(transform, false);
            effects.Init(config.fieldSize);
            hunterViews = new GameObject("Hunters").AddComponent<HunterViews>();
            hunterViews.transform.SetParent(transform, false);
            hunterViews.Init(config.fieldSize);
            forestViews = new GameObject("Forest").AddComponent<ForestViews>();
            forestViews.transform.SetParent(transform, false);
            forestViews.Init(config);
            difficulty = LoadDifficulty(config.difficulty);
            golden = FoodArt.Drawn("golden", config.foodRadius, ppu);
            if (golden != null) goldenGlow = FoodArt.Glow(config.foodRadius, ppu);
            else golden = PlaceholderArt.Golden(config.foodRadius, ppu);
            // Things on the ground that may reach past the field (a visitor's circle, the spotlight) are cut to it.
            var square = Texture2D.whiteTexture;
            var mask = new GameObject("Field Mask").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.transform.localScale = Vector3.one * (config.fieldSize / ppu);
            mask.sprite = Sprite.Create(square, new Rect(0, 0, square.width, square.height), new Vector2(0.5f, 0.5f), square.width);
            questViews = new GameObject("Quests").AddComponent<QuestViews>();
            questViews.transform.SetParent(transform, false);
            questViews.Init(config.fieldSize, config);
            questGameViews = new GameObject("Quest Games").AddComponent<QuestGameViews>();
            questGameViews.transform.SetParent(transform, false);
            questGameViews.Init(config.fieldSize);
            crateSows = new GameObject("Crated Sows").AddComponent<CrateSowViews>();
            crateSows.transform.SetParent(transform, false);
            crateSows.Init(config.fieldSize);
            crateView = new GameObject("Crate").AddComponent<CrateView>();
            crateView.transform.SetParent(transform, false);
            crateView.Init(config.fieldSize);
            getawayView = new GameObject("Getaway View").AddComponent<GetawayView>();
            getawayView.transform.SetParent(transform, false);
            getawayView.Init(config.fieldSize);
            shopViews = new GameObject("Shops").AddComponent<ShopViews>();
            shopViews.transform.SetParent(transform, false);
            shopViews.Init(config.fieldSize);
            roomView = new GameObject("Green Room View").AddComponent<GreenRoomView>();
            roomView.transform.SetParent(transform, false);
            roomView.Init(config.fieldSize, type => type == FoodType.Apple ? apple : type == FoodType.Carrot ? carrot : type == FoodType.Berry ? berry : type == FoodType.Mushroom ? mushroom : corn);

            voice = new GameObject("Pig Voice").AddComponent<PigVoice>();
            voice.transform.SetParent(transform, false);
            progress = ProgressStore.Load();
            BuildInterface();
            moment = new GameObject("Freedom Moment").AddComponent<FreedomMoment>();
            moment.transform.SetParent(transform, false);
            moment.Init(config, hud, transform);
            moment.PartStarted += OnMomentPart;
            moment.Ended += () =>
            {
                sim.Calm(config.momentCalmSeconds);
                // The last pig of all: the ending follows once her card is closed.
                if (progress.freedPigs.Count >= questBook.quests.Count) ShowTrueEnd();
            };

            skyLight = new GameObject("Sky Light").AddComponent<SkyLight>();
            skyLight.transform.SetParent(transform, false);
            skyLight.Init(config);
            seasonView = new GameObject("Seasons").AddComponent<SeasonView>();
            seasonView.transform.SetParent(transform, false);
            seasonView.Init(config.fieldSize, snowField.GetComponent<SpriteRenderer>());
            captureView = new GameObject("Carried Off").AddComponent<CaptureView>();
            captureView.transform.SetParent(transform, false);
            captureView.Init(config.fieldSize);
            captureView.PickedUp += at => effects.Burst(at, Painter.Hex("#E8D8B0"), 8, Shape.Puff);
            captureView.DoorsShut += at =>
            {
                voice.Thud();
                effects.Rattle();
                effects.Burst(at, Painter.Hex("#E8D8B0"), 8, Shape.Puff);
            };
            crateView.Landed += at =>
            {
                voice.Clang();
                effects.Rattle();
                foreach (float side in new[] { -40f, 40f }) effects.Burst(at + new Vector2(side, 14f), Painter.Hex("#E8D8B0"), 5, Shape.Puff);
            };
            veil = MakeOverlay("Arrival Veil", 46);
            tint = 0f;

            StartLife();
            // The game opens on its title; the life behind it waits. (The first tap also lets a browser play sound.)
            freshLife = paused = true;
            screens.ShowTitle();
        }

        const string DifficultyKey = "hh_difficulty", HowToKey = "hh_howto_seen";
        /// <summary>The life behind the title has not been played yet, so Play begins it from its first moment.</summary>
        bool freshLife;

        public static Difficulty LoadDifficulty(Difficulty usual, string key = DifficultyKey) =>
            (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(key, (int)usual), 0, System.Enum.GetValues(typeof(Difficulty)).Length - 1);

        /// <summary>Play, Continue or Resume. A new player is shown How to Play first, once.</summary>
        void Play()
        {
            if (freshLife && progress.livesLived == 0 && PlayerPrefs.GetInt(HowToKey, 0) == 0)
            {
                PlayerPrefs.SetInt(HowToKey, 1);
                PlayerPrefs.Save();
                screens.ShowHowToPlay(Play, "Let's go!");
                return;
            }
            if (freshLife)
            {
                // Someone who has got further than the Farm picks where to go on from.
                if (FreshStart.Reached(config, questBook.quests, progress).Count > 1) screens.ShowWhereTo(screens.ShowTitle);
                else StartLife();
                return;
            }
            paused = false;
            screens.Hide();
        }

        void ClearFoodViews()
        {
            foreach (var views in foodViews.Values) Destroy(views.root);
            foodViews.Clear();
        }

        /// <summary>How dark the arrival veil is, so many seconds after she arrives: dark at once, then it lifts.</summary>
        public static float VeilAlpha(float seconds) =>
            seconds < 0f || seconds >= VeilSeconds ? 0f : 0.85f * (1f - Mathf.SmoothStep(0f, 1f, seconds / VeilSeconds));

        /// <summary>A new life from a place on the road she has reached before.</summary>
        void StartLifeAt(int place)
        {
            progress.startPlace = place;
            StartLife();
        }

        /// <summary>The last life's first season and greeter, so the next one has others.</summary>
        int lastSeason = -1, lastGreeter = -1;

        public void StartLife()
        {
            LeaveSanctuary();
            ClearFoodViews();
            moment.Stop();
            crateSows.Holding = null;
            veilTime = -1f;
            paused = lifeOver = freshLife = false;
            hop = 0f;
            screens.Hide();
            hud.ClearPopups();
            pigRenderer.sprite = moods != null ? moods[(int)Mood.Calm] : pinkPig;
            pigRenderer.flipX = false;
            mudTint = hideFade = superFade = 0f;
            morph = 2f;
            pleased = oinking = 0f;
            walking = facingRight = false;
            friendViews.Clear();
            darkView.Snap();
            skyLight.Snap();

            voice.Stop();
            effects.Clear();
            hunterViews.Clear();
            captureView.Clear();
            forestViews.Clear();
            questViews.Clear();
            questGameViews.Clear();
            crateSows.Clear();
            sim = new HerdSim(config, book: questBook, progress: progress) { Difficulty = difficulty };
            cratePaint = config.CaptivePlace < 0 ? null : PigCoats.PaintCrates(config.Place(config.CaptivePlace),
                questBook.quests.FindAll(q => q.captive && !progress.completedQuests.Contains(q.id)));
            bool newborn = FreshenStart();
            sim.PigFreed += pig =>
            {
                var quest = questBook.quests.Find(q => q.pigName == pig.name);
                string gift = quest != null && quest.perk != PerkKind.None ? "From your next life: " + PerkTotals.Describe(quest) : "";
                ProgressStore.Save(progress);
                if (quest != null && sim.Getaway == null && sim.Visitor != null)
                {
                    // The Freedom Moment: the world stands still while it plays.
                    var crate = sim.CrateOf(quest);
                    var friends = progress.freedPigs.ConvertAll(p => p.name);
                    friends.Remove(pig.name);
                    friends.Reverse();
                    crateSows.Holding = crate != null ? quest : null;
                    moment.KnowsShed = progress.KnowsShed;
                    moment.Begin(pig, quest, sim.Visitor.position, crate != null ? crate.gate : sim.Visitor.position,
                        progress.freedPigs.Count, questBook.quests.Count, friends, gift);
                }
                else
                {
                    // On the road there is no stopping: a card at the side.
                    hud.ShowFreed(pig, gift);
                    voice.Play(Call.Reunion);
                    if (progress.freedPigs.Count >= questBook.quests.Count) Invoke(nameof(ShowTrueEnd), 3.5f);
                }
            };
            sim.QuestCompleted += visitor =>
            {
                pleased = 1.5f;
                voice.Play(Call.Joy);
                effects.Burst(visitor.position, Painter.Hex("#34D399"), 20);
                effects.Burst(visitor.position, Painter.Hex("#FFD166"), 12, Shape.Sparkle);
            };
            sim.QuestStep += (at, count) =>
            {
                pleased = 0.8f;
                if (sim.Playing) voice.Play(Call.Joy);
                effects.Burst(at, Color.white, 12, Shape.Sparkle);   // a camera's flash, or the papers in safe hands
                effects.Burst(at, Painter.Hex("#FFD166"), 8);
            };
            sim.OrbCollected += orb => effects.Burst(orb.position,
                Painter.Hex(orb.step == 1 ? "#FFD166" : orb.step == 2 ? "#34D399" : "#A78BFA"), 8, Shape.Sparkle);
            sim.Struck += (damage, angle) =>
            {
                voice.Play(Call.Hit);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#EF4444"), 14);
                effects.Burst(sim.PlayerPosition, Color.white, 6);
                effects.Slash(sim.PlayerPosition, angle);
                effects.Hit();
            };
            sim.Shot += (hunter, damage) =>
            {
                voice.Play(Call.Hit);
                effects.Hit();
                effects.Burst(hunter.position + new Vector2(hunter.facing.x < -0.2f ? -24f : 24f, -20f), Painter.Hex("#EDEDED"), 6, Shape.Puff);   // smoke
                effects.Burst(sim.PlayerPosition, Painter.Hex("#4E9B44"), 14);   // leaves and bark fly: no blood
                effects.Burst(sim.PlayerPosition, Painter.Hex("#A8612A"), 8);
            };
            sim.Startled += hunter => effects.Burst(hunter.position - new Vector2(0f, 12f), Painter.Hex("#FFD166"), 6, hunter.onFoot ? Shape.Puff : Shape.Sparkle);
            sim.ClimbedDown += hunter => effects.Burst(hunter.position, Painter.Hex("#E8D8B0"), 6, Shape.Puff);
            sim.BabyGrabbed += () =>
            {
                voice.Play(Call.Taken);
                var above = sim.PlayerPosition - new Vector2(0, 10);
                effects.Burst(above, Painter.Hex("#F472B6"), 20);
                effects.Burst(above, Color.white, 8);
                effects.BabyTaken();
            };
            sim.CrateBroken += () =>
            {
                voice.Play(Call.Joy);
                effects.Wave(sim.PlayerPosition);
                effects.Rattle();
                effects.Burst(sim.PlayerPosition, Painter.Hex("#C3CDD3"), 14);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#E8E2D6"), 6, Shape.Puff);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#F4A340"), 12);
            };
            sim.BabyLost += () =>
            {
                hunterViews.Lose();
                effects.Burst(sim.PlayerPosition, Painter.Hex("#9A9AA2"), 16);   // grey: nothing that reads as blood
            };
            sim.Blasted += () =>
            {
                oinking = 0.6f;
                if (sim.Getaway != null) { getawayView.Oink(); return; }
                effects.Wave(sim.PlayerPosition, sim.IsSuper);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FFD166"), 16, Shape.Sparkle);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FFFFFF", 0.8f), 12);
            };
            sim.ScaredOff += hunter =>
            {
                bool farmer = hunter is Farmer;
                effects.Burst(hunter.position, Painter.Hex(farmer ? "#FFD166" : "#B0BEC5"), 6, farmer ? Shape.Sparkle : Shape.Puff);
                effects.Burst(hunter.position, Painter.Hex(farmer ? "#86EFAC" : "#FFD166"), 5);
            };
            // Her coat, standing and walking, is painted a little each frame while her visitor is here.
            sim.VisitorArrived += v =>
            {
                if (!progress.freedPigs.Exists(p => p.name == v.quest.pigName)) StartCoroutine(PigCoats.PaintAhead(v.quest.pigName));
            };
            sim.FriendArrived += friend =>
            {
                effects.Burst(friend.position, friend.color, 8, Shape.Heart);
                effects.Burst(friend.position, Color.white, 8);
            };
            sim.FriendMet += friend =>
            {
                friendViews.Join(friend);
                voice.Play(Call.Joy);
                morph = 0f;
                pleased = 2f;
                effects.Glow();
                effects.Wave(sim.PlayerPosition, true);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FFD166"), 18, Shape.Sparkle);
                effects.Burst(sim.PlayerPosition, friend.color, 10, Shape.Heart);
                effects.Burst(sim.PlayerPosition, Color.white, 10);
            };
            sim.SuperEnded += () => effects.Burst(sim.PlayerPosition, Painter.Hex("#FFD166"), 8, Shape.Sparkle);
            sim.HayAppeared += () => effects.Burst(sim.Hay.position, Painter.Hex("#E7BE55"), 14);
            sim.HayGone += () => effects.Burst(sim.PlayerPosition, Painter.Hex("#E7BE55"), 4);
            sim.FoodEaten += food => voice.Play(Call.Eat);
            sim.FoodEaten += food => pleased = 0.8f;
            sim.FoodEaten += food =>
                effects.Burst(food.position, Painter.Hex(FoodColour(food.type)), 5);
            sim.FoodSpawned += AddFoodView;
            sim.FoodEaten += RemoveFoodView;
            sim.Message += hud.Say;
            sim.Popped += hud.Show;
            sim.FoodCleared += ClearFoodViews;
            sim.GetawayStarted += getaway =>
            {
                veilTime = 0f;
                if (getaway.Filmer != null) StartCoroutine(PigCoats.PaintAhead(getaway.Filmer.pigName));
                getaway.Caught += damage =>
                {
                    voice.Play(Call.Hit);
                    effects.Hit();
                };
                getaway.BalePushed += filmed => effects.Rattle();
                getaway.BaleHit += () => voice.Play(Call.Joy);
            };
            sim.PlaceChanged += place =>
            {
                hud.ShowPlace(Journey.Arrival(config, sim.PlaceIndex, sim.PigsToGo, sim.CameBack, sim.SneakedIn));
                if (!place.captive) ProgressStore.Save(progress);   // how far she got is kept, even if the page is closed
                veilTime = 0f;
                // Carried in, she wakes in the dark, and the light comes up on her crate.
                if (place.captive && !sim.SneakedIn) { veilTime = -1f; captureView.Wake(); }
                lastPosition = sim.PlayerPosition;   // she was moved: no waddle across the field
            };
            sim.BarnOpened += () =>
            {
                voice.Play(Call.Calm);   // the pigs inside
                effects.Burst(sim.Place.barnDoor, Painter.Hex("#FFD166"), 10, Shape.Sparkle);
            };
            sim.RoadOpened += () =>
            {
                if (sim.Place.getaway) voice.Honk();
                else voice.Play(Call.Joy);
                effects.Burst(sim.RoadOut, Painter.Hex("#FFD166"), 14, Shape.Sparkle);
            };
            sim.AskedToLeave += () =>
            {
                paused = true;
                if (sim.Place.getaway) voice.Honk();
                screens.ShowHopIn(sim.RoadLeadsTo, sim.Place.getaway, sim.RoadOut.y > config.fieldSize / 2f, sim.StillWaitingHere,
                    () => { sim.Leave(); Play(); }, () => { sim.Stay(); Play(); });
            };
            sim.RunningOut += shop => voice.Bell(bright: false, soft: true);
            sim.SoldOut += shop => voice.Bell(bright: false);
            sim.ButcherSteppedOut += shop => effects.Burst(shop.Door, Painter.Hex("#E8D8B0"), 6, Shape.Puff);
            sim.Delivered += shop => effects.Burst(shop.Counter - new Vector2(0f, 24f), Painter.Hex("#E8D8B0"), 6, Shape.Puff);
            sim.DoorOpenedForHer += shop =>
            {
                voice.Bell(bright: true);
                effects.Burst(shop.Door, Painter.Hex("#FFD166"), 12, Shape.Sparkle);
            };
            sim.MindChanged += person => effects.Burst(person.position - new Vector2(0f, 26f), Painter.Hex("#F472B6"), 7, Shape.Heart);
            sim.TurnedGreen += (shop, was) =>
            {
                voice.Bell(bright: true);
                hud.ShowPlace($"The {shop.settings.name}, its butcher sells plants now!");
                var front = new Vector2(shop.corner.x + shop.width / 2f, shop.front - 34f);
                effects.Burst(front, Painter.Hex("#7ACB3C"), 22, Shape.Sparkle);
                effects.Burst(front, Painter.Hex("#F472B6"), 8, Shape.Heart);
            };
            sim.Smiled += person => effects.Burst(person.position - new Vector2(0f, 24f), Painter.Hex("#F472B6"), 3, Shape.Heart);
            sim.RoomEntered += shop =>
            {
                lastPosition = sim.PlayerPosition;   // she was moved: no waddle across the field
                hud.ShowPlace($"The {shop.settings.name}, eat all she can!");
                voice.Play(Call.Joy);
                pleased = 2f;
            };
            sim.AteInRoom += at =>
            {
                voice.Play(Call.Eat);
                pleased = 1f;
            };
            sim.RoomLeft += () =>
            {
                lastPosition = sim.PlayerPosition;
                veilTime = VeilSeconds * 0.4f;
            };
            sim.SlippedIn += () => effects.Burst(sim.PlayerPosition, Painter.Hex("#E8D8B0"), 8, Shape.Puff);
            sim.BreakOutStarted += () =>
            {
                if (sim.Door is Vector2 door) effects.Burst(door, Painter.Hex("#FFD166"), 10, Shape.Sparkle);
            };
            sim.DoorBroken += (door, byOink) =>
            {
                effects.Rattle();
                terrainViews.BurstDoor(sim.WayOut);
                door = sim.WayOut ?? door;   // she comes out of the barn on the Farm
                effects.Burst(door, Painter.Hex("#B23A2E"), 26);   // splinters of the red door
                effects.Burst(door, Painter.Hex("#F4EBDD"), 8, Shape.Puff);
                effects.Burst(door, Painter.Hex("#FFD166"), 20);
            };
            sim.Start();
            lastPosition = sim.PlayerPosition;
            int friends = progress.freedPigs.Count;
            // The very first life opens with something to do, not with the whole road.
            if (newborn) hud.Say("A sunny morning on the Farm. Eat an apple!", 4f);
            if (sim.Getaway == null)
            {
                hud.Say(Journey.Beginning(config, sim.PlaceIndex, sim.PigsToGo), 4f);
                if (sim.Season != Season.Spring) hud.Say(HerdSim.Welcome(sim.Season), 3.5f);
            }
            var gifts = GiftsFromLastLife();
            foreach (var gift in gifts) hud.Say(gift, 3.5f);
            if (gifts.Count == 0 && !newborn && friends == 0) hud.Say("Help every visitor she meets.", 3.5f);
            Sync();
        }

        /// <summary>
        /// No two lives open the same way: where the last one got to (or where she picked), another season, and another
        /// friend to greet her. The very first is spring on the Farm. Returns whether it is that one.
        /// </summary>
        bool FreshenStart()
        {
            sim.StartPlace = FreshStart.Usual(config, questBook.quests, progress);
            var freed = questBook.quests.FindAll(q => progress.freedPigs.Exists(p => p.name == q.pigName));
            bool newborn = progress.livesLived == 0 && freed.Count == 0 && progress.furthestPlace <= config.PlaceIndexAt(0f);
            lastSeason = newborn ? 0 : FreshStart.Other(4, lastSeason, Random.value);
            sim.BeginIn((Season)lastSeason);
            seasonView.Snap((Season)lastSeason);
            if (freed.Count > 0)
            {
                lastGreeter = FreshStart.Other(freed.Count, lastGreeter, Random.value);
                sim.Greeter = freed[lastGreeter];
            }
            return newborn;
        }

        /// <summary>The gifts of the pigs freed in the life just ended, named, so what she did links to what she gets.</summary>
        List<string> GiftsFromLastLife()
        {
            var parts = new List<string>();
            foreach (var pig in progress.freedPigs)
            {
                if (pig.life != progress.livesLived) continue;
                var quest = questBook.quests.Find(q => q.pigName == pig.name);
                if (quest != null && quest.perk != PerkKind.None) parts.Add($"<color=#2F7D32>{pig.name}'s gift: {PerkTotals.Describe(quest)}</color>");
            }
            return parts;
        }

        /// <summary>Each part of a Freedom Moment brings its own sparkle and sound.</summary>
        void OnMomentPart(FreedomMoment.Part part)
        {
            if (part == FreedomMoment.Part.Deed)
            {
                // The visitor's deed flashes out from them.
                effects.Wave(moment.VisitorAt, true);
                effects.Burst(moment.VisitorAt, Painter.Hex("#FFD166"), 14, Shape.Sparkle);
            }
            else if (part == FreedomMoment.Part.Release)
            {
                // Her gate swings open and she steps out.
                crateSows.Holding = null;
                voice.Play(Call.Reunion);
                effects.Burst(moment.FreedAt, moment.Quest.cardColor, 10, Shape.Heart);
                effects.Burst(moment.FreedAt, Painter.Hex("#FFD166"), 14, Shape.Sparkle);
                effects.Burst(moment.FreedAt, Color.white, 8);
            }
            else if (part == FreedomMoment.Part.Meaning) voice.Play(Call.Joy);
        }

        static string FoodColour(FoodType type) =>
            type == FoodType.Golden ? "#FFD166" : type == FoodType.Apple ? "#D92B1E" : type == FoodType.Berry ? "#5B3FA8"
            : type == FoodType.Mushroom ? "#C8553D" : type == FoodType.Corn ? "#F2C230" : "#F4821F";

        /// <summary>Paints the freed pigs one by one behind the title, so none has to be painted in the middle of play.</summary>
        System.Collections.IEnumerator Start()
        {
            foreach (var name in progress.freedPigs.ConvertAll(p => p.name))
            {
                yield return null;
                yield return null;
                PigCoats.Painted(name);
            }
        }

        System.Collections.IEnumerator cratePaint;

        /// <summary>
        /// The pigs who wait in the Shed get their coats while she is still outside: a few thousandths of a second each
        /// frame, more when nothing moves or she is on her way in.
        /// </summary>
        void PaintCrates()
        {
            if (cratePaint == null) return;
            bool hurry = paused || screens.InMenu || sim.Captor != null || sim.Place.captive;
            float till = Time.realtimeSinceStartup + (hurry ? 0.009f : 0.003f);
            while (Time.realtimeSinceStartup < till)
                if (!cratePaint.MoveNext()) { cratePaint = null; return; }
        }

        void Update()
        {
            PaintCrates();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (setsOut) return;
            if (InSanctuary) { TickSanctuary(dt); return; }
            var keys = Keyboard.current;
            if (screens.InMenu)
            {
                // The world waits behind a menu. Escape or P goes back a page; Enter plays from the title.
                if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame)) screens.Back();
                else if (keys != null && screens.OnTitle && keys.enterKey.wasPressedThisFrame) Play();
            }
            else if (moment.Active)
            {
                // The world stands still; only a newly freed pig steps out. A tap, click or Space goes on to
                // her rescue, which stays until its Hooray! button or Escape closes it.
                var pointer = Pointer.current;
                bool skip = (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
                    || (pointer != null && pointer.press.wasPressedThisFrame);
                moment.Tick(dt, skip);
                if (moment.Current >= FreedomMoment.Part.Release) sim.Celebrate(dt);
                if (keys != null && keys.escapeKey.wasPressedThisFrame) moment.Close();
                effects.Tick(dt);
            }
            else if (sim.Phase == Phase.Playing)
            {
                if (keys != null && (keys.pKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) OpenPause();
                if (!paused)
                {
                    if (keys != null && keys.spaceKey.wasPressedThisFrame) sim.Blast();
                    // A new tap (after the first moment) or Space goes straight to the barn doors.
                    if (sim.Captor != null && (keys != null && keys.spaceKey.wasPressedThisFrame
                        || Pointer.current != null && Pointer.current.press.wasPressedThisFrame)) sim.HurryCaught();
                    sim.Step(dt, ReadDirection());
                    effects.Tick(dt);
                }
            }
            else
            {
                effects.Tick(dt);
                if (keys != null && keys.rKey.wasPressedThisFrame) StartLife();
            }
            Sync();
            hunterViews.Sync(sim);
            forestViews.Sync(sim);
            crateView.Sync(sim, paused ? 0f : dt);
            captureView.Sync(sim, paused ? 0f : dt);
            terrainViews.Sync(sim, paused ? 0f : dt);
            roadOutView.Sync(sim, paused ? 0f : dt);
            crateSows.Sync(sim);
            darkView.Sync(sim);
            friendViews.Sync(sim, paused ? 0f : dt, config.friendMeetRadius);
            seasonView.Sync(sim, paused ? 0f : dt);
            terrainViews.SetSnow(seasonView.Snow);
            shopViews.Snow = seasonView.Snow;
            voice.Tick(sim, paused ? 0f : dt);
            questViews.Sync(sim);
            questGameViews.Sync(sim);
            getawayView.Sync(sim, paused ? 0f : dt);
            shopViews.Sync(sim, paused ? 0f : dt);
            roomView.Sync(sim, paused ? 0f : dt);
            if (sim.Phase != Phase.Playing && !lifeOver) EndOfLife();
            hud.Hush = moment.Active;
            hud.Quiet = paused || screens.InMenu;
            hud.Dark = captureView.IsDark;
            hud.Refresh(sim, questBook.quests.Count - progress.freedPigs.Count, config.fieldSize,
                sim.Getaway != null ? getawayView.SowAt(sim.Getaway) : sim.PlayerPosition,
                paused || screens.InMenu ? 0f : dt);
        }

        void BuildInterface()
        {
            if (EventSystem.current == null)
            {
                var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                // Space is the Oink Blast; it must not also "press" the last button clicked.
                events.GetComponent<EventSystem>().sendNavigationEvents = false;
            }
            var root = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            hud = UiKit.Node("HUD", root.transform, 0, 0, 0, 0).gameObject.AddComponent<Hud>();
            hud.Init(() => { if (!paused && !moment.Active && !screens.Open) sim.Blast(); }, OpenPause);
            hud.MouseDead = config.touchDeadZone / config.fieldSize;
            screens = UiKit.Node("Screens", root.transform, 0, 0, 0, 0).gameObject.AddComponent<Screens>();
            screens.Init(StartLife, NewJourney);
            screens.SetMenu(new MenuActions
            {
                play = Play,
                startAt = StartLifeAt,
                starts = () => FreshStart.Choices(config, questBook.quests, progress),
                road = () => FreshStart.Road(config, questBook.quests, progress),
                // An older save got there by living to the full age.
                sanctuary = () => progress.reachedSanctuary || progress.bestAge >= config.lifespanYears,
                visit = EnterSanctuary,
                toTitle = screens.ShowTitle,
                newJourney = NewJourney,
                sound = () => voice.Mode,
                setSound = mode => voice.SetMode(mode),
                difficulty = () => difficulty,
                setDifficulty = level =>
                {
                    difficulty = sim.Difficulty = level;
                    PlayerPrefs.SetInt(DifficultyKey, (int)level);
                    PlayerPrefs.Save();
                },
                progress = () => progress,
                quests = () => questBook.quests,
                // On a computer they stand beside the field all the time.
                counts = () => layout.thumbs ? hud.Counts(sim, questBook.quests.Count - progress.freedPigs.Count) : null,
            });
        }

        void OpenPause()
        {
            if (sim.Phase != Phase.Playing || moment.Active || screens.Open) return;
            paused = true;
            float sowX = sim.Getaway != null ? getawayView.SowAt(sim.Getaway).x : sim.PlayerPosition.x;
            screens.ShowPause(onLeft: sowX > config.fieldSize / 2f);
        }

        /// <summary>
        /// The player left for another app or a call: the game waits on its pause menu and what was reached is kept.
        /// The web page calls it by name (WebGLTemplates/HappyHerd/index.html); a phone app through OnApplicationPause.
        /// </summary>
        public void StepAway()
        {
            if (sim == null || progress == null) return;
            if (InSanctuary) OpenSanctuaryMenu();
            else OpenPause();
            ProgressStore.Save(progress);
        }

        void OnApplicationPause(bool away)
        {
            if (away && !Application.isEditor) StepAway();
        }

        void EndOfLife()
        {
            lifeOver = true;
            moment.Stop();
            ProgressStore.Save(progress);
            if (sim.Phase == Phase.Nirvana) EnterSanctuary();   // a place to live in, not a screen
            else screens.ShowLifeEnded(sim, config, questBook.quests, OpenJournal);
        }

        void OpenJournal() => screens.ShowJournal(progress, questBook.quests);

        void ShowTrueEnd() => screens.ShowTrueEnd(EnterSanctuary);

        void NewJourney()
        {
            CancelInvoke(nameof(ShowTrueEnd));
            ProgressStore.Clear();
            progress = new Progress();
            StartLife();
        }

        SpriteRenderer MakeOverlay(string name, int order)
        {
            var texture = Texture2D.whiteTexture;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);
            var overlay = Make(name, sprite, order, transform);
            overlay.localScale = Vector3.one * (config.fieldSize / PixelsPerUnit);
            var renderer = overlay.GetComponent<SpriteRenderer>();
            renderer.color = Color.clear;
            return renderer;
        }

        /// <summary>Keyboard (WASD/arrows) plus the stick or a drag on the field, y down like the web game.</summary>
        Vector2 ReadDirection() => KeysDirection() + hud.Steering.Direction;

        static Vector2 KeysDirection()
        {
            var direction = Vector2.zero;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) direction.x -= 1;
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) direction.x += 1;
                if (keys.upArrowKey.isPressed || keys.wKey.isPressed) direction.y -= 1;
                if (keys.downArrowKey.isPressed || keys.sKey.isPressed) direction.y += 1;
            }

            return direction;
        }

        void Sync()
        {
            // Fit the field into the space the panels leave.
            touched |= Application.isMobilePlatform || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
            layout = ScreenLayout.For(Screen.width, Screen.height, touched);
            canvas.scaleFactor = layout.scale;
            hud.Apply(layout);
            screens.Apply(layout);
            float half = config.fieldSize / 2f / PixelsPerUnit;
            float fieldPixels = layout.field.width * layout.scale;
            view.orthographicSize = half * Screen.height / fieldPixels;
            float unitsPerPixel = half * 2f / fieldPixels;
            var offset = layout.field.center - layout.size / 2f;   // interface units, y down
            var centre = new Vector3(-offset.x, offset.y, 0f) * (layout.scale * unitsPerPixel);
            view.transform.position = centre + new Vector3(0f, 0f, -10f) + effects.Shake;

            // Hop and squash while walking; settle when still.
            if (!paused)
            {
                walking = sim.Phase == Phase.Playing && (sim.PlayerPosition - lastPosition).sqrMagnitude > 0.01f;
                // Not for the little sideways drift of a thumb that pushes up or down.
                if (walking && Mathf.Abs(sim.PlayerPosition.x - lastPosition.x) > Mathf.Max(0.05f, 0.2f * (sim.PlayerPosition - lastPosition).magnitude))
                {
                    bool right = sim.PlayerPosition.x > lastPosition.x;
                    if (right != facingRight) sinceTurn = 0f;
                    facingRight = right;
                }
                // Her steps follow the ground she covers, so her feet don't slide (slower in mud, quicker when fast).
                float moved = (sim.PlayerPosition - lastPosition).magnitude;
                lastPosition = sim.PlayerPosition;
                hop = walking ? hop + moved * Mathf.PI / Mathf.Max(1f, config.sowStepLength) : 0f;
                sinceTurn += Time.deltaTime;
                // She stays upright and leans a little into her walk, easing in and out.
                lean = Mathf.MoveTowards(lean, walking ? (facingRight ? -WalkLean : WalkLean) : 0f, Time.deltaTime * 30f);
            }
            // A body, not a card: a small rise and landing squash with each step, a breath when still.
            var pose = CharacterArt.Gait(hop, Time.time);
            float bounce = pose.lift / 3f;
            pig.localScale = new Vector3(pose.scaleX * CharacterArt.Turn(sinceTurn), pose.scaleY, 1f);
            if (sim.CrateStage != CrateStage.None)
            {
                hop = 0f;
                pig.localScale = new Vector3(1.12f, 0.88f, 1f);   // lying down in the crate
                bounce = 0f;
            }
            pig.position = ToWorld(sim.PlayerPosition - new Vector2(0, bounce * 3f), config.fieldSize);

            // The light of the hour: dusk over the last 28% of each day, as in the web game; longer and darker nights in
            // the Forest. It is cold and grey while the world runs slow.
            tint = Mathf.MoveTowards(tint, sim.CrateStage == CrateStage.Nursing ? (sim.Place.captive ? 0.45f : 1f) : 0f, Time.deltaTime * 2f);
            skyLight.Sync(sim, tint, paused ? 0f : Time.deltaTime);
            if (sim.CaughtLeft > 0f && sim.Captor == null) veil.color = new Color(0.16f, 0.1f, 0.07f, 0.85f * Mathf.SmoothStep(0f, 1f, sim.CaughtShare));   // she slips into the barn
            else if (veilTime >= 0f)
            {
                veil.color = new Color(0.16f, 0.1f, 0.07f, VeilAlpha(veilTime));
                veilTime = veilTime + Time.deltaTime >= VeilSeconds ? -1f : veilTime + Time.deltaTime;
            }
            else veil.color = Color.clear;
            // In the green shop she stands in its room, which lies over the whole field.
            pigRenderer.sortingOrder = sim.Room != null ? GreenRoomView.SowOrder : 30;
            rim.sortingOrder = pigRenderer.sortingOrder - 1;
            pigShadowRenderer.sortingOrder = pigRenderer.sortingOrder - 1;
            pigShadow.position = ToWorld(sim.PlayerPosition + new Vector2(0, config.playerRadius + 2), config.fieldSize);
            // The drawn crate has the sow in it.
            // So does the farmer's, once he has her in his arms.
            bool inPicture = crateView.Drawn && sim.CrateStage != CrateStage.None || sim.CarryShare > 0f && captureView.Drawn;
            pigRenderer.enabled = !inPicture;
            pigShadow.gameObject.SetActive(!inPicture);

            // Muddy in the wallow, faded while hidden in the hay.
            // It dries and falls off slowly; the river washes it off.
            mudTint = Mathf.MoveTowards(mudTint, sim.InMud ? 1f : 0f, paused ? 0f : Time.deltaTime * (sim.InMud || sim.InWater ? 2.5f : 0.07f));
            hideFade = Mathf.MoveTowards(hideFade, sim.Hidden ? 1f : 0f, Time.deltaTime * 4f);
            // Shaded to the place's light, so she stands in the scene rather than on it.
            var tinted = sim.Place.sowTint;
            pigRenderer.color = new Color(tinted.r, tinted.g, tinted.b, 1f - 0.3f * hideFade);
            pigPlain ??= pigRenderer.sharedMaterial;
            MudCoat.Show(pigRenderer, pigPlain, mudTint);
            splashTimer -= Time.deltaTime;
            if (sim.InMud && !paused && walking && splashTimer <= 0f)
            {
                effects.Burst(sim.PlayerPosition + new Vector2(0, 8), Painter.Hex("#7B4E2B"), 3);
                splashTimer = 0.2f;
            }
            SyncMood();
            SyncSuper(bounce);
            SyncRim();

            foreach (var pair in foodViews)
            {
                float bob = Mathf.Sin(Time.time * 2.2f + pair.Key.bobPhase) * 2f;
                pair.Value.root.SetActive(sim.Phase != Phase.GameOver);
                pair.Value.body.position = ToWorld(pair.Key.position + new Vector2(0, bob), config.fieldSize);
                // When she is very hungry the food calls her: it swells and ebbs.
                pair.Value.body.localScale = Vector3.one * (sim.VeryHungry ? 1.14f + 0.14f * Mathf.Sin(Time.time * 7f) : 1f);
            }
        }

        Sprite RimFor(Sprite picture)
        {
            if (picture == null) return null;
            if (!rims.TryGetValue(picture, out var outline)) rims[picture] = outline = CharacterArt.Rim(picture, config.sowRimWidth, RimColor);
            return outline;
        }

        /// <summary>Her outline follows her picture, way and fading; it goes while she is in the drawn crate or hidden.</summary>
        void SyncRim()
        {
            var outline = pigRenderer.enabled ? RimFor(pigRenderer.sprite) : null;
            rim.enabled = outline != null;
            if (outline == null) return;
            rim.sprite = outline;
            rim.flipX = pigRenderer.flipX;
            rim.color = new Color(1f, 1f, 1f, pigRenderer.color.a * (1f - hideFade));
        }

        static Sprite[] LoadMoods(float feet)
        {
            var calm = CharacterArt.Load("sow-calm", SowHeight, feet);
            if (calm == null) return null;
            var happy = CharacterArt.Load("sow-happy", SowHeight, feet) ?? calm;
            return new[]
            {
                calm, happy,
                CharacterArt.Load("sow-scared", SowHeight, feet) ?? calm,
                CharacterArt.Load("sow-sleepy", SowHeight, feet) ?? calm,
                CharacterArt.Load("sow-oink", SowHeight, feet) ?? happy,
                CharacterArt.Load("sow-sneak", SowHeight, feet) ?? calm,
                CharacterArt.Load("sow-charge", SowHeight, feet) ?? calm,
            };
        }

        /// <summary>The faces she walks with. Charging is a leap (its own picture) and a gathered step in turn.</summary>
        static readonly Mood[] WalkingMoods = { Mood.Calm, Mood.Happy, Mood.Scared, Mood.Sleepy, Mood.Oink, Mood.Sneak };

        static Sprite[][] LoadWalking(Sprite[] moods, float feet)
        {
            if (moods == null) return null;
            var steps = new[] { CharacterArt.Load("sow-walk-1", SowHeight, feet), CharacterArt.Load("sow-walk-2", SowHeight, feet) };
            if (steps[0] == null || steps[1] == null) return null;
            var walking = new Sprite[moods.Length][];
            foreach (var mood in WalkingMoods)
            {
                var face = moods[(int)mood];
                var frames = new[] { CharacterArt.WithLegs(face, steps[0], CharacterArt.SowLegLine), CharacterArt.WithLegs(face, steps[1], CharacterArt.SowLegLine) };
                if (frames[0] != null && frames[1] != null) walking[(int)mood] = frames;
            }
            var leap = moods[(int)Mood.Charge];
            var gathered = CharacterArt.WithLegs(leap, steps[1], CharacterArt.ChargeLegLine);
            if (gathered != null) walking[(int)Mood.Charge] = new[] { leap, gathered };
            return walking;
        }

        static Sprite[][] LoadCapeSteps(Sprite[] capes, float feet)
        {
            if (capes == null) return null;
            var steps = new[] { CharacterArt.Load("sow-walk-1", SowHeight, feet), CharacterArt.Load("sow-walk-2", SowHeight, feet) };
            var walking = new Sprite[capes.Length][];
            for (int i = 0; i < capes.Length; i++)
            {
                walking[i] = new[] { CharacterArt.CapedLegs(capes[i], steps[0]), CharacterArt.CapedLegs(capes[i], steps[1]) };
                if (walking[i][0] == null || walking[i][1] == null) return null;
            }
            return walking;
        }

        static Sprite[] LoadCapeFrames(float feet)
        {
            var level = CharacterArt.Load("sow-super", SowHeight, feet);
            var up = CharacterArt.Load("sow-super-up", SowHeight, feet);
            var down = CharacterArt.Load("sow-super-down", SowHeight, feet);
            return level == null || up == null || down == null ? null : new[] { level, up, down };
        }

        /// <summary>Picks her face and turns her the way she is heading. The pictures face left.</summary>
        void SyncMood()
        {
            if (moods == null) return;
            if (!paused)
            {
                pleased -= Time.deltaTime;
                oinking -= Time.deltaTime;
            }
            bool threatened = false;
            if (sim.Phase == Phase.Playing && !sim.Hidden)
            {
                foreach (var hunter in sim.Butchers) threatened |= Near(hunter);
                foreach (var hunter in sim.Farmers) threatened |= Near(hunter);
                foreach (var hunter in sim.StandHunters) threatened |= hunter.sees;
            }
            bool tired = sim.Age >= config.lifespanYears * 0.75f || sim.CrateStage == CrateStage.Nursing;
            bool moving = walking && sim.Phase == Phase.Playing;
            var mood = CharacterArt.SowMood(oinking > 0f, threatened, pleased > 0f || sim.Phase == Phase.Nirvana, tired,
                sneaking: moving && (sim.Place.dark || sim.Tiptoe), charging: moving && sim.BreakingOut);
            pigRenderer.sprite = moods[(int)mood];
            // Walking, her legs step (the face stays); a foot comes down at the bottom of each bounce.
            var steps = walkFrames != null && moving && hop > 0f ? walkFrames[(int)mood] : null;
            if (steps != null) pigRenderer.sprite = steps[CharacterArt.WalkFrame(hop)];
            pigRenderer.flipX = facingRight;
        }

        bool Near(Hunter hunter) =>
            hunter.state != HunterState.Fleeing && Vector2.Distance(hunter.position, sim.PlayerPosition) < 110f;

        const float MorphSeconds = 1.2f;

        /// <summary>The change into a super pig (a spin and a flash), then a cape, a glow and sparkles while it lasts.</summary>
        void SyncSuper(float bounce)
        {
            float dt = Time.deltaTime;
            if (!paused) morph = Mathf.Min(2f, morph + dt);
            superFade = Mathf.MoveTowards(superFade, sim.IsSuper ? 1f : 0f, dt * 3f);

            float spin = 0f, swell = 0f;
            if (morph < MorphSeconds)
            {
                float t = morph / MorphSeconds;
                spin = 720f * (1f - Mathf.Pow(1f - t, 3f));
                swell = 0.35f * Mathf.Sin(t * Mathf.PI);
                if (!paused && Random.value < dt * 30f)
                    effects.Burst(sim.PlayerPosition, Random.value < 0.5f ? Painter.Hex("#FFD166") : Color.white, 2, Shape.Sparkle);
            }
            pig.rotation = Quaternion.Euler(0f, 0f, spin + (sim.CrateStage == CrateStage.None ? lean : 0f));
            pig.localScale *= 1f + 0.14f * superFade + swell;
            bool fading = sim.SuperLeft < 3f && Mathf.Sin(Time.time * 16f) < 0f;   // blinks when about to run out
            bool drawnCape = moods != null && capeFrames != null;
            if (drawnCape && sim.IsSuper)
            {
                if (!paused) flutter += dt;
                int wave = CharacterArt.Flutter(flutter);
                if (!fading) pigRenderer.sprite = capeSteps != null && walking && hop > 0f
                    ? capeSteps[wave][CharacterArt.WalkFrame(hop)] : capeFrames[wave];
            }
            var gold = new Color(1f, 0.92f, 0.5f);
            // A lighter gold on the pictures, so her drawn cape stays red.
            var tinted = Color.Lerp(pigRenderer.color, gold, superFade * (drawnCape ? 0.15f : 0.45f));
            tinted.a = pigRenderer.color.a;
            pigRenderer.color = tinted;

            bool show = superFade > 0.01f;
            aura.gameObject.SetActive(show);
            cape.gameObject.SetActive(show && !drawnCape);
            if (!show) return;

            var at = ToWorld(sim.PlayerPosition - new Vector2(0, bounce * 3f), config.fieldSize);
            float alpha = superFade * (fading ? 0.35f : 1f);
            aura.position = at;
            aura.rotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
            aura.localScale = Vector3.one * ((0.6f + 0.4f * superFade) * (1f + 0.07f * Mathf.Sin(Time.time * 6f)));
            aura.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, alpha);
            cape.position = at + new Vector3(0f, -0.1f, 0f);
            cape.localScale = new Vector3(1f + 0.07f * Mathf.Sin(Time.time * 9f), 1f, 1f) * (superFade * (moods != null ? 1.55f : 1.3f));
            cape.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 7f) * (hop > 0f ? 7f : 2f));
            cape.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, alpha);

            sparkleTimer -= dt;
            if (!paused && sparkleTimer <= 0f)
            {
                sparkleTimer = 0.09f;
                var spot = sim.PlayerPosition + new Vector2(Random.Range(-16f, 16f), Random.Range(-10f, 18f));
                effects.Emit(spot, new Vector2(Random.Range(-12f, 12f), -35f), 3f, 0.9f,
                    Random.value < 0.5f ? Painter.Hex("#FFD166") : Painter.Hex("#FFF4B8"));
            }
        }

        void AddFoodView(Food food)
        {
            var root = new GameObject(food.type.ToString());
            root.transform.SetParent(transform, false);
            var shadow = Make("Shadow", foodShadow, 1, root.transform);
            shadow.position = ToWorld(food.position + new Vector2(0, config.foodRadius + 1), config.fieldSize);
            var body = Make("Body", food.type == FoodType.Golden ? golden : food.type == FoodType.Apple ? apple
                : food.type == FoodType.Berry ? berry : food.type == FoodType.Mushroom ? mushroom : food.type == FoodType.Corn ? corn
                : carrot, 2, root.transform);
            body.position = ToWorld(food.position, config.fieldSize);
            if (sim.Shops.Count > 0) body.GetComponent<SpriteRenderer>().sortingOrder = 8;   // before the people in the street, so no one hides it
            if (food.type == FoodType.Golden && goldenGlow != null) Make("Glow", goldenGlow, 1, body);
            foodViews[food] = (body, root);
        }

        void RemoveFoodView(Food food)
        {
            if (!foodViews.Remove(food, out var views)) return;
            Destroy(views.root);
        }

        internal static Transform Make(string name, Sprite sprite, int order, Transform parent)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.transform.SetParent(parent, false);
            return renderer.transform;
        }
    }
}
