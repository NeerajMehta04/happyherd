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

        /// <summary>What is left when a baby is lost: the face drains to grey, then only the ear tag remains.</summary>
        class Memorial
        {
            public GameObject root;
            public SpriteRenderer face, grey, tag;
            public float age;
        }

        public const float MemorialSeconds = 4f;

        /// <summary>How solid the face (x), the grey face (y) and the ear tag (z) are, so many seconds on.</summary>
        public static Vector3 MemorialFade(float t) => new Vector3(
            Mathf.Clamp01(1f - (t - 0.6f) / 0.5f),
            t < 1.8f ? Mathf.Clamp01((t - 0.6f) / 0.5f) : Mathf.Clamp01(1f - (t - 1.8f) / 0.4f),
            t < 3.4f ? Mathf.Clamp01((t - 1.8f) / 0.4f) : Mathf.Clamp01(1f - (t - 3.4f) / 0.6f));

        /// <summary>The badge picture for a taken baby's stage on the way to market.</summary>
        public static string FaceFor(string phase) =>
            phase == "Nursing" ? "piglet-face-newborn" : phase == "Finisher" ? "piglet-face-worried" : "piglet-face";

        /// <summary>Close to her, the butcher raises and drops his cleaver.</summary>
        public static bool Swinging(float distance, float seconds) => distance < 80f && seconds * 2.5f % 1f < 0.55f;

        Sprite butcherRaised, lanternFarmer, spottedFarmer;
        /// <summary>The two walk frames of the plain farmer and butcher; null without the pictures.</summary>
        Sprite[] farmerSteps, butcherSteps;
        /// <summary>The Town's butchers look like their shop (Characters/butcher-(key)): another cap, apron and face for each.</summary>
        readonly Dictionary<string, (Sprite stand, Sprite raised, Sprite[] steps)> ofShops = new();

        (Sprite stand, Sprite raised, Sprite[] steps) Of(Shop shop)
        {
            if (shop == null) return (butcher, butcherRaised, butcherSteps);
            string key = shop.settings.key;
            if (ofShops.TryGetValue(key, out var his)) return his;
            string who = "butcher-" + key;
            var stand = CharacterArt.Load(who, 70f, 21f);
            his = stand == null ? (butcher, butcherRaised, butcherSteps) : (stand, CharacterArt.Load(who + "-raised", 70f, 21f), Steps(who, 70f));
            return ofShops[key] = his;
        }

        readonly List<Memorial> memorials = new();
        Sprite newborn, grown, lost, earTag;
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
            var drawnButcher = CharacterArt.Load("butcher", 70f, 21f);
            butcherRaised = CharacterArt.Load("butcher-raised", 70f, 21f);
            lanternFarmer = CharacterArt.Load("farmer-lantern", 66f, 21f);
            spottedFarmer = CharacterArt.Load("farmer-spotted", 66f, 21f);
            farmerSteps = Steps("farmer", 66f);
            butcherSteps = Steps("butcher", 70f);
            farmerPicture = drawnFarmer != null;
            butcherPicture = drawnButcher != null;
            farmer = drawnFarmer ?? HunterArt.Farmer(ppu);
            butcher = drawnButcher ?? HunterArt.Butcher(false, ppu);
            fleeingButcher = drawnButcher ?? HunterArt.Butcher(true, ppu);
            weapons = new[] { HunterArt.Weapon(0, ppu), HunterArt.Weapon(1, ppu), HunterArt.Weapon(2, ppu), HunterArt.Weapon(3, ppu) };
            bubble = CharacterArt.Load("piglet-face", 17f, 8.5f) ?? HunterArt.BabyBubble(ppu);
            star = HunterArt.Star(ppu);
            shadow = PlaceholderArt.Shadow(11, 4, ppu);
            // The drawn faces grow with the piglet; without them the painted face only turns worried.
            var drawnFace = CharacterArt.Load(FaceFor("Weaner"), 26f, 13f);
            face = drawnFace ?? HunterArt.PigletFace(false, ppu);
            worried = drawnFace ?? HunterArt.PigletFace(true, ppu);
            newborn = CharacterArt.Load(FaceFor("Nursing"), 26f, 13f) ?? drawnFace;
            grown = CharacterArt.Load(FaceFor("Finisher"), 26f, 13f) ?? drawnFace;
            lost = CharacterArt.Load("piglet-face-lost", 26f, 13f);
            earTag = CharacterArt.Load("ear-tag", 30f, 15f);
        }

        public void Clear()
        {
            foreach (var view in hunters.Values) Forget(view);
            hunters.Clear();
            foreach (var view in babies) Destroy(view.root);
            babies.Clear();
            foreach (var memorial in memorials) Destroy(memorial.root);
            memorials.Clear();
        }

        /// <summary>Marks a baby reaching market, just under the badges.</summary>
        public void Lose()
        {
            if (grown == null || lost == null || earTag == null) return;
            var memorial = new Memorial { root = new GameObject("Lost Baby") };
            var parent = memorial.root.transform;
            parent.SetParent(transform, false);
            memorial.root.AddComponent<SortingGroup>().sortingOrder = 40;
            parent.position = At(new Vector2(56 + memorials.Count * 42, 122));
            parent.localScale = Vector3.one * 1.4f;
            memorial.face = Child(parent, "Face", grown, 0);
            memorial.grey = Child(parent, "Grey", lost, 1);
            memorial.tag = Child(parent, "Tag", earTag, 2);
            memorials.Add(memorial);
            Fade(memorial);
        }

        static void Fade(Memorial memorial)
        {
            var fade = MemorialFade(memorial.age);
            memorial.face.color = new Color(1f, 1f, 1f, fade.x);
            memorial.grey.color = new Color(1f, 1f, 1f, fade.y);
            memorial.tag.color = new Color(1f, 1f, 1f, fade.z);
        }

        void SyncMemorials(float dt)
        {
            for (int i = memorials.Count - 1; i >= 0; i--)
            {
                memorials[i].age += dt;
                if (memorials[i].age >= MemorialSeconds) { Destroy(memorials[i].root); memorials.RemoveAt(i); }
                else Fade(memorials[i]);
            }
        }

        Vector2 sow;

        public void Sync(HerdSim sim)
        {
            sow = sim.PlayerPosition;
            var alive = new HashSet<Hunter>();
            foreach (var f in sim.Farmers)
            {
                alive.Add(f);
                SyncFarmer(f, sim.Place.dark);
                hunters[f].root.SetActive(f != sim.Captor || sim.CarryShare <= 0f);   // CaptureView draws him with her in his arms
            }
            foreach (var b in sim.Butchers) { alive.Add(b); SyncButcher(b, sim.Age); }

            var gone = new List<Hunter>();
            foreach (var key in hunters.Keys)
                if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { Forget(hunters[key]); hunters.Remove(key); }

            SyncBabies(sim);
            SyncMemorials(Time.deltaTime);
        }

        static void Forget(View view) => Destroy(view.root);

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

        /// <summary>
        /// He stays upright as he walks, rising and settling with each step (no rocking from side to side), and
        /// breathes while he stands; <paramref name="tilt"/> is only for grabbing and running off.
        /// </summary>
        void Pose(View view, Vector2 at, float step, float tilt)
        {
            // Where he stands shifts his breath, so two hunters standing still don't breathe together.
            var pose = CharacterArt.Gait(step, Time.time + at.x * 0.05f);
            view.body.position = At(at - new Vector2(0, pose.lift));
            view.body.localScale = new Vector3(pose.scaleX, pose.scaleY, 1f);
            view.body.rotation = Quaternion.Euler(0, 0, tilt);
        }

        static Sprite[] Steps(string who, float height)
        {
            var steps = new[] { CharacterArt.Load(who + "-walk-1", height, 21f), CharacterArt.Load(who + "-walk-2", height, 21f) };
            return steps[0] == null || steps[1] == null ? null : steps;
        }

        /// <summary>The walk frame for this point of his step, or the standing picture when he stands still.</summary>
        static Sprite Stepping(Sprite standing, Sprite[] steps, float step) =>
            steps == null || step <= 0f ? standing : steps[CharacterArt.WalkFrame(step)];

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
            // On his round he looks where he walks; chasing, he turns to her.
            if (hunter.state != HunterState.Fleeing && hunter.state != HunterState.Patrolling) view.bodyRenderer.flipX = sow.x < hunter.position.x;
            else if (Mathf.Abs(moved.x) > 0.05f) view.bodyRenderer.flipX = moved.x < 0f;
            return view.step;
        }

        /// <summary>Which farmer picture: in the dark he carries a lantern, and once he has spotted her he points.</summary>
        public static string FarmerPicture(bool dark, HunterState state) =>
            !dark ? "farmer" : state == HunterState.Chasing ? "farmer-spotted" : "farmer-lantern";

        /// <param name="dark">She is in a dark place (the Shed).</param>
        void SyncFarmer(Farmer f, bool dark)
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
            if (farmerPicture)
            {
                string picture = FarmerPicture(dark, f.state);
                var drawn = picture == "farmer-spotted" ? spottedFarmer : picture == "farmer-lantern" ? lanternFarmer : null;
                view.bodyRenderer.sprite = drawn ?? (grabbing ? farmer : Stepping(farmer, farmerSteps, step));
                // He points with the hand on the left of the picture, so it is turned the other way to point at her.
                if (drawn != null && drawn == spottedFarmer) view.bodyRenderer.flipX = sow.x > f.position.x;
            }
            view.shadow.position = At(f.position + new Vector2(2, 16));
            Pose(view, f.position, step, -tilt * Mathf.Rad2Deg);
            view.bubble.enabled = !fleeing && !grabbing && f.state != HunterState.Patrolling;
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
            var his = Of(b.shop);
            bool raised = his.raised != null && Swinging(Vector2.Distance(b.position, sow), Time.time);
            float step = butcherPicture ? Walk(view, b) : 0f;
            view.bodyRenderer.sprite = fleeing ? b.shop == null ? fleeingButcher : his.stand : raised ? his.raised : Stepping(his.stand, his.steps, step);
            view.shadow.position = At(b.position + new Vector2(2, 16));
            Pose(view, b.position, step, fleeing ? -0.3f * Mathf.Rad2Deg : 0f);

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
                var stage = HerdSim.BabyPhase(sim.TakenBabies[i].timer, sim.BabyDuration);
                babies[i].face.sprite = stage == "Nursing" && newborn != null ? newborn
                    : stage == "Finisher" && grown != null ? grown
                    : alarm ? worried : face;
                babies[i].pulse.enabled = alarm;
                babies[i].pulse.color = new Color(1f, 1f, 1f, 0.4f + Mathf.Sin(Time.time * 12f) * 0.4f);
            }
        }
    }
}
