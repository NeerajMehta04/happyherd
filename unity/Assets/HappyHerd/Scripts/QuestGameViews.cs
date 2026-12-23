using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the visitors' games: a camera badge over each crate to film, the ring that closes round the journalist,
    /// the papers on the floor and the ones she carries, and a row of dots for how many are done.
    /// </summary>
    public class QuestGameViews : MonoBehaviour
    {
        const int Order = 50;   // over the darkness, like the other cues, but under the bubble and its icon
        static readonly Color Gold = new Color(1f, 0.76f, 0.1f), Spent = new Color(0.62f, 0.6f, 0.58f, 0.7f);

        class MarkView { public SpriteRenderer back, icon, ring; }

        readonly List<MarkView> marks = new List<MarkView>();
        readonly List<SpriteRenderer> dots = new List<SpriteRenderer>(), carried = new List<SpriteRenderer>();
        SpriteRenderer target, closing;
        float fieldSize;

        public void Init(float size)
        {
            fieldSize = size;
            target = Piece("Cue Mark", QuestGameArt.CueRing(), Order);
            closing = Piece("Cue Ring", QuestGameArt.CueRing(), Order + 1);
        }

        SpriteRenderer Piece(string name, Sprite sprite, int order)
        {
            var r = HappyHerdGame.Make(name, sprite, order, transform).GetComponent<SpriteRenderer>();
            r.enabled = false;
            return r;
        }

        void Put(SpriteRenderer r, Vector2 at, float scale = 1f)
        {
            r.enabled = true;
            r.transform.position = HappyHerdGame.ToWorld(at, fieldSize);
            r.transform.localScale = Vector3.one * scale;
        }

        /// <summary>How big the closing ring is beside its mark: wide open at first, the same size when it is time.</summary>
        public static float RingScale(float closed) => Mathf.Lerp(2.9f, 1f, closed);

        public void Clear()
        {
            foreach (var m in marks) m.back.enabled = m.icon.enabled = m.ring.enabled = false;
            foreach (var d in dots) d.enabled = false;
            foreach (var c in carried) c.enabled = false;
            if (target != null) target.enabled = closing.enabled = false;
        }

        public void Sync(HerdSim sim)
        {
            Clear();
            var v = sim.Visitor;
            if (v == null || v.leaving || !v.Arrived || !HerdSim.IsGame(v.quest.action)) return;
            var action = v.quest.action;

            for (int i = 0; i < sim.Marks.Count; i++)
            {
                if (i == marks.Count)
                    marks.Add(new MarkView { back = Piece("Mark", null, Order), icon = Piece("Mark Icon", null, Order + 1), ring = Piece("Mark Ring", null, Order + 1) });
                var view = marks[i];
                var mark = sim.Marks[i];
                float bob = Mathf.Sin(Time.time * 3f + i * 1.3f) * 2f;
                if (action == QuestAction.Fetch)
                {
                    if (mark.done) continue;
                    view.icon.sprite = QuestGameArt.Paper();
                    view.icon.color = Color.white;
                    Put(view.icon, mark.position + new Vector2(0f, bob), 1.15f + 0.08f * Mathf.Sin(Time.time * 4f + i));
                    continue;
                }
                var at = mark.position + new Vector2(0f, -27f + (mark.done ? 0f : bob));
                view.back.sprite = mark.done ? QuestGameArt.Tick() : QuestGameArt.Badge();
                // While a farmer has seen her the camera is put away: the badges fade.
                float alpha = mark.done || !sim.CameraHidden ? 1f : 0.4f;
                view.back.color = view.icon.color = new Color(1f, 1f, 1f, alpha);
                Put(view.back, at);
                if (mark.done) continue;
                view.icon.sprite = QuestGameArt.Camera();
                Put(view.icon, at, 0.85f);
                if (mark.progress <= 0f) continue;
                view.ring.sprite = HunterArt.Ring(14, mark.progress, Painter.Hex("#34D399"), HappyHerdGame.PixelsPerUnit);
                Put(view.ring, at);
            }

            if (action == QuestAction.OinkOnCue)
            {
                bool gold = sim.CueGold;
                var colour = v.cueSpent ? Spent : gold ? Gold : Color.white;
                float pop = gold ? 1.08f + 0.05f * Mathf.Sin(Time.time * 30f) : 1f;
                target.color = v.cueSpent ? Spent : gold ? Gold : new Color(1f, 0.85f, 0.35f, 0.75f);
                closing.color = colour;
                Put(target, v.position + new Vector2(0f, -4f), pop);
                Put(closing, v.position + new Vector2(0f, -4f), RingScale(sim.CueClosed) * pop);
            }

            for (int i = 0; i < v.carrying; i++)
            {
                if (i == carried.Count) carried.Add(Piece("Carried", QuestGameArt.Paper(), Order));
                Put(carried[i], sim.PlayerPosition + new Vector2(24f + i * 5f, -26f - i * 4f), 0.9f);
            }

            for (int i = 0; i < sim.QuestGameCount; i++)
            {
                if (i == dots.Count) dots.Add(Piece("Dot", QuestGameArt.Dot(), Order + 1));
                dots[i].color = i < v.count ? Painter.Hex("#34D399") : Painter.Hex("#FFFAF0");
                Put(dots[i], v.position + new Vector2((i - (sim.QuestGameCount - 1) / 2f) * 13f, 30f), i < v.count ? 1.15f : 0.9f);
            }
        }
    }
}
