using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HappyHerd
{
    /// <summary>
    /// Draws the visitor, their progress rings and the orbs, and the cues that show their task: an icon in a bubble over
    /// their head, a circle on the ground for how close she must come (lit while she is inside), a red ring in their
    /// last seconds, and an arrow beside her pointing to them when they are far.
    /// </summary>
    public class QuestViews : MonoBehaviour
    {
        static readonly string[] OrbColors = { "#FFD166", "#34D399", "#A78BFA" };

        GameObject visitorRoot;
        Visitor shown;
        SpriteRenderer[] parts;
        SpriteRenderer timer, progress;
        SpriteRenderer picture;   // the visitor's drawn picture, if there is one
        Sprite standing;
        Sprite[] running;   // their two running frames, facing right; null without them
        Transform body;
        Vector2 sow, lastAt;
        float lean;   // degrees, into a run
        float step;   // walking phase while a visitor walks in from the door
        readonly List<SpriteRenderer> orbs = new();
        Sprite shadow;
        float fieldSize;
        GameConfig config;
        SpriteRenderer bubbleIcon, bubbleBack;
        Transform bubble, reach, pointer;
        SpriteRenderer reachRenderer, pointerRenderer;
        float shownFor;   // seconds the bubble has shown, for its pop

        /// <summary>The cues are drawn over the darkness and the night, so they can always be read.</summary>
        const int CueOrder = 52;

        /// <summary>The gold of the cues (the super pig's gold).</summary>
        static readonly Color CueGold = new Color(1f, 0.85f, 0.35f);

        public void Init(float size, GameConfig gameConfig = null)
        {
            fieldSize = size;
            config = gameConfig;
            pointer = HappyHerdGame.Make("Pointer", PointerSprite(), CueOrder, transform);
            pointerRenderer = pointer.GetComponent<SpriteRenderer>();
            pointerRenderer.enabled = false;
            shadow = PlaceholderArt.Shadow(10, 4, HappyHerdGame.PixelsPerUnit);
            for (int i = 0; i < 3; i++)
            {
                var orb = HappyHerdGame.Make("Orb", OrbSprite(Painter.Hex(OrbColors[i])), 6, transform);
                orbs.Add(orb.GetComponent<SpriteRenderer>());
                orbs[i].enabled = false;
            }
        }

        /// <summary>A gold arrowhead pointing right, outlined.</summary>
        static Sprite PointerSprite()
        {
            var p = new Painter(new Rect(-10, -10, 20, 20));
            p.Outlined(PlaceholderArt.Ink, 2f, () => p.Polygon(CueGold, new Vector2(8, 0), new Vector2(-6, -7), new Vector2(-2, 0), new Vector2(-6, 7)));
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        /// <summary>A dashed circle on the ground, <paramref name="radius"/> px, white so it can be tinted; not filled, which would haze the field.</summary>
        internal static Sprite ReachSprite(float radius)
        {
            var p = new Painter(new Rect(-radius - 3, -radius - 3, radius * 2 + 6, radius * 2 + 6));
            int dashes = Mathf.Max(12, Mathf.RoundToInt(radius / 6f));
            for (int i = 0; i < dashes; i++)
            {
                float a = i * Mathf.PI * 2f / dashes;
                p.Arc(0, 0, radius, 2.5f, a, a + Mathf.PI / dashes, Color.white);
            }
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        static Sprite OrbSprite(Color color)
        {
            float r = HerdSim.OrbRadius;
            var p = new Painter(new Rect(-18, -18, 36, 36));
            var glow = color;
            glow.a = 0.18f;
            p.Circle(0, 0, r + 6, glow);
            p.Circle(0, 0, r + 3, glow);
            p.Circle(0, 0, r, color);
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        static Sprite VisitorSprite(Color body)
        {
            var p = new Painter(new Rect(-18, -26, 36, 52));
            var ink = PlaceholderArt.Ink;
            var skin = Painter.Hex("#E8AE86");
            void Edge(System.Action draw) => p.Outlined(ink, 1.2f, draw);

            Edge(() => p.RoundRect(-7, 13, 6, 7, 2, Painter.Hex("#4A3726")));
            Edge(() => p.RoundRect(1, 13, 6, 7, 2, Painter.Hex("#4A3726")));
            Edge(() => p.Ellipse(0, 5, 10, 12, body));
            p.Ellipse(-4, 3, 2.5f, 5, Painter.Hex("#FFFFFF", 0.25f));
            Edge(() => p.Circle(-10, 6, 3, skin));
            Edge(() => p.Circle(10, 6, 3, skin));
            Edge(() => p.Circle(0, -10, 10.5f, skin));
            foreach (float s in new[] { -1f, 1f })
            {
                p.Circle(s * 3.8f, -11, 2, ink);
                p.Circle(s * 3.8f + 0.6f, -11.7f, 0.7f, Color.white);
                p.Ellipse(s * 6.5f, -6.5f, 2.2f, 1.4f, Painter.Hex("#F4679C", 0.45f));
            }
            p.Arc(0, -7.5f, 3, 1.4f, 0.2f, Mathf.PI - 0.2f, ink);
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        /// <summary>
        /// Each quest's drawn visitor in <c>Resources/Characters</c>, and how tall it stands (px; the chef's hat is
        /// taller, the child smaller). A quest left out, or a missing picture, is painted in code.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string picture, float height)> Pictures =
            new Dictionary<string, (string, float)>
            {
                ["child-bond"] = ("child", 54f), ["chef"] = ("chef", 66f), ["investigator"] = ("investigator", 60f),
                ["kind-vet"] = ("vet", 60f), ["journalist"] = ("journalist", 60f), ["whistleblower"] = ("whistleblower", 60f),
                ["filmmaker"] = ("filmmaker", 60f), ["tech-founder"] = ("tech-founder", 60f), ["schoolteacher"] = ("teacher", 60f),
                ["lawyer"] = ("lawyer", 60f), ["ballot-organizer"] = ("organizer", 60f), ["sanctuary-founder"] = ("sanctuary-founder", 60f),
                ["env-lawyer"] = ("env-lawyer", 60f), ["author"] = ("author", 60f), ["corp-ethics"] = ("exec", 60f),
                ["politician"] = ("politician", 60f), ["photographer"] = ("photographer", 60f), ["scientist"] = ("scientist", 60f),
                ["butcher-redemption"] = ("butcher-hesitant", 67f), ["news-crew"] = ("news-crew", 66f),
            };

        static Sprite Picture(string quest) =>
            Pictures.TryGetValue(quest, out var drawn) ? CharacterArt.Load(drawn.picture, drawn.height, 19f) : null;

        /// <summary>How far above a visitor the name goes: just over the drawn picture, lower for a painted one.</summary>
        public static float LabelHeight(string quest) =>
            Pictures.TryGetValue(quest, out var drawn) && Resources.Load<Texture2D>("Characters/" + drawn.picture) != null
                ? drawn.height - 2f : 30f;

        /// <summary>At the top edge there is no room over a visitor for a name and a bubble, so they go beside them.</summary>
        static bool AtTheTop(Visitor v) => v.position.y - LabelHeight(v.quest.id) < 50f;

        /// <summary>Where the visitor's name stands: over them, or under their feet at the top edge.</summary>
        public static Vector2 NameSpot(Visitor v) => v.position + new Vector2(0f, AtTheTop(v) ? 46f : -LabelHeight(v.quest.id));

        /// <summary>Where their bubble floats: over the name, or beside their head, on the field's side.</summary>
        public static Vector2 BubbleSpot(Visitor v, float fieldSize) => AtTheTop(v)
            ? v.position + new Vector2(v.position.x < fieldSize / 2f ? 40f : -40f, Mathf.Max(24f - v.position.y, -LabelHeight(v.quest.id) + 26f))
            : v.position - new Vector2(0f, LabelHeight(v.quest.id) + 30f);

        public void Clear()
        {
            if (visitorRoot != null) Destroy(visitorRoot);
            visitorRoot = null;
            shown = null;
            DropCues();
            foreach (var orb in orbs) orb.enabled = false;
            if (pointerRenderer != null) pointerRenderer.enabled = false;
        }

        public void Sync(HerdSim sim)
        {
            sow = sim.PlayerPosition;
            SyncVisitor(sim.Visitor);
            SyncCues(sim);
            for (int i = 0; i < orbs.Count; i++)
            {
                orbs[i].enabled = i < sim.Orbs.Count && !sim.Orbs[i].collected;
                if (!orbs[i].enabled) continue;
                float bob = Mathf.Sin(Time.time * 3f + i) * 4f;
                orbs[i].transform.position = HappyHerdGame.ToWorld(sim.Orbs[i].position + new Vector2(0, bob), fieldSize);
            }
        }

        void SyncVisitor(Visitor v)
        {
            if (v != shown)
            {
                if (visitorRoot != null) Destroy(visitorRoot);
                visitorRoot = null;
                DropCues();
                shown = v;
                if (v != null) Build(v);
            }
            if (v == null) return;

            // Follows the visitor as they walk in from the door, stepping like the hunters.
            float ppu = HappyHerdGame.PixelsPerUnit;
            float moved = (v.position - lastAt).magnitude;
            lastAt = v.position;
            step = CharacterArt.Step(step, moved, Time.deltaTime);
            visitorRoot.transform.position = HappyHerdGame.ToWorld(v.position, fieldSize);
            var pose = CharacterArt.Gait(step, Time.time);
            // Playing tag: a bouncy run, leaning into it, and hopping on the spot while they wait to be chased.
            bool tag = v.quest.action == QuestAction.Tag && v.Arrived && !v.leaving, runs = tag && v.run != Vector2.zero;
            float bounce = runs ? 4f * Mathf.Abs(Mathf.Sin(step)) : tag && v.pause <= 0f ? 7f * Mathf.Abs(Mathf.Sin(Time.time * 4.5f)) : 0f;
            body.localPosition = new Vector3(0f, (pose.lift + bounce) / ppu, 0f);
            float leanTo = runs ? Mathf.Clamp(-v.run.x * 0.1f, -9f, 9f) : 0f;
            lean = Mathf.MoveTowards(lean, leanTo, Time.deltaTime * 90f);
            body.localRotation = Quaternion.Euler(0f, 0f, lean);
            if (picture != null && running != null) picture.sprite = (runs || !v.Arrived && !v.leaving) && step > 0f ? running[CharacterArt.WalkFrame(step)] : standing;
            body.localScale = new Vector3(pose.scaleX, pose.scaleY, 1f);
            bool waiting = !v.leaving, alive = v.quest.action == QuestAction.Alive;
            float alpha = waiting ? 1f : Mathf.Clamp01(1f - v.leavingTime / 1.2f);
            foreach (var part in parts) part.color = new Color(1f, 1f, 1f, alpha);
            // Faces the way they walk, then turns to watch her.
            if (picture != null) picture.flipX = runs ? (Mathf.Abs(v.run.x) > 12f ? v.run.x < 0f : picture.flipX) : v.Arrived ? sow.x < v.position.x : v.target.x < v.position.x;

            // Walking past the shops they look where they go; the butcher looks away while his eyes are shut.
            if (picture != null && v.Arrived && waiting && v.quest.action == QuestAction.WalkAlong && Mathf.Abs(v.run.x) > 1f) picture.flipX = v.run.x < 0f;
            if (picture != null && v.Arrived && waiting && v.quest.action == QuestAction.Creep && v.eyes == 0) picture.flipX = sow.x > v.position.x;

            timer.enabled = waiting && v.Arrived && !alive;
            // In their last seconds the ring turns red and beats.
            bool warn = timer.enabled && v.timer <= WarnSeconds;
            if (timer.enabled) timer.sprite = HunterArt.Ring(22, v.timer / v.duration, Painter.Hex(warn ? "#EF4444" : "#FFD166"), ppu);
            timer.transform.localScale = Vector3.one * (picture != null ? 1.35f : 1f) * (warn ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f);

            float fraction = 0f;
            string color = "#34D399";
            var action = v.quest.action;
            if (action == QuestAction.Approach || action == QuestAction.ApproachButcher) fraction = v.holdTime / v.quest.seconds;
            else if (action == QuestAction.Survive) { fraction = v.surviveTime / v.quest.seconds; color = "#A78BFA"; }
            progress.enabled = waiting && v.Arrived && fraction > 0f;
            if (progress.enabled) progress.sprite = HunterArt.Ring(22, fraction, Painter.Hex(color), ppu);
        }

        void DropCues()
        {
            if (bubble != null) Destroy(bubble.gameObject);
            if (reach != null) Destroy(reach.gameObject);
            bubble = reach = null;
        }

        float WarnSeconds => config != null ? config.questWarnSeconds : 5f;

        /// <summary>The bubble over the visitor, the circle on the ground and the arrow beside her.</summary>
        void SyncCues(HerdSim sim)
        {
            var v = sim.Visitor;
            bool waiting = v != null && !v.leaving && visitorRoot != null && sim.Captor == null;   // not while a farmer carries her off
            float ppu = HappyHerdGame.PixelsPerUnit;

            if (bubble != null)
            {
                bool show = waiting && v.Arrived && v.quest.action != QuestAction.Recipe;   // the chef holds up a card instead
                bubble.gameObject.SetActive(show);
                if (show)
                {
                    shownFor += Time.deltaTime;
                    float pop = shownFor < 0.25f ? 0.6f + 0.6f * Mathf.Sin(shownFor / 0.25f * Mathf.PI * 0.5f) : 1f;
                    float bob = Mathf.Sin(Time.time * 2.6f) * 1.5f;
                    bubble.position = HappyHerdGame.ToWorld(BubbleSpot(v, fieldSize) - new Vector2(0, bob), fieldSize);
                    bubble.localScale = Vector3.one * pop;
                    if (v.quest.action == QuestAction.Creep)
                    {
                        // His eyes, easy to see from across the street: shut, fluttering, and wide open.
                        bool open = v.eyes == 2 || v.eyes == 1 && Time.time * 9f % 1f < 0.5f;
                        bubbleIcon.sprite = QuestGameArt.Eye(open);
                        bubble.localScale *= v.eyes == 2 ? 1.55f : 1.3f;
                        bubbleBack.color = v.eyes == 2 ? new Color(1f, 0.62f, 0.55f) : Color.white;
                    }
                }
                else shownFor = 0f;
            }

            if (reach != null)
            {
                bool show = waiting && v.Arrived;
                reachRenderer.enabled = show;
                if (show)
                {
                    reach.position = HappyHerdGame.ToWorld(v.position, fieldSize);
                    bool inside = sim.InReach;
                    float a = inside ? 0.85f + 0.15f * Mathf.Sin(Time.time * 5f) : 0.45f;
                    reachRenderer.color = new Color(CueGold.r, CueGold.g, CueGold.b, a);
                }
            }

            // Far away (or out of sight in the dark): a small arrow beside her points the way.
            float far = config != null ? config.pointerDistance : 140f;
            // In a game it points to the next crate or paper.
            var toVisitor = waiting ? (sim.NextGoal ?? sow) - sow : Vector2.zero;
            if (waiting && v.Arrived && (v.quest.action == QuestAction.LeadCamera || v.quest.action == QuestAction.Race || v.quest.action == QuestAction.Posters || v.quest.action == QuestAction.Votes)) far = 70f;
            pointerRenderer.enabled = waiting && toVisitor.magnitude > far;
            if (pointerRenderer.enabled)
            {
                var dir = toVisitor.normalized;
                float pulse = 1f + 0.1f * Mathf.Sin(Time.time * 5f);
                pointer.position = HappyHerdGame.ToWorld(sow + dir * (34f + 3f * Mathf.Sin(Time.time * 5f)), fieldSize);
                // Field y points down; the world's up.
                pointer.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                pointer.localScale = Vector3.one * pulse;
            }
        }

        void Build(Visitor v)
        {
            visitorRoot = new GameObject(v.quest.label);
            var parent = visitorRoot.transform;
            parent.SetParent(transform, false);
            visitorRoot.AddComponent<SortingGroup>().sortingOrder = 9;
            parent.position = HappyHerdGame.ToWorld(v.position, fieldSize);

            var ground = HappyHerdGame.Make("Shadow", shadow, 0, parent);
            ground.position = HappyHerdGame.ToWorld(v.position + new Vector2(2, 16), fieldSize);
            var drawn = Picture(v.quest.id);
            body = HappyHerdGame.Make("Body", drawn ?? VisitorSprite(v.quest.bodyColor), 3, parent);
            picture = drawn != null ? body.GetComponent<SpriteRenderer>() : null;
            lastAt = v.position;
            step = lean = 0f;
            standing = drawn;
            running = null;
            if (drawn != null && v.quest.action == QuestAction.Tag && Pictures.TryGetValue(v.quest.id, out var who))
            {
                var frames = new[] { CharacterArt.Load(who.picture + "-run-1", who.height, 19f), CharacterArt.Load(who.picture + "-run-2", who.height, 19f) };
                if (frames[0] != null && frames[1] != null) running = frames;
            }
            // The rings lie behind them, so nothing crosses their face.
            timer = HappyHerdGame.Make("Timer", null, 1, parent).GetComponent<SpriteRenderer>();
            progress = HappyHerdGame.Make("Progress", null, 2, parent).GetComponent<SpriteRenderer>();
            // The rings go around a taller picture.
            if (drawn != null) timer.transform.localScale = progress.transform.localScale = Vector3.one * 1.35f;
            parts = new[] { ground.GetComponent<SpriteRenderer>(), body.GetComponent<SpriteRenderer>() };

            // The task's icon in a bubble over their head.
            bubble = HappyHerdGame.Make("Cue Bubble", QuestCues.Bubble(), CueOrder + 1, transform);
            bubbleBack = bubble.GetComponent<SpriteRenderer>();
            bubbleIcon = HappyHerdGame.Make("Cue Icon", QuestCues.Icon(v.quest.action), CueOrder + 2, bubble).GetComponent<SpriteRenderer>();
            bubbleIcon.transform.localPosition = new Vector3(0, 0.5f / HappyHerdGame.PixelsPerUnit, 0);
            shownFor = 0f;
            // How close she must come: a dashed circle, cut to the field.
            float radius = HerdSim.Reach(v.quest.action);
            reach = null;
            if (radius > 0f)
            {
                reach = HappyHerdGame.Make("Reach", ReachSprite(radius), CueOrder - 4, transform);
                reachRenderer = reach.GetComponent<SpriteRenderer>();
                reachRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                reachRenderer.enabled = false;
            }
        }
    }
}
