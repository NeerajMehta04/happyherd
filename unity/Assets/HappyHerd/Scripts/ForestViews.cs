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

        class StandView
        {
            public GameObject root;
            public SpriteRenderer body, cone, jay, scold;
            public SpriteRenderer[] dots;
            public float shown;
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
        readonly Dictionary<StandHunter, StandView> stands = new();
        readonly Dictionary<Deer, DeerView> herd = new();
        readonly Dictionary<Vector2Int, Sprite> cones = new();
        MapGrid coneMap;
        SpriteRenderer crosshair;

        public void Init(GameConfig config)
        {
            this.config = config;
            fieldSize = config.fieldSize;
            float ppu = HappyHerdGame.PixelsPerUnit;
            sitting = ForestArt.StandHunter(false, ppu);
            aiming = ForestArt.StandHunter(true, ppu);
            jay = ForestArt.Jay(false, ppu);
            jayCalling = ForestArt.Jay(true, ppu);
            scold = ForestArt.Scold(ppu);
            grazing = ForestArt.Deer(false, ppu);
            alert = ForestArt.Deer(true, ppu);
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
                bool aimingNow = hunter.aim > 0f || hunter.reload > config.standReload - 0.4f;
                view.body.sprite = aimingNow ? aiming : sitting;
                view.body.flipX = hunter.facing.x < -0.2f;
                view.body.color = new Color(1f, 1f, 1f, view.shown);
                view.body.transform.position = At(hunter.position + new Vector2(0f, -6f + (1f - view.shown) * 10f));

                // His view, reddening as his aim steadies.
                var tint = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), hunter.aim);
                tint.a = view.shown * (0.75f + 0.25f * Mathf.Sin(t * 2f));
                view.cone.color = tint;

                // The jay hops on a branch beside the stand and scolds him.
                bool call = (t * 1.6f) % 1f < 0.45f;
                view.jay.sprite = call ? jayCalling : jay;
                var perch = hunter.position + new Vector2(hunter.facing.x < -0.2f ? 15f : -15f, -22f);
                view.jay.flipX = hunter.facing.x < -0.2f;
                view.jay.transform.position = At(perch - new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 5f)) * 2.5f));
                view.scold.enabled = call;
                view.scold.transform.position = At(perch + new Vector2(view.jay.flipX ? -9f : 9f, -12f));

                // The red line from his rifle to her, filling as he aims.
                var muzzle = hunter.position + new Vector2(view.body.flipX ? -24f : 24f, -20f);
                int lit = hunter.aim > 0f ? Mathf.CeilToInt(hunter.aim * Dots) : 0;
                for (int i = 0; i < Dots; i++)
                {
                    view.dots[i].enabled = i < lit;
                    view.dots[i].transform.position = At(Vector2.Lerp(muzzle, sim.PlayerPosition, (i + 0.5f) / Dots));
                }
                if (hunter.aim > 0f && (closest == null || hunter.aim > closest.aim)) closest = hunter;
            }

            crosshair.enabled = closest != null;
            if (closest == null) return;
            crosshair.transform.position = At(sim.PlayerPosition);
            crosshair.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, closest.aim);
            crosshair.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
            crosshair.color = new Color(1f, 1f, 1f, 0.5f + 0.5f * closest.aim);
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
            view.jay = HappyHerdGame.Make("Jay", jay, 35, parent).GetComponent<SpriteRenderer>();
            view.scold = HappyHerdGame.Make("Scold", scold, 36, parent).GetComponent<SpriteRenderer>();
            view.dots = new SpriteRenderer[Dots];
            for (int i = 0; i < Dots; i++) view.dots[i] = HappyHerdGame.Make("Aim", dot, 37, parent).GetComponent<SpriteRenderer>();
            return stands[hunter] = view;
        }

        /// <summary>
        /// Where a hunter in this stand can see, as a pale wedge over the whole field that stops at the trees.
        /// Worked out once per stand, as the stands never move.
        /// </summary>
        Sprite Cone(StandHunter hunter, HerdSim sim)
        {
            if (coneMap != sim.Map) { cones.Clear(); coneMap = sim.Map; }
            if (cones.TryGetValue(hunter.square, out var sprite) && sprite != null) return sprite;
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
            return cones[hunter.square] = Sprite.Create(texture, new Rect(0, 0, ConeRes, ConeRes), new Vector2(0f, 1f), ConeRes / unitsAcross);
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
