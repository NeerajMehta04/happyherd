using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the visitors' games: a camera badge over each crate to film, the ring that closes round the journalist,
    /// the papers on the floor and the ones she carries, and a row of dots for how many are done.
    /// </summary>
    public partial class QuestGameViews : MonoBehaviour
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
            if (robot != null) robot.enabled = robotShadow.enabled = false;
            ClearFarm();
            ClearForest();
            foreach (var s in slips) s.enabled = false;
            foreach (var s in scents) s.look.enabled = false;
        }

        SpriteRenderer robot, robotShadow;
        readonly List<SpriteRenderer> slips = new List<SpriteRenderer>();
        /// <summary>The trail her nose leaves while she looks for the lawyer's files: where, how warm, and since when.</summary>
        class Scented { public SpriteRenderer look; public Vector2 at; public float warm, since = -100f; }
        readonly List<Scented> scents = new List<Scented>();
        int scentNext;
        Vector2 scentLast;
        const float ScentSeconds = 3f;
        Sprite poster;

        /// <summary>Cold blue, warm gold, hot red.</summary>
        public static Color Warmth(float scent) => scent < 0.7f
            ? Color.Lerp(Painter.Hex("#3E9BE6"), Painter.Hex("#FFC02E"), (scent - 0.35f) / 0.35f)
            : Color.Lerp(Painter.Hex("#FFC02E"), Painter.Hex("#F0402E"), (scent - 0.7f) / 0.2f);

        /// <summary>A flag, a file, a stop or a poster of the Town's games.</summary>
        void SyncTownMark(HerdSim sim, Visitor v, MarkView view, QuestMark mark, int i, float bob)
        {
            view.icon.color = view.back.color = Color.white;
            if (v.quest.action == QuestAction.Posters)
            {
                var at = mark.position - new Vector2(0f, HerdSim.PosterUp);
                if (mark.done) { view.back.sprite = QuestGameArt.Tick(); Put(view.back, at, 0.9f); return; }
                view.icon.sprite = poster != null ? poster : poster = PlaceArt.Poster(sim.Place, HappyHerdGame.PixelsPerUnit);
                // It trembles and peels while she pulls at it.
                Put(view.icon, at, 1.15f + 0.05f * Mathf.Sin(Time.time * 4f + i));
                view.icon.transform.rotation = Quaternion.Euler(0f, 0f, mark.progress > 0f ? Mathf.Sin(Time.time * 40f) * 4f - mark.progress * 18f : 0f);
                if (mark.progress <= 0f) return;
                view.ring.sprite = HunterArt.Ring(18, mark.progress, Painter.Hex("#34D399"), HappyHerdGame.PixelsPerUnit);
                Put(view.ring, at);
                return;
            }
            view.icon.transform.rotation = Quaternion.identity;
            if (v.quest.action == QuestAction.Race)
            {
                bool next = i == v.count && sim.Racing;
                if (mark.done) { view.back.sprite = QuestGameArt.Tick(); Put(view.back, mark.position, 0.8f); return; }
                view.icon.sprite = QuestGameArt.Flag();
                view.icon.color = new Color(1f, 1f, 1f, next ? 1f : 0.6f);
                Put(view.icon, mark.position + new Vector2(6f, -12f + (next ? bob * 1.6f : 0f)), next ? 1.3f : 0.9f);
                return;
            }
            if (!mark.done && v.quest.action == QuestAction.Sniff)
            {
                if (!sim.Peeks(mark)) return;   // hidden: only her nose can tell
                view.icon.sprite = QuestGameArt.Paper();
                view.icon.color = new Color(1f, 1f, 1f, 0.75f);
                Put(view.icon, mark.position, 0.85f);
                view.icon.transform.rotation = Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(Time.time * 11f));
                return;
            }
            if (mark.done)
            {
                if (v.quest.action == QuestAction.Sniff) { view.icon.sprite = QuestGameArt.Paper(); Put(view.icon, mark.position, 1.2f); return; }
                view.back.sprite = QuestGameArt.Tick();
                Put(view.back, mark.position + new Vector2(0f, 6f), 0.7f);
            }
        }

        void SyncTownGame(HerdSim sim, QuestAction action)
        {
            if (action == QuestAction.Race)
            {
                if (robot == null)
                {
                    robotShadow = Piece("Robot Shadow", PlaceholderArt.Shadow(11, 4, HappyHerdGame.PixelsPerUnit), 8);
                    robot = Piece("Robot", QuestGameArt.Robot(), 9);
                }
                float hop = sim.Racing ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 2f : Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 5f;
                Put(robotShadow, sim.Robot + new Vector2(0f, 14f));
                Put(robot, sim.Robot - new Vector2(0f, hop), sim.Racing ? 1.15f : 1.3f);
            }
            else if (action == QuestAction.Votes)
            {
                int i = 0;
                foreach (var person in sim.Townspeople)
                {
                    if (person.gone) continue;
                    if (i == slips.Count) slips.Add(Piece("Vote", null, Order));
                    var slip = slips[i++];
                    slip.sprite = person.voted ? QuestGameArt.Tick() : QuestGameArt.Vote();
                    bool now = !person.voted && person.vote > 0f && person.listens > 0f;   // filling in their slip
                    slip.color = new Color(1f, 1f, 1f, Mathf.Clamp01(person.age * 2f));
                    Put(slip, person.position - new Vector2(0f, 38f + (person.voted ? 0f : 2f * Mathf.Sin(Time.time * 4f + i))), person.voted ? 0.7f : now ? 1.15f + 0.45f * person.vote : 0.95f);
                }
            }
            else if (action == QuestAction.Sniff)
            {
                if ((sim.PlayerPosition - scentLast).magnitude > 13f)
                {
                    scentLast = sim.PlayerPosition;
                    if (scents.Count < 30) scents.Add(new Scented { look = Piece("Scent", QuestGameArt.Dot(), 6) });
                    var one = scents[scentNext++ % scents.Count];
                    (one.at, one.warm, one.since) = (sim.PlayerPosition + new Vector2(0f, 12f), sim.Scent, Time.time);
                }
                foreach (var one in scents)
                {
                    float old = (Time.time - one.since) / ScentSeconds;
                    if (old >= 1f) continue;
                    var colour = Warmth(one.warm);
                    colour.a = 1f - old * old;
                    one.look.color = colour;
                    Put(one.look, one.at, 1.1f + one.warm * 0.8f);
                }
                // And her snout glows with it.
                target.color = Warmth(sim.Scent);
                Put(target, sim.PlayerPosition, 0.72f + (0.05f + 0.07f * sim.Scent) * Mathf.Sin(Time.time * (4f + 12f * sim.Scent)));
            }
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
                if (action == QuestAction.Recipe) { SyncFarmMark(mark, view, bob); continue; }
                (view.back.sortingOrder, view.icon.sortingOrder) = (Order, Order + 1);
                if (HerdSim.IsForestGame(action)) continue;   // drawn all together below
                if (action >= QuestAction.Race) { SyncTownMark(sim, v, view, mark, i, bob); continue; }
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

            if (HerdSim.IsForestGame(action)) SyncForestGame(sim, v);
            else if (action >= QuestAction.Photos) SyncFarmGame(sim, v);
            else SyncTownGame(sim, action);

            for (int i = 0; i < v.carrying; i++)
            {
                if (i == carried.Count) carried.Add(Piece("Carried", QuestGameArt.Paper(), Order));
                Put(carried[i], sim.PlayerPosition + new Vector2(24f + i * 5f, -26f - i * 4f), 0.9f);
            }

            // The scientist's dots are the lights of the pattern instead.
            for (int i = 0; sim.QuestGameCount > 1 && action != QuestAction.Lights && i < sim.QuestGameCount; i++)
            {
                if (i == dots.Count) dots.Add(Piece("Dot", QuestGameArt.Dot(), Order + 1));
                dots[i].color = i < v.count ? Painter.Hex("#34D399") : Painter.Hex("#FFFAF0");
                Put(dots[i], v.position + new Vector2((i - (sim.QuestGameCount - 1) / 2f) * 13f, action == QuestAction.Buckets ? 96f : 30f), i < v.count ? 1.15f : 0.9f);
            }
        }
    }
}
