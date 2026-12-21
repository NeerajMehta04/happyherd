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
            public SpriteRenderer bodyRenderer, weaponRenderer, bubble;
            public Transform[] stars;
            public Vector2 last;
            public float step;
            public bool placed;
        }

        class BabyView
        {
            public GameObject root;
            public SpriteRenderer face, fill, pulse;
        }

        readonly Dictionary<Hunter, View> hunters = new();
        readonly List<BabyView> babies = new();
        Sprite farmer, butcher, fleeingButcher, bubble, star, shadow, face, worried;
        Sprite[] weapons;
        float fieldSize;
        bool farmerPicture, butcherPicture;

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;
            var drawnFarmer = CharacterArt.Load("farmer", 66f, 21f);
            var drawnButcher = CharacterArt.Load("butcher", 64f, 21f);
            farmerPicture = drawnFarmer != null;
            butcherPicture = drawnButcher != null;
            farmer = drawnFarmer ?? HunterArt.Farmer(ppu);
            butcher = drawnButcher ?? HunterArt.Butcher(false, ppu);
            fleeingButcher = drawnButcher ?? HunterArt.Butcher(true, ppu);
            weapons = new[] { HunterArt.Weapon(0, ppu), HunterArt.Weapon(1, ppu), HunterArt.Weapon(2, ppu), HunterArt.Weapon(3, ppu) };
            bubble = HunterArt.BabyBubble(ppu);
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

        Vector2 sow;

        public void Sync(HerdSim sim)
        {
            sow = sim.PlayerPosition;
            var alive = new HashSet<Hunter>();
            foreach (var f in sim.Farmers) { alive.Add(f); SyncFarmer(f); }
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

        /// <summary>Waddles a picture as it walks and turns it towards the sow (or away, when fleeing).</summary>
        float Walk(View view, Hunter hunter)
        {
            var moved = view.placed ? hunter.position - view.last : Vector2.zero;
            view.last = hunter.position;
            view.placed = true;
            view.step = CharacterArt.Step(view.step, moved.magnitude, Time.deltaTime);
            // The pictures face the viewer with the business hand on the right, so mirror them when heading left.
            if (hunter.state != HunterState.Fleeing) view.bodyRenderer.flipX = sow.x < hunter.position.x;
            else if (Mathf.Abs(moved.x) > 0.05f) view.bodyRenderer.flipX = moved.x < 0f;
            return view.step;
        }

        void SyncFarmer(Farmer f)
        {
            var view = Get(f, "Farmer", farmer, 7);
            if (view.bubble == null)
            {
                view.bubble = Child(view.body, "Bubble", bubble, 2);
                view.bubble.transform.localPosition = farmerPicture ? Local(20, -48) : Local(15, -28);
                view.stars = new Transform[5];
                for (int i = 0; i < view.stars.Length; i++)
                {
                    var renderer = Child(view.body, "Star", star, 4);
                    renderer.color = Painter.Hex(i % 2 == 0 ? "#FFD166" : "#FFF176");
                    view.stars[i] = renderer.transform;
                }
            }

            bool grabbing = f.state == HunterState.Grabbing, fleeing = f.state == HunterState.Fleeing;
            bool dizzy = fleeing && f.blasted;
            float tilt = grabbing ? Mathf.Sin(Time.time * 18f) * 0.12f : fleeing ? (f.blasted ? 0.35f : 0.15f) : 0f;

            float step = farmerPicture ? Walk(view, f) : 0f;
            view.shadow.position = At(f.position + new Vector2(2, 16));
            view.body.position = At(f.position - new Vector2(0, Mathf.Abs(Mathf.Sin(step)) * 3f));
            view.body.rotation = Quaternion.Euler(0, 0, -tilt * Mathf.Rad2Deg + Mathf.Sin(step) * 8f);
            view.bubble.enabled = !fleeing && !grabbing;
            for (int i = 0; i < view.stars.Length; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + Time.time * 4f;
                view.stars[i].gameObject.SetActive(dizzy);
                view.stars[i].localPosition = Local(Mathf.Cos(a) * 13f, (farmerPicture ? -46f : -29f) + Mathf.Sin(a) * 6f);
            }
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
            float step = butcherPicture ? Walk(view, b) : 0f;
            view.shadow.position = At(b.position + new Vector2(2, 16));
            view.body.position = At(b.position - new Vector2(0, Mathf.Abs(Mathf.Sin(step)) * 3f));
            view.body.rotation = Quaternion.Euler(0, 0, (fleeing ? -0.3f * Mathf.Rad2Deg : 0f) + Mathf.Sin(step) * 8f);

            // The picture already holds a cleaver.
            view.weaponRenderer.enabled = !fleeing && !butcherPicture;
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
