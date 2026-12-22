using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HappyHerd
{
    /// <summary>Draws the visitor, their progress rings and the orbs.</summary>
    public class QuestViews : MonoBehaviour
    {
        static readonly string[] OrbColors = { "#FFD166", "#34D399", "#A78BFA" };

        GameObject visitorRoot;
        Visitor shown;
        SpriteRenderer[] parts;
        SpriteRenderer timer, progress;
        SpriteRenderer picture;   // the visitor's drawn picture, if there is one
        Transform body;
        Vector2 sow, lastAt;
        float step;   // walking phase while a visitor walks in from the door
        readonly List<SpriteRenderer> orbs = new();
        Sprite shadow;
        float fieldSize;

        public void Init(float size)
        {
            fieldSize = size;
            shadow = PlaceholderArt.Shadow(10, 4, HappyHerdGame.PixelsPerUnit);
            for (int i = 0; i < 3; i++)
            {
                var orb = HappyHerdGame.Make("Orb", OrbSprite(Painter.Hex(OrbColors[i])), 6, transform);
                orbs.Add(orb.GetComponent<SpriteRenderer>());
                orbs[i].enabled = false;
            }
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
                ["politician"] = ("politician", 60f),
            };

        static Sprite Picture(string quest) =>
            Pictures.TryGetValue(quest, out var drawn) ? CharacterArt.Load(drawn.picture, drawn.height, 19f) : null;

        /// <summary>How far above a visitor the name goes: just over the drawn picture, lower for a painted one.</summary>
        public static float LabelHeight(string quest) =>
            Pictures.TryGetValue(quest, out var drawn) && Resources.Load<Texture2D>("Characters/" + drawn.picture) != null
                ? drawn.height - 2f : 30f;

        public void Clear()
        {
            if (visitorRoot != null) Destroy(visitorRoot);
            visitorRoot = null;
            shown = null;
            foreach (var orb in orbs) orb.enabled = false;
        }

        public void Sync(HerdSim sim)
        {
            sow = sim.PlayerPosition;
            SyncVisitor(sim.Visitor);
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
            body.localPosition = new Vector3(0f, pose.lift / ppu, 0f);
            body.localScale = new Vector3(pose.scaleX, pose.scaleY, 1f);
            bool waiting = !v.leaving, alive = v.quest.action == QuestAction.Alive;
            float alpha = waiting ? 1f : Mathf.Clamp01(1f - v.leavingTime / 1.2f);
            foreach (var part in parts) part.color = new Color(1f, 1f, 1f, alpha);
            // Faces the way they walk, then turns to watch her.
            if (picture != null) picture.flipX = v.Arrived ? sow.x < v.position.x : v.target.x < v.position.x;

            timer.enabled = waiting && v.Arrived && !alive;
            if (timer.enabled) timer.sprite = HunterArt.Ring(22, v.timer / v.duration, Painter.Hex("#FFD166"), ppu);

            float fraction = 0f;
            string color = "#34D399";
            var action = v.quest.action;
            if (action == QuestAction.Approach || action == QuestAction.ApproachButcher) fraction = v.holdTime / v.quest.seconds;
            else if (action == QuestAction.Survive) { fraction = v.surviveTime / v.quest.seconds; color = "#A78BFA"; }
            progress.enabled = waiting && v.Arrived && fraction > 0f;
            if (progress.enabled) progress.sprite = HunterArt.Ring(22, fraction, Painter.Hex(color), ppu);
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
            body = HappyHerdGame.Make("Body", drawn ?? VisitorSprite(v.quest.bodyColor), 1, parent);
            picture = drawn != null ? body.GetComponent<SpriteRenderer>() : null;
            lastAt = v.position;
            step = 0f;
            timer = HappyHerdGame.Make("Timer", null, 2, parent).GetComponent<SpriteRenderer>();
            progress = HappyHerdGame.Make("Progress", null, 3, parent).GetComponent<SpriteRenderer>();
            // The rings go around a taller picture.
            if (drawn != null) timer.transform.localScale = progress.transform.localScale = Vector3.one * 1.35f;
            parts = new[] { ground.GetComponent<SpriteRenderer>(), body.GetComponent<SpriteRenderer>() };
        }
    }
}
