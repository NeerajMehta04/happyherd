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
            var p = new Painter(new Rect(-16, -24, 32, 48));
            p.Ellipse(0, 5, 10, 13, body);
            p.Rectangle(-5, -2, 10, 2, Painter.Hex("#000000", 0.2f));
            p.Rectangle(-5, 4, 10, 2, Painter.Hex("#000000", 0.2f));
            p.Circle(0, -10, 10, Painter.Hex("#C8936A"));
            p.Circle(-3.5f, -11, 1.8f, Painter.Hex("#1A0A00"));
            p.Circle(3.5f, -11, 1.8f, Painter.Hex("#1A0A00"));
            p.Arc(0, -7, 3, 1.5f, 0.1f, Mathf.PI - 0.1f, Painter.Hex("#5D1A00"));
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        public void Clear()
        {
            if (visitorRoot != null) Destroy(visitorRoot);
            visitorRoot = null;
            shown = null;
            foreach (var orb in orbs) orb.enabled = false;
        }

        public void Sync(HerdSim sim)
        {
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

            float ppu = HappyHerdGame.PixelsPerUnit;
            bool waiting = !v.leaving, alive = v.quest.action == QuestAction.Alive;
            float alpha = waiting ? 1f : Mathf.Clamp01(1f - v.leavingTime / 1.2f);
            foreach (var part in parts) part.color = new Color(1f, 1f, 1f, alpha);

            timer.enabled = waiting && !alive;
            if (timer.enabled) timer.sprite = HunterArt.Ring(22, v.timer / v.duration, Painter.Hex("#FFD166"), ppu);

            float fraction = 0f;
            string color = "#34D399";
            var action = v.quest.action;
            if (action == QuestAction.Approach || action == QuestAction.ApproachButcher) fraction = v.holdTime / v.quest.seconds;
            else if (action == QuestAction.Survive) { fraction = v.surviveTime / v.quest.seconds; color = "#A78BFA"; }
            progress.enabled = waiting && fraction > 0f;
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
            var body = HappyHerdGame.Make("Body", VisitorSprite(v.quest.bodyColor), 1, parent);
            timer = HappyHerdGame.Make("Timer", null, 2, parent).GetComponent<SpriteRenderer>();
            progress = HappyHerdGame.Make("Progress", null, 3, parent).GetComponent<SpriteRenderer>();
            parts = new[] { ground.GetComponent<SpriteRenderer>(), body.GetComponent<SpriteRenderer>() };
        }
    }
}
