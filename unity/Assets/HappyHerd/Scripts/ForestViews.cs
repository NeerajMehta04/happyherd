using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Forest's hunters, jays and deer. A hunter up in his stand shows where he can see (a pale wedge that
    /// stops at the trees); while he aims a red dotted line fills towards her and a ring closes in on her. A jay
    /// scolds beside every taken stand, and the deer graze, stamp and bolt.
    /// </summary>
    public class ForestViews : MonoBehaviour
    {
        const int ConeRes = 96, Dots = 14;
        /// <summary>The most he leans towards her while he aims, in degrees: more would tip him off his stand.</summary>
        public const float MaxTilt = 15f;
        /// <summary>The tip of his rifle in the aiming picture, from the middle of his platform (field pixels, y down, looking right).</summary>
        static readonly Vector2 RifleTip = new Vector2(25f, -14f);

        class StandView
        {
            public GameObject root;
            public SpriteRenderer body, cone, jay, scold;
            public SpriteRenderer[] dots;
            public float shown, tilt, step;
            public Transform shadow;
            public Vector2 last;
        }

        /// <summary>
        /// How far a hunter looking left or right leans so his rifle follows her (degrees, anticlockwise on
        /// screen), at most <see cref="MaxTilt"/> either way.
        /// </summary>
        public static float AimTilt(Vector2 facing, Vector2 toHer)
        {
            bool left = facing.x < -0.2f;
            float below = Mathf.Atan2(toHer.y, left ? -toHer.x : toHer.x) * Mathf.Rad2Deg;   // y down: above 0, she is lower
            below = Mathf.Clamp(below, -MaxTilt, MaxTilt);
            return left ? below : -below;
        }

        class DeerView
        {
            public SpriteRenderer body;
            public Transform shadow;
            public Vector2 last;
            public float step;
        }

        GameConfig config;
        float fieldSize;
        Sprite sitting, aiming, jay, jayCalling, scold, grazing, alert, dot, ring, deerShadow;
        /// <summary>The deer bounding away: legs stretched, then tucked; null without the pictures.</summary>
        Sprite[] bounding;
        /// <summary>The hunter on foot: two steps and aiming (made from the drawn hunter's top and the farmer's legs, until he has pictures of his own).</summary>
        Sprite[] onFoot;
        Sprite footAim;
        const float FootHeight = 51f;
        readonly Dictionary<StandHunter, StandView> stands = new();
        readonly Dictionary<Deer, DeerView> herd = new();
        readonly Dictionary<(Vector2Int, bool), Sprite> cones = new();
        MapGrid coneMap;
        /// <summary>The drawn empty stands, one on each stand square; each fades out while a hunter sits in it (his picture holds his own stand).</summary>
        readonly Dictionary<Vector2Int, SpriteRenderer> emptyStands = new();
        MapGrid standMap;
        SpriteRenderer crosshair;
        /// <summary>The drawn jay looks left; the painted one looks right.</summary>
        bool jayLooksLeft;

        public void Init(GameConfig config)
        {
            this.config = config;
            fieldSize = config.fieldSize;
            float ppu = HappyHerdGame.PixelsPerUnit;
            // The drawn pictures when there are some (the hunter's holds his stand too), else the painted ones.
            var drawnHunter = CharacterArt.Load("hunter-stand", 58f, 20f);
            sitting = drawnHunter ?? ForestArt.StandHunter(false, ppu);
            aiming = (drawnHunter != null ? CharacterArt.Load("hunter-aim", 58f, 20f) : null) ?? ForestArt.StandHunter(true, ppu);
            var step1 = CharacterArt.Load("hunter-walk-1", FootHeight, 21f);
            var step2 = CharacterArt.Load("hunter-walk-2", FootHeight, 21f);
            onFoot = step1 != null && step2 != null ? new[] { step1, step2 } : new[] { sitting, sitting };
            footAim = CharacterArt.Load("hunter-foot-aim", FootHeight, 21f) ?? aiming;
            var drawnJay = CharacterArt.Load("jay", 18f, 9f);
            jayLooksLeft = drawnJay != null;
            jay = drawnJay ?? ForestArt.Jay(false, ppu);
            jayCalling = (drawnJay != null ? CharacterArt.Load("jay-scold", 18f, 9f) : null) ?? ForestArt.Jay(true, ppu);
            scold = ForestArt.Scold(ppu);
            var drawnDeer = CharacterArt.Load("deer-graze", 32f, 14f);
            grazing = drawnDeer ?? ForestArt.Deer(false, ppu);
            alert = (drawnDeer != null ? CharacterArt.Load("deer-alert", 32f, 14f) : null) ?? ForestArt.Deer(true, ppu);
            // The run pictures are drawn at the same scale as the standing ones, so she keeps her size as she bolts.
            var leap = CharacterArt.Load("deer-run-1", 32f, 14f);
            var tuck = CharacterArt.Load("deer-run-2", 32f, 14f);
            if (drawnDeer != null && leap != null && tuck != null) bounding = new[] { leap, tuck };
            dot = ForestArt.AimDot(ppu);
            ring = ForestArt.Crosshair(ppu);
            deerShadow = PlaceholderArt.Shadow(15, 4, ppu);
            crosshair = HappyHerdGame.Make("Crosshair", ring, 38, transform).GetComponent<SpriteRenderer>();
            crosshair.enabled = false;
        }

        public void Clear()
        {
            foreach (var view in stands.Values) Destroy(view.root);
            stands.Clear();
            foreach (var view in herd.Values) { Destroy(view.body.gameObject); Destroy(view.shadow.gameObject); }
            herd.Clear();
            if (crosshair != null) crosshair.enabled = false;
        }

        Vector3 At(Vector2 position) => HappyHerdGame.ToWorld(position, fieldSize);

        public void Sync(HerdSim sim)
        {
            SyncStands(sim);
            SyncEmptyStands(sim);
            SyncDeer(sim);
        }

        void SyncStands(HerdSim sim)
        {
            var alive = new HashSet<StandHunter>(sim.StandHunters);
            var gone = new List<StandHunter>();
            foreach (var key in stands.Keys) if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { Destroy(stands[key].root); stands.Remove(key); }

            StandHunter closest = null;
            foreach (var hunter in sim.StandHunters)
            {
                var view = Get(hunter, sim);
                view.shown = Mathf.MoveTowards(view.shown, 1f, Time.deltaTime / 0.6f);   // climbing up
                float t = Time.time + hunter.square.x;
                if (hunter.onFoot)
                {
                    SyncOnFoot(sim, hunter, view);
                    if (hunter.aim > 0f && (closest == null || hunter.aim > closest.aim)) closest = hunter;
                    continue;
                }
                view.shadow.gameObject.SetActive(false);
                view.last = hunter.position;
                bool aimingNow = hunter.aim > 0f || hunter.reload > config.standReload - 0.4f;
                view.body.sprite = aimingNow ? aiming : sitting;
                view.body.flipX = hunter.facing.x < -0.2f;
                view.body.color = new Color(1f, 1f, 1f, view.shown);
                view.body.transform.position = At(hunter.position + new Vector2(0f, -6f + (1f - view.shown) * 10f - Jump(hunter)));
                // While he aims he leans a little so the rifle follows her; then he settles back.
                float lean = aimingNow ? AimTilt(hunter.facing, sim.PlayerPosition - hunter.position) : 0f;
                view.tilt = Mathf.MoveTowards(view.tilt, lean, Time.deltaTime * 60f);
                view.body.transform.rotation = Quaternion.Euler(0f, 0f, view.tilt);

                // His view, reddening as his aim steadies; gone while he collects himself after an Oink.
                view.cone.sprite = Cone(hunter, sim);
                var tint = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), hunter.aim);
                tint.a = (hunter.startled > 0f ? 0f : 1f) * view.shown * (0.75f + 0.25f * Mathf.Sin(t * 2f));
                view.cone.color = tint;

                // The jay hops on a branch beside the stand and scolds him.
                bool call = (t * 1.6f) % 1f < 0.45f;
                view.jay.sprite = call ? jayCalling : jay;
                // It perches on the far end of his platform, behind him, and looks his way.
                bool looksLeft = hunter.facing.x < -0.2f;
                var perch = hunter.position + new Vector2(looksLeft ? 25f : -25f, -10f);
                view.jay.flipX = looksLeft != jayLooksLeft;
                view.jay.transform.position = At(perch - new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 5f)) * 2.5f));
                view.scold.enabled = call;
                view.scold.transform.position = At(perch + new Vector2(looksLeft ? -9f : 9f, -13f));

                AimLine(sim, hunter, view, RifleTip);
                if (hunter.aim > 0f && (closest == null || hunter.aim > closest.aim)) closest = hunter;
            }

            crosshair.enabled = closest != null;
            if (closest == null) return;
            crosshair.transform.position = At(sim.PlayerPosition);
            crosshair.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, closest.aim);
            crosshair.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
            crosshair.color = new Color(1f, 1f, 1f, 0.5f + 0.5f * closest.aim);
        }

        /// <summary>An Oink makes him jump: a quick hop, then he settles.</summary>
        float Jump(StandHunter hunter)
        {
            float since = config.standStartleSeconds - hunter.startled;
            return hunter.startled > 0f && since < 0.5f ? Mathf.Abs(Mathf.Sin(since * Mathf.PI * 4f)) * 7f * (1f - since * 2f) : 0f;
        }

        /// <summary>The red line from the tip of his rifle to her, filling as he aims.</summary>
        void AimLine(HerdSim sim, StandHunter hunter, StandView view, Vector2 rifle)
        {
            var tip = new Vector3(view.body.flipX ? -rifle.x : rifle.x, -rifle.y, 0f) / HappyHerdGame.PixelsPerUnit;
            var muzzle = view.body.transform.TransformPoint(tip);
            var her = At(sim.PlayerPosition);
            int lit = hunter.aim > 0f ? Mathf.CeilToInt(hunter.aim * Dots) : 0;
            for (int i = 0; i < Dots; i++)
            {
                view.dots[i].enabled = i < lit;
                view.dots[i].transform.position = Vector3.Lerp(muzzle, her, (i + 0.5f) / Dots);
            }
        }

        /// <summary>The hunter who climbed down: he walks like the others, stops to aim, and runs home from an Oink.</summary>
        void SyncOnFoot(HerdSim sim, StandHunter hunter, StandView view)
        {
            view.cone.enabled = view.jay.enabled = view.scold.enabled = false;
            float moved = (hunter.position - view.last).magnitude;
            // Down from his stand he is on the ground at once, not sliding there.
            if (moved > 12f) moved = 0f;
            view.last = hunter.position;
            view.step = CharacterArt.Step(view.step, moved, Time.deltaTime);
            bool aimingNow = hunter.aim > 0f || hunter.reload > config.standReload - 0.4f;
            view.body.sprite = aimingNow ? footAim : onFoot[view.step > 0f ? CharacterArt.WalkFrame(view.step) : 0];
            view.body.flipX = hunter.facing.x < -0.05f;
            var pose = CharacterArt.Gait(view.step, Time.time + hunter.square.x);
            view.body.transform.position = At(hunter.position - new Vector2(0f, pose.lift));
            view.body.transform.localScale = new Vector3(pose.scaleX, pose.scaleY, 1f);
            float lean = aimingNow ? AimTilt(hunter.facing, sim.PlayerPosition - hunter.position) : 0f;
            view.tilt = Mathf.MoveTowards(view.tilt, lean, Time.deltaTime * 60f);
            view.body.transform.rotation = Quaternion.Euler(0f, 0f, view.tilt);
            float there = hunter.fleeing > 0f ? Mathf.Clamp01(hunter.fleeing / 0.5f) : 1f;
            view.body.color = new Color(1f, 1f, 1f, there);
            view.body.sortingOrder = 28;   // on the ground now: she is in front
            view.shadow.gameObject.SetActive(true);
            view.shadow.position = At(hunter.position + new Vector2(1f, 19f));
            AimLine(sim, hunter, view, new Vector2(25f, -7f));
        }

        void SyncEmptyStands(HerdSim sim)
        {
            if (sim.Map != standMap)
            {
                standMap = sim.Map;
                foreach (var stand in emptyStands.Values) Destroy(stand.gameObject);
                emptyStands.Clear();
                var texture = sim.Place.look == PlaceLook.Forest ? PlaceArt.Picture(sim.Place, "stand") : null;
                if (texture != null)
                {
                    float c = sim.Map.cell, width = c * 1.5f;
                    var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.25f),
                        texture.width / (width / HappyHerdGame.PixelsPerUnit));
                    foreach (var s in sim.Map.SquaresOf(MapGrid.Stand))
                    {
                        var stand = HappyHerdGame.Make("Empty Stand", sprite, 26, transform).GetComponent<SpriteRenderer>();
                        stand.transform.position = At(new Vector2((s.x + 0.5f) * c, (s.y + 0.5f) * c));
                        emptyStands[s] = stand;
                    }
                }
            }
            foreach (var pair in emptyStands)
            {
                float taken = 0f;
                foreach (var view in stands) if (view.Key.square == pair.Key && !view.Key.onFoot) taken = view.Value.shown;
                pair.Value.color = new Color(1f, 1f, 1f, 1f - taken);
            }
        }

        StandView Get(StandHunter hunter, HerdSim sim)
        {
            if (stands.TryGetValue(hunter, out var view)) return view;
            view = new StandView { root = new GameObject("Stand Hunter") };
            var parent = view.root.transform;
            parent.SetParent(transform, false);
            view.cone = HappyHerdGame.Make("View", Cone(hunter, sim), 27, parent).GetComponent<SpriteRenderer>();
            view.cone.transform.position = At(Vector2.zero);
            view.body = HappyHerdGame.Make("Hunter", sitting, 34, parent).GetComponent<SpriteRenderer>();
            view.shadow = HappyHerdGame.Make("Hunter Shadow", deerShadow, 7, parent);
            view.shadow.gameObject.SetActive(false);
            view.last = hunter.position;
            view.jay = HappyHerdGame.Make("Jay", jay, 35, parent).GetComponent<SpriteRenderer>();
            view.scold = HappyHerdGame.Make("Scold", scold, 36, parent).GetComponent<SpriteRenderer>();
            view.dots = new SpriteRenderer[Dots];
            for (int i = 0; i < Dots; i++) view.dots[i] = HappyHerdGame.Make("Aim", dot, 37, parent).GetComponent<SpriteRenderer>();
            return stands[hunter] = view;
        }

        /// <summary>
        /// Where a hunter in this stand can see, as a pale wedge over the whole field that stops at the trees.
        /// Worked out once per stand and way he looks, as the stands never move.
        /// </summary>
        Sprite Cone(StandHunter hunter, HerdSim sim)
        {
            if (coneMap != sim.Map) { cones.Clear(); coneMap = sim.Map; }
            var key = (hunter.square, hunter.facing.x < 0f);
            if (cones.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var texture = new Texture2D(ConeRes, ConeRes, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[ConeRes * ConeRes];
            float cell = fieldSize / ConeRes, range = config.standRange, half = config.standAngle;
            var light = Painter.Hex("#FFF4C2");
            for (int j = 0; j < ConeRes; j++)
            {
                float y = fieldSize - (j + 0.5f) * cell;
                for (int i = 0; i < ConeRes; i++)
                {
                    var p = new Vector2((i + 0.5f) * cell, y);
                    if (!sim.StandCovers(hunter, p)) continue;
                    var to = p - hunter.position;
                    float edge = 1f - Smooth(half * 0.7f, half, Vector2.Angle(hunter.facing, to));
                    float far = 1f - Smooth(range * 0.6f, range, to.magnitude);
                    pixels[j * ConeRes + i] = new Color(light.r, light.g, light.b, 0.32f * edge * far);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            float unitsAcross = fieldSize / HappyHerdGame.PixelsPerUnit;
            return cones[key] = Sprite.Create(texture, new Rect(0, 0, ConeRes, ConeRes), new Vector2(0f, 1f), ConeRes / unitsAcross);
        }

        static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        void SyncDeer(HerdSim sim)
        {
            var alive = new HashSet<Deer>(sim.Herd);
            var gone = new List<Deer>();
            foreach (var key in herd.Keys) if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { Destroy(herd[key].body.gameObject); Destroy(herd[key].shadow.gameObject); herd.Remove(key); }

            foreach (var d in sim.Herd)
            {
                if (!herd.TryGetValue(d, out var view))
                {
                    view = new DeerView
                    {
                        shadow = HappyHerdGame.Make("Deer Shadow", deerShadow, 26, transform),
                        body = HappyHerdGame.Make("Deer", grazing, 29, transform).GetComponent<SpriteRenderer>(),
                        last = d.position,
                    };
                    herd[d] = view;
                }
                var moved = d.position - view.last;
                view.last = d.position;
                view.step = CharacterArt.Step(view.step, moved.magnitude, Time.deltaTime);
                bool up = d.state != DeerState.Grazing || moved.magnitude > 0.6f;
                view.body.sprite = up ? alert : grazing;
                // Running, she leaps with her legs stretched at the top of each bound and tucks them as she lands.
                if (d.state == DeerState.Running && bounding != null) view.body.sprite = bounding[Mathf.Sin(Time.time * 14f) > 0.3f ? 0 : 1];
                if (d.state == DeerState.Alert) view.body.flipX = d.run.x > 0f;   // stamping, looking back at him
                else if (Mathf.Abs(moved.x) > 0.05f) view.body.flipX = moved.x < 0f;
                // Bounding when she runs.
                float bound = d.state == DeerState.Running ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 7f : 0f;
                float stamp = d.state == DeerState.Alert ? Mathf.Abs(Mathf.Sin(Time.time * 20f)) * 1.5f : 0f;
                view.body.transform.position = At(d.position - new Vector2(0f, 6f + bound + stamp));
                view.shadow.position = At(d.position + new Vector2(0f, 8f));
            }
        }
    }
}
