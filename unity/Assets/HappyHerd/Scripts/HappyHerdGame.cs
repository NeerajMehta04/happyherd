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

        readonly Dictionary<Food, (Transform body, GameObject root)> foodViews = new();
        HerdSim sim;
        Camera view;
        Transform pig, pigShadow;
        SpriteRenderer night, glow;
        Sprite pinkPig, goldPig;
        string message;
        float messageUntil, nirvanaTime;
        bool paused;
        Sprite apple, carrot, foodShadow;
        Vector2? touchStart;

        public HerdSim Sim => sim;

        /// <summary>Converts field pixels (y down) to Unity world space (y up, field centred).</summary>
        public static Vector3 ToWorld(Vector2 field, float fieldSize) =>
            new Vector3(field.x - fieldSize / 2f, fieldSize / 2f - field.y, 0f) / PixelsPerUnit;

        void Awake()
        {
            if (config == null) config = ScriptableObject.CreateInstance<GameConfig>();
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
            pigShadow = Make("Pig Shadow", PlaceholderArt.Shadow(r * 0.9f, 4f, ppu), 9, transform);
            pinkPig = PlaceholderArt.Pig(r, ppu);
            goldPig = PlaceholderArt.Pig(r, ppu, golden: true);
            pig = Make("Pig", pinkPig, 10, transform);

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

            sim = new HerdSim(config);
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
                if (!paused) sim.Step(dt, ReadDirection());
            }
            else
            {
                if (sim.Phase == Phase.Nirvana) nirvanaTime += dt;
                if (keys != null && keys.rKey.wasPressedThisFrame) StartLife();
            }
            Sync();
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
            GUILayout.Label($"Fed: {sim.Fed}");
            GUILayout.Space(12);
            if (Time.time < messageUntil) GUILayout.Label(message);
            if (paused) GUILayout.Label("PAUSED - press P");
            if (sim.Phase != Phase.Playing)
            {
                GUILayout.Label(sim.Phase == Phase.Nirvana ? "NIRVANA" : "Life Ended");
                if (GUILayout.Button("Reincarnate (R)")) StartLife();
            }
            GUILayout.EndArea();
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
            view.transform.position = new Vector3(0f, 0f, -10f);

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
            var body = Make("Body", food.type == FoodType.Apple ? apple : carrot, 2, root.transform);
            body.position = ToWorld(food.position, config.fieldSize);
            foodViews[food] = (body, root);
        }

        void RemoveFoodView(Food food)
        {
            if (!foodViews.Remove(food, out var views)) return;
            Destroy(views.root);
        }

        static Transform Make(string name, Sprite sprite, int order, Transform parent)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.transform.SetParent(parent, false);
            return renderer.transform;
        }
    }
}
