using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HappyHerd
{
    /// <summary>Reads input, steps the simulation and draws it.</summary>
    public class HappyHerdGame : MonoBehaviour
    {
        /// <summary>Field pixels per Unity unit: the 480px field is 10 units wide.</summary>
        public const float PixelsPerUnit = 48f;

        [SerializeField] GameConfig config;
        [SerializeField] QuestBook questBook;

        readonly Dictionary<Food, (Transform body, GameObject root)> foodViews = new();
        HerdSim sim;
        Camera view;
        Transform pig, pigShadow;
        SpriteRenderer night, glow;
        Sprite pinkPig, goldPig;
        string message;
        float messageUntil, nirvanaTime;
        bool paused;
        Effects effects;
        HunterViews hunterViews;
        Difficulty difficulty;
        float lastTap = -1f;
        readonly Progress progress = new();   // kept between lives; saved to disk in the next step
        QuestViews questViews;
        Sprite golden;
        FreedPig freed;
        float freedUntil;
        Sprite apple, carrot, foodShadow;
        Vector2? touchStart;

        public HerdSim Sim => sim;

        /// <summary>Converts field pixels (y down) to Unity world space (y up, field centred).</summary>
        public static Vector3 ToWorld(Vector2 field, float fieldSize) =>
            new Vector3(field.x - fieldSize / 2f, fieldSize / 2f - field.y, 0f) / PixelsPerUnit;

        void Awake()
        {
            if (config == null) config = ScriptableObject.CreateInstance<GameConfig>();
            if (questBook == null) questBook = ScriptableObject.CreateInstance<QuestBook>();
            view = Camera.main;
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Painter.Hex("#1C1206");

            float ppu = PixelsPerUnit, r = config.playerRadius;
            apple = PlaceholderArt.Apple(config.foodRadius, ppu);
            carrot = PlaceholderArt.Carrot(config.foodRadius, ppu);
            foodShadow = PlaceholderArt.Shadow(config.foodRadius * 0.8f, 3f, ppu);

            var field = Make("Field", PlaceholderArt.Field(config.fieldSize, ppu), 0, transform);
            field.position = ToWorld(Vector2.zero, config.fieldSize);
            pigShadow = Make("Pig Shadow", PlaceholderArt.Shadow(r * 0.9f, 4f, ppu), 29, transform);
            pinkPig = PlaceholderArt.Pig(r, ppu);
            goldPig = PlaceholderArt.Pig(r, ppu, golden: true);
            pig = Make("Pig", pinkPig, 30, transform);
            effects = new GameObject("Effects").AddComponent<Effects>();
            effects.transform.SetParent(transform, false);
            effects.Init(config.fieldSize);
            hunterViews = new GameObject("Hunters").AddComponent<HunterViews>();
            hunterViews.transform.SetParent(transform, false);
            hunterViews.Init(config.fieldSize);
            difficulty = config.difficulty;
            golden = PlaceholderArt.Golden(config.foodRadius, ppu);
            questViews = new GameObject("Quests").AddComponent<QuestViews>();
            questViews.transform.SetParent(transform, false);
            questViews.Init(config.fieldSize);

            night = MakeOverlay("Night", 50);
            glow = MakeOverlay("Nirvana Glow", 51);

            StartLife();
        }

        public void StartLife()
        {
            foreach (var views in foodViews.Values) Destroy(views.root);
            foodViews.Clear();
            paused = false;
            nirvanaTime = 0f;
            pig.GetComponent<SpriteRenderer>().sprite = pinkPig;

            effects.Clear();
            hunterViews.Clear();
            questViews.Clear();
            freed = null;
            sim = new HerdSim(config, book: questBook, progress: progress) { Difficulty = difficulty };
            sim.PigFreed += pig =>
            {
                freed = pig;
                freedUntil = Time.time + 4.5f;
            };
            sim.QuestCompleted += visitor =>
            {
                effects.Burst(visitor.position, Painter.Hex("#34D399"), 20);
                effects.Burst(visitor.position, Painter.Hex("#FFD166"), 12);
            };
            sim.OrbCollected += orb => effects.Burst(orb.position,
                Painter.Hex(orb.step == 1 ? "#FFD166" : orb.step == 2 ? "#34D399" : "#A78BFA"), 8);
            sim.Struck += (damage, angle) =>
            {
                effects.Burst(sim.PlayerPosition, Painter.Hex("#EF4444"), 14);
                effects.Burst(sim.PlayerPosition, Color.white, 6);
                effects.Slash(sim.PlayerPosition, angle);
                effects.Hit();
            };
            sim.BabyGrabbed += () =>
            {
                var above = sim.PlayerPosition - new Vector2(0, 10);
                effects.Burst(above, Painter.Hex("#F472B6"), 20);
                effects.Burst(above, Color.white, 8);
                effects.BabyTaken();
            };
            sim.BabyLost += () =>
            {
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FF69B4"), 16);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#EF4444"), 8);
            };
            sim.Blasted += () =>
            {
                effects.Wave(sim.PlayerPosition);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FFD166"), 24);
                effects.Burst(sim.PlayerPosition, Painter.Hex("#FFFFFF", 0.8f), 12);
            };
            sim.ScaredOff += hunter =>
            {
                bool farmer = hunter is Farmer;
                effects.Burst(hunter.position, Painter.Hex(farmer ? "#FFD166" : "#B0BEC5"), 10);
                effects.Burst(hunter.position, Painter.Hex(farmer ? "#86EFAC" : "#FFD166"), 5);
            };
            sim.FoodEaten += food =>
                effects.Burst(food.position, Painter.Hex(food.type == FoodType.Golden ? "#FFD166" : food.type == FoodType.Apple ? "#D92B1E" : "#F4821F"), 5);
            sim.FoodSpawned += AddFoodView;
            sim.FoodEaten += RemoveFoodView;
            sim.Message += Show;
            sim.Start();
            Show($"Survive {config.lifespanYears} years!", 5f);
            Sync();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var keys = Keyboard.current;
            if (sim.Phase == Phase.Playing)
            {
                if (keys != null && keys.pKey.wasPressedThisFrame) paused = !paused;
                if (!paused)
                {
                    if (keys != null && keys.spaceKey.wasPressedThisFrame) sim.Blast();
                    if (DoubleTapped()) sim.Blast();
                    sim.Step(dt, ReadDirection());
                    effects.Tick(dt);
                }
            }
            else
            {
                if (sim.Phase == Phase.Nirvana)
                {
                    nirvanaTime += dt;
                    if (Random.value < dt * 8f)
                        effects.Burst(sim.PlayerPosition - new Vector2(0, nirvanaTime * 8f), Painter.Hex("#FFD166"), 2);
                }
                effects.Tick(dt, sim.Phase == Phase.Nirvana);
                if (keys != null && keys.rKey.wasPressedThisFrame) StartLife();
            }
            Sync();
            hunterViews.Sync(sim, effects, paused ? 0f : dt);
            questViews.Sync(sim);
        }

        /// <summary>Two taps on the field within 0.3s, the touch control for Oink Blast.</summary>
        bool DoubleTapped()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasReleasedThisFrame) return false;
            var world = view.ScreenToWorldPoint(pointer.position.ReadValue());
            float half = config.fieldSize / 2f / PixelsPerUnit;
            if (Mathf.Abs(world.x) > half || Mathf.Abs(world.y) > half) return false;
            bool twice = Time.time - lastTap < 0.3f;
            lastTap = Time.time;
            return twice;
        }

        void Show(string text, float seconds)
        {
            message = text;
            messageUntil = Time.time + seconds;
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

        /// <summary>Temporary status panel until the real UI is built. Sized for a 720px-tall screen.</summary>
        void OnGUI()
        {
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.skin.label.fontSize = GUI.skin.button.fontSize = 18;
            GUI.skin.label.wordWrap = true;

            GUILayout.BeginArea(new Rect(12, 12, 250, 690));
            GUILayout.Label($"Age: {HerdSim.AgeLabel(sim.Age)}");
            GUILayout.Label($"Day: {sim.Day}");
            Bar("Life", sim.Life, sim.MaxLife, "#22C55E");
            Bar("Hunger", sim.Hunger, 100f, "#F97316");
            Bar("Happy", sim.Happy, sim.MaxHappy, "#FBBF24");
            GUILayout.Label($"Fed: {sim.Fed}    Babies taken: {sim.BabiesTaken}");
            Bar(sim.BlastCooldown > 0f ? "Oink Blast recharging" : "Oink Blast ready (Space)",
                (1f - sim.BlastCooldown / sim.BlastRecharge) * 100f, 100f, "#A78BFA");
            GUILayout.BeginHorizontal();
            foreach (Difficulty level in System.Enum.GetValues(typeof(Difficulty)))
                if (GUILayout.Toggle(difficulty == level, level.ToString(), GUI.skin.button) && difficulty != level)
                    sim.Difficulty = difficulty = level;
            GUILayout.EndHorizontal();
            GUILayout.Space(12);
            if (Time.time < messageUntil) GUILayout.Label(message);
            if (paused) GUILayout.Label("PAUSED - press P");
            if (sim.Phase != Phase.Playing)
            {
                GUILayout.Label(sim.Phase == Phase.Nirvana ? "NIRVANA" : "Life Ended");
                if (GUILayout.Button("Reincarnate (R)")) StartLife();
            }
            GUILayout.EndArea();
            QuestPanel(Screen.width / scale);
        }

        /// <summary>Temporary quest card on the right, plus the labels drawn over the field.</summary>
        void QuestPanel(float screenWidth)
        {
            var progressNow = sim.Progress;
            GUILayout.BeginArea(new Rect(screenWidth - 262, 12, 250, 690));
            int captive = questBook.quests.Count - progressNow.freedPigs.Count;
            GUILayout.Label(captive > 0 ? $"{captive} pigs in captivity" : "The farm is a sanctuary!");
            GUILayout.Label($"Lives lived: {progressNow.livesLived}");

            var visitor = sim.Visitor;
            if (visitor != null && !visitor.leaving)
            {
                GUILayout.Space(12);
                var before = GUI.color;
                GUI.color = visitor.quest.cardColor;
                GUILayout.Label(visitor.quest.label.ToUpperInvariant());
                GUI.color = before;
                GUILayout.Label(visitor.quest.hint);
                if (visitor.quest.action != QuestAction.Alive) GUILayout.Label($"{Mathf.CeilToInt(visitor.timer)}s left");
            }
            if (freed != null && Time.time < freedUntil)
            {
                GUILayout.Space(12);
                GUILayout.Label($"{freed.name} is free!\n{freed.story}");
            }
            if (progressNow.freedPigs.Count > 0)
            {
                GUILayout.Space(12);
                GUILayout.Label("Freed: " + string.Join(", ", progressNow.freedPigs.ConvertAll(p => p.name)));
            }
            GUILayout.EndArea();

            var centred = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = false };
            if (visitor != null && !visitor.leaving)
                FieldLabel(visitor.position - new Vector2(0, 28), visitor.quest.label, centred);
            centred.normal.textColor = Painter.Hex("#1C1206");
            foreach (var orb in sim.Orbs)
                if (!orb.collected) FieldLabel(orb.position, orb.step.ToString(), centred);
        }

        void FieldLabel(Vector2 position, string text, GUIStyle style)
        {
            float scale = Screen.height / 720f;
            var screen = view.WorldToScreenPoint(ToWorld(position, config.fieldSize));
            var at = new Vector2(screen.x, Screen.height - screen.y) / scale;
            GUI.Label(new Rect(at.x - 100, at.y - 12, 200, 24), text, style);
        }

        static void Bar(string label, float value, float max, string color)
        {
            GUILayout.Label($"{label}: {Mathf.RoundToInt(value)}");
            var rect = GUILayoutUtility.GetRect(230, 10);
            var before = GUI.color;
            GUI.color = Painter.Hex("#000000", 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            rect.width *= Mathf.Clamp01(value / max);
            GUI.color = Painter.Hex(color);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }

        /// <summary>Keyboard (WASD/arrows) plus mouse or touch drag, y down like the web game.</summary>
        Vector2 ReadDirection()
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

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                touchStart = null;
                return direction;
            }

            var position = pointer.position.ReadValue();
            touchStart ??= position;
            var drag = (Vector2)(view.ScreenToWorldPoint(position) - view.ScreenToWorldPoint(touchStart.Value))
                       * PixelsPerUnit;
            float dead = config.touchDeadZone;
            if (drag.x < -dead) direction.x -= 1;
            if (drag.x > dead) direction.x += 1;
            if (drag.y > dead) direction.y -= 1;   // dragging up the screen
            if (drag.y < -dead) direction.y += 1;
            return direction;
        }

        void Sync()
        {
            // Keep the whole square field visible in any window shape.
            float half = config.fieldSize / 2f / PixelsPerUnit;
            view.orthographicSize = Mathf.Max(half, half / view.aspect);
            view.transform.position = new Vector3(0f, 0f, -10f) + effects.Shake;

            // Dusk over the last 28% of each day, as in the web game.
            float dusk = Mathf.Max(0f, sim.DayTime / config.dayLength - 0.72f) / 0.28f;
            night.color = new Color(10 / 255f, 5 / 255f, 42 / 255f, dusk * dusk * 0.38f);
            bool nirvana = sim.Phase == Phase.Nirvana;
            glow.color = new Color(1f, 220 / 255f, 80 / 255f, nirvana ? Mathf.Min(0.4f, nirvanaTime * 0.07f) : 0f);
            if (nirvana) pig.GetComponent<SpriteRenderer>().sprite = goldPig;

            pig.position = ToWorld(sim.PlayerPosition - new Vector2(0, nirvanaTime * 16f), config.fieldSize);
            pigShadow.position = ToWorld(sim.PlayerPosition + new Vector2(0, config.playerRadius + 2), config.fieldSize);

            foreach (var pair in foodViews)
            {
                float bob = Mathf.Sin(Time.time * 2.2f + pair.Key.bobPhase) * 2f;
                pair.Value.root.SetActive(sim.Phase != Phase.GameOver);
                pair.Value.body.position = ToWorld(pair.Key.position + new Vector2(0, bob), config.fieldSize);
            }
        }

        void AddFoodView(Food food)
        {
            var root = new GameObject(food.type.ToString());
            root.transform.SetParent(transform, false);
            var shadow = Make("Shadow", foodShadow, 1, root.transform);
            shadow.position = ToWorld(food.position + new Vector2(0, config.foodRadius + 1), config.fieldSize);
            var body = Make("Body", food.type == FoodType.Golden ? golden : food.type == FoodType.Apple ? apple : carrot, 2, root.transform);
            body.position = ToWorld(food.position, config.fieldSize);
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
