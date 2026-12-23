using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The pigs in a place's crates (drawn as <c>{place}-crate-sow</c>, <c>-blink</c>, <c>-up</c> and
    /// <c>{place}-crate-open</c>), each recoloured to her own coat. She lies tired and blinks now and then, looks up
    /// while her rescuer is here, and her gate stands open once she is freed.
    /// </summary>
    public class CrateSowViews : MonoBehaviour
    {
        /// <summary>A pig just freed whose gate stays shut until her Freedom Moment's release.</summary>
        public Quest Holding { get; set; }

        /// <summary>The picture is this much wider than the crate's squares, so she and her piglets can be seen.</summary>
        public const float Oversize = 1.3f;
        /// <summary>Where the crate's middle is across the picture: the open gate swings out past its left end.</summary>
        const float CrateMiddle = 0.532f;
        const float BlinkSeconds = 0.16f, PopSeconds = 0.35f;

        class Shown { public CratedSow sow; public SpriteRenderer look; public Sprite[] frames; public bool free; public float pop = 1f; }

        float fieldSize;
        IReadOnlyList<CratedSow> shownList;
        readonly List<Shown> shown = new List<Shown>();
        readonly Dictionary<string, Sprite[]> coats = new Dictionary<string, Sprite[]>();

        public void Init(float size) => fieldSize = size;

        /// <summary>A place's crates are drawn here (not as plain crates) when it has these pictures.</summary>
        public static bool Drawn(PlaceSettings place) => Load(place, "crate-sow") != null && Load(place, "crate-open") != null;

        static Texture2D Load(PlaceSettings place, string piece) => PlaceArt.Picture(place, piece);

        public void Clear()
        {
            foreach (var s in shown) if (s.look != null) Destroy(s.look.gameObject);
            shown.Clear();
            shownList = null;
        }

        public void Sync(HerdSim sim)
        {
            var list = Drawn(sim.Place) ? sim.CratedSows : null;
            if (list != shownList || (list != null && list.Count != shown.Count)) Build(sim, list);
            if (list == null) return;

            for (int i = 0; i < shown.Count; i++)
            {
                var s = shown[i];
                // During a Freedom Moment her gate waits for the release.
                bool free = sim.IsFree(s.sow) && (Holding == null || s.sow.quest != Holding);
                if (free && !s.free) s.pop = 0f;   // her gate has just swung open
                s.free = free;
                s.pop = Mathf.Min(1f, s.pop + Time.deltaTime / PopSeconds);
                int frame = 3;
                if (!free)
                {
                    var v = sim.Visitor;
                    bool rescuer = v != null && !v.leaving && v.quest == s.sow.quest;
                    bool blink = (Time.time + i * 1.37f) % (rescuer ? 2.6f : 4.1f) < BlinkSeconds;
                    frame = blink ? 1 : rescuer ? 2 : 0;
                }
                s.look.sprite = s.frames[frame];
                float bump = 1f + 0.08f * Mathf.Sin(s.pop * Mathf.PI);
                s.look.transform.localScale = new Vector3(bump, bump, 1f);
            }
        }

        void Build(HerdSim sim, IReadOnlyList<CratedSow> list)
        {
            Clear();
            shownList = list;
            if (list == null) return;
            float ppu = HappyHerdGame.PixelsPerUnit;
            var open = Load(sim.Place, "crate-open");
            foreach (var sow in list)
            {
                float width = sow.length * Oversize;
                Sprite Fit(Texture2D t) => t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                    new Vector2(CrateMiddle, 0.5f), t.width / (width / ppu));
                var openSprite = Fit(open);
                Sprite[] frames;
                if (sow.quest == null) frames = new[] { openSprite, openSprite, openSprite, openSprite };
                else
                {
                    string key = sow.quest.pigName + "@" + width;
                    if (!coats.TryGetValue(key, out frames))
                    {
                        // In her breed's coat and markings, lying on her side.
                        Sprite Coated(string piece)
                        {
                            var picture = Load(sim.Place, piece);
                            return picture == null ? null : Fit(CharacterArt.Recoat(picture, sow.quest, piece == "crate-sow-up" ? PigLayout.LookingUp : PigLayout.Lying, sow.quest.id) ?? picture);
                        }
                        var calm = Coated("crate-sow");
                        var blink = Coated("crate-sow-blink") ?? calm;
                        var up = Coated("crate-sow-up") ?? calm;
                        coats[key] = frames = new[] { calm, blink, up, openSprite };
                    }
                }
                // On the floor like the plain crates: under the food and everyone walking about.
                var view = HappyHerdGame.Make(sow.quest != null ? "Crate: " + sow.quest.pigName : "Crate", frames[0], 0, transform);
                view.position = HappyHerdGame.ToWorld(sow.centre, fieldSize);
                shown.Add(new Shown { sow = sow, look = view.GetComponent<SpriteRenderer>(), frames = frames, free = sim.IsFree(sow) });
            }
        }
    }
}
