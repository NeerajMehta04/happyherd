using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HappyHerd
{
    /// <summary>Draws the farmers, butchers and taken-baby timers to match the simulation.</summary>
    public class HunterViews : MonoBehaviour
    {
        class View
        {
            public GameObject root;
            public Transform body, shadow, weapon;
            public SpriteRenderer bodyRenderer, weaponRenderer, bubble, piglet;
            public Transform[] stars;
        }

        class BabyView
        {
            public GameObject root;
            public SpriteRenderer face, fill, pulse;
        }

        readonly Dictionary<Hunter, View> hunters = new();
        readonly List<BabyView> babies = new();
        Sprite farmer, butcher, fleeingButcher, bubble, piglet, star, shadow, face, worried;
        Sprite[] weapons;
        float fieldSize;

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;
            farmer = HunterArt.Farmer(ppu);
            butcher = HunterArt.Butcher(false, ppu);
            fleeingButcher = HunterArt.Butcher(true, ppu);
            weapons = new[] { HunterArt.Weapon(0, ppu), HunterArt.Weapon(1, ppu), HunterArt.Weapon(2, ppu), HunterArt.Weapon(3, ppu) };
            bubble = HunterArt.BabyBubble(ppu);
            piglet = HunterArt.RopedPiglet(ppu);
            star = HunterArt.Star(ppu);
            shadow = PlaceholderArt.Shadow(11, 4, ppu);
            face = HunterArt.PigletFace(false, ppu);
            worried = HunterArt.PigletFace(true, ppu);
        }

        public void Clear()
        {
            foreach (var view in hunters.Values) Destroy(view.root);
            hunters.Clear();
            foreach (var view in babies) Destroy(view.root);
            babies.Clear();
        }

        public void Sync(HerdSim sim, Effects effects, float dt)
        {
            var alive = new HashSet<Hunter>();
            foreach (var f in sim.Farmers) { alive.Add(f); SyncFarmer(f, effects, dt); }
            foreach (var b in sim.Butchers) { alive.Add(b); SyncButcher(b, sim.Age); }

            var gone = new List<Hunter>();
            foreach (var key in hunters.Keys)
                if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { Destroy(hunters[key].root); hunters.Remove(key); }

            SyncBabies(sim);
        }

        Vector3 At(Vector2 position) => HappyHerdGame.ToWorld(position, fieldSize);

        static Vector3 Local(float x, float y) => new Vector3(x, -y, 0f) / HappyHerdGame.PixelsPerUnit;

        View Get(Hunter hunter, string name, Sprite sprite, int order)
        {
            if (hunters.TryGetValue(hunter, out var view)) return view;
            view = new View { root = new GameObject(name) };
            view.root.transform.SetParent(transform, false);
            view.root.AddComponent<SortingGroup>().sortingOrder = order;
            view.shadow = HappyHerdGame.Make("Shadow", shadow, 0, view.root.transform);
            view.body = HappyHerdGame.Make("Body", sprite, 1, view.root.transform);
            view.bodyRenderer = view.body.GetComponent<SpriteRenderer>();
            return hunters[hunter] = view;
        }

        static SpriteRenderer Child(Transform parent, string name, Sprite sprite, int order) =>
            HappyHerdGame.Make(name, sprite, order, parent).GetComponent<SpriteRenderer>();

        void SyncFarmer(Farmer f, Effects effects, float dt)
        {
            var view = Get(f, "Farmer", farmer, 7);
            if (view.bubble == null)
            {
                view.bubble = Child(view.body, "Bubble", bubble, 2);
                view.bubble.transform.localPosition = Local(11, -20);
                view.piglet = Child(view.body, "Piglet", piglet, 3);
                view.stars = new Transform[5];
                for (int i = 0; i < view.stars.Length; i++)
                {
                    var renderer = Child(view.body, "Star", star, 4);
                    renderer.color = Painter.Hex(i % 2 == 0 ? "#FFD166" : "#FFF176");
                    view.stars[i] = renderer.transform;
                }
            }

            bool grabbing = f.state == HunterState.Grabbing, fleeing = f.state == HunterState.Fleeing;
            bool dizzy = fleeing && f.blasted, carrying = !dizzy && f.caughtBaby;
            float tilt = grabbing ? Mathf.Sin(Time.time * 18f) * 0.12f : fleeing ? (f.blasted ? 0.35f : 0.15f) : 0f;

            view.shadow.position = At(f.position + new Vector2(2, 16));
            view.body.position = At(f.position);
            view.body.rotation = Quaternion.Euler(0, 0, -tilt * Mathf.Rad2Deg);
            view.bubble.enabled = !fleeing && !grabbing;
            view.piglet.enabled = carrying;
            float struggle = grabbing ? Mathf.Sin(Time.time * 20f) * 5f : 0f;
            view.piglet.transform.localPosition = Local(struggle, -Mathf.Abs(struggle) * 0.5f);
            for (int i = 0; i < view.stars.Length; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + Time.time * 4f;
                view.stars[i].gameObject.SetActive(dizzy);
                view.stars[i].localPosition = Local(Mathf.Cos(a) * 13f, -25f + Mathf.Sin(a) * 6f);
            }

            // Distress trail from the piglet being carried off.
            if (fleeing && carrying && Random.value < dt * 10f)
                effects.Emit(f.position + new Vector2(18, 4),
                    new Vector2((Random.value - 0.5f) * 30f, -20f - Random.value * 30f), 2.5f, 0.9f, Painter.Hex("#F472B6"));
        }

        void SyncButcher(Butcher b, float age)
        {
            var view = Get(b, "Butcher", butcher, 8);
            if (view.weapon == null)
            {
                view.weaponRenderer = Child(view.root.transform, "Weapon", weapons[0], 2);
                view.weapon = view.weaponRenderer.transform;
            }

            bool fleeing = b.state == HunterState.Fleeing;
            view.bodyRenderer.sprite = fleeing ? fleeingButcher : butcher;
            view.shadow.position = At(b.position + new Vector2(2, 16));
            view.body.position = At(b.position);
            view.body.rotation = Quaternion.Euler(0, 0, fleeing ? -0.3f * Mathf.Rad2Deg : 0f);

            view.weaponRenderer.enabled = !fleeing;
            view.weaponRenderer.sprite = weapons[age < 2 ? 0 : age < 7 ? 1 : age < 13 ? 2 : 3];
            view.weapon.position = At(b.position + new Vector2(13, -3));
            view.weapon.rotation = Quaternion.Euler(0, 0, -Mathf.Sin(b.time * 5f) * 0.4f * Mathf.Rad2Deg);
        }

        void SyncBabies(HerdSim sim)
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            while (babies.Count > sim.TakenBabies.Count)
            {
                Destroy(babies[babies.Count - 1].root);
                babies.RemoveAt(babies.Count - 1);
            }
            while (babies.Count < sim.TakenBabies.Count)
            {
                var view = new BabyView { root = new GameObject("Taken Baby") };
                var parent = view.root.transform;
                parent.SetParent(transform, false);
                view.root.AddComponent<SortingGroup>().sortingOrder = 20;
                parent.position = At(new Vector2(56 + babies.Count * 42, 56));
                Child(parent, "Track", HunterArt.Ring(15, 1f, Painter.Hex("#FF649D", 0.22f), ppu), 0);
                view.fill = Child(parent, "Fill", null, 1);
                view.face = Child(parent, "Face", face, 2);
                view.pulse = Child(parent, "Pulse", HunterArt.Ring(19, 1f, Painter.Hex("#EF4444"), ppu), 3);
                babies.Add(view);
            }

            for (int i = 0; i < babies.Count; i++)
            {
                float fraction = sim.TakenBabies[i].timer / sim.BabyDuration;
                bool alarm = fraction < 0.25f;
                babies[i].fill.sprite = HunterArt.Ring(15, fraction, Painter.Hex(alarm ? "#EF4444" : "#FF69B4"), ppu);
                babies[i].face.sprite = alarm ? worried : face;
                babies[i].pulse.enabled = alarm;
                babies[i].pulse.color = new Color(1f, 1f, 1f, 0.4f + Mathf.Sin(Time.time * 12f) * 0.4f);
            }
        }
    }
}
