using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A spot a visitor's game is played at: a crate to film, or a paper to pick up.</summary>
    public class QuestMark
    {
        public Vector2 position;
        public bool done;
        /// <summary>How far it has got (a crate being filmed), 0 to 1.</summary>
        public float progress;
    }

    /// <summary>
    /// Visitors whose task is a little game on the field, played by walking and Oinking:
    /// <list type="bullet">
    /// <item>LeadCamera: they follow her; she leads their camera to the crates. While a farmer has seen her it stays hidden.</item>
    /// <item>OinkOnCue: a ring closes round them; an Oink while it is gold makes a picture. One Oink to a ring.</item>
    /// <item>Fetch: she picks up their dropped papers and brings them back. A farmer who grabs her makes her drop them.</item>
    /// </list>
    /// Each needs <c>questGameCount</c> of them, and the visitor waits <c>questGameSeconds</c>.
    /// </summary>
    public partial class HerdSim
    {
        readonly List<QuestMark> marks = new List<QuestMark>();
        public IReadOnlyList<QuestMark> Marks => marks;

        /// <summary>One part of a visitor's game is done: where, and how many so far.</summary>
        public event Action<Vector2, int> QuestStep;

        public static bool IsGame(QuestAction action) =>
            action == QuestAction.LeadCamera || action == QuestAction.OinkOnCue || action == QuestAction.Fetch;

        public int QuestGameCount => config.questGameCount;

        void SetUpGame(Quest quest, Vector2 at)
        {
            marks.Clear();
            if (quest.action == QuestAction.LeadCamera)
            {
                foreach (var crate in CratedSows) marks.Add(new QuestMark { position = crate.centre });
                // A place with too few crates: other spots to film.
                while (marks.Count < config.questGameCount) marks.Add(new QuestMark { position = MarkSpot(at) });
            }
            else if (quest.action == QuestAction.Fetch)
                for (int i = 0; i < config.questGameCount; i++) marks.Add(new QuestMark { position = MarkSpot(at) });
        }

        /// <summary>An open spot away from the visitor and the other marks.</summary>
        Vector2 MarkSpot(Vector2 visitor)
        {
            float min = config.fenceMargin + 14f, max = config.fieldSize - config.fenceMargin - 14f;
            var best = visitor;
            float bestGap = -1f;
            for (int tries = 0; tries < 16; tries++)
            {
                var spot = Map.RandomPoint(Next, min, max, Body);
                float gap = (spot - visitor).magnitude;
                foreach (var mark in marks) gap = Mathf.Min(gap, (spot - mark.position).magnitude);
                if (gap > bestGap) { bestGap = gap; best = spot; }
                if (gap >= 110f) break;
            }
            return best;
        }

        /// <summary>In a new place the marks are put where she can reach them.</summary>
        void MoveMarks()
        {
            foreach (var mark in marks) mark.position = Inside(mark.position, 14f);
        }

        void UpdateGame(Visitor v, float dt)
        {
            if (!v.Arrived || v.intro < config.questIntroSeconds) return;
            if (v.quest.action == QuestAction.LeadCamera) LeadCamera(v, dt);
            else if (v.quest.action == QuestAction.OinkOnCue) TurnCue(v, dt);
            else if (v.quest.action == QuestAction.Fetch) Fetch(v);
        }

        void StepDone(Visitor v, Vector2 at, int by = 1)
        {
            v.count += by;
            QuestStep?.Invoke(at, v.count);
            if (v.count >= config.questGameCount) Succeed();
            else Shout($"{v.count} of {config.questGameCount}", PopKind.Good);
        }

        // ---- Lead the camera ----

        /// <summary>A farmer has seen her, so the camera stays hidden.</summary>
        public bool CameraHidden
        {
            get
            {
                foreach (var farmer in farmers) if (farmer.state == HunterState.Chasing) return true;
                return false;
            }
        }

        void LeadCamera(Visitor v, float dt)
        {
            // They keep a few steps behind her, round any walls.
            if ((PlayerPosition - v.position).magnitude > 36f)
            {
                var way = Map.Toward(v.position, PlayerPosition);
                v.position = Map.Slide(v.position, v.position + way * (config.playerSpeed * 0.95f * dt), Body);
                v.target = v.position;
            }
            if (CameraHidden) return;
            QuestMark nearest = null;
            foreach (var mark in marks)
                if (!mark.done && (mark.position - v.position).magnitude <= config.filmReach
                    && (nearest == null || (mark.position - v.position).sqrMagnitude < (nearest.position - v.position).sqrMagnitude)) nearest = mark;
            if (nearest == null) return;
            nearest.progress += dt / Mathf.Max(0.05f, config.filmSeconds);
            if (nearest.progress < 1f) return;
            nearest.done = true;
            StepDone(v, nearest.position);
        }

        // ---- Oink on cue ----

        /// <summary>How far the ring has closed: 0 wide open, 1 shut on its mark (and it stays there till the next).</summary>
        public float CueClosed => Visitor == null ? 0f : Mathf.Clamp01(Visitor.cue / config.cueCloseSeconds);

        /// <summary>The ring is gold: an Oink now makes the picture.</summary>
        public bool CueGold => Waiting && Visitor.quest.action == QuestAction.OinkOnCue && !Visitor.cueSpent
            && Mathf.Abs(Visitor.cue - config.cueCloseSeconds) <= config.cueWindow / 2f;

        /// <summary>Her Oinks belong to the visitor's game now: they need no recharge.</summary>
        public bool CueAsks => Waiting && Visitor.quest.action == QuestAction.OinkOnCue && Visitor.Arrived
            && Visitor.intro >= config.questIntroSeconds && InReach && CrateStage == CrateStage.None;

        void TurnCue(Visitor v, float dt)
        {
            v.cue += dt;
            if (v.cue < config.cueCloseSeconds + config.cueWindow / 2f + config.cueRestSeconds) return;
            v.cue = 0f;
            v.cueSpent = false;
        }

        /// <summary>An Oink during the ring game: a picture when the ring is gold, else this ring is missed.</summary>
        bool OinkOnCue()
        {
            var v = Visitor;
            if (v.cueSpent) return false;
            bool gold = CueGold;
            v.cueSpent = true;
            Blasted?.Invoke();
            foreach (var butcher in butchers) Scare(butcher);
            foreach (var farmer in farmers) if (Scare(farmer)) farmer.blasted = true;
            if (gold) StepDone(v, v.position);
            else Shout(v.cue < config.cueCloseSeconds ? "Too soon!" : "Too late!");
            return true;
        }

        // ---- Fetch the papers ----

        void Fetch(Visitor v)
        {
            foreach (var mark in marks)
            {
                if (mark.done || (mark.position - PlayerPosition).magnitude > config.playerRadius + 13f) continue;
                mark.done = true;
                v.carrying++;
                Shout("Got one!", PopKind.Good);
            }
            if (v.carrying == 0 || DistanceTo(v) >= Reach(QuestAction.Fetch)) return;
            int brought = v.carrying;
            v.carrying = 0;
            StepDone(v, v.position, brought);
        }

        /// <summary>A farmer grabs her: the papers she carries scatter where she is.</summary>
        void DropPapers()
        {
            if (!Waiting || Visitor.carrying == 0) return;
            foreach (var mark in marks)
            {
                if (!mark.done || Visitor.carrying == 0) continue;
                Visitor.carrying--;
                mark.done = false;
                float angle = Next() * Mathf.PI * 2f;
                mark.position = Inside(PlayerPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 55f, 14f);
            }
            Visitor.carrying = 0;
            Shout("Papers dropped!", PopKind.Bad);
        }

        /// <summary>Where the arrow beside her points: the next mark of a game, or the visitor.</summary>
        public Vector2? NextGoal
        {
            get
            {
                if (!Waiting) return null;
                if (Visitor.quest.action == QuestAction.OinkOnCue || !IsGame(Visitor.quest.action) || !Visitor.Arrived) return Visitor.position;
                Vector2? next = null;
                foreach (var mark in marks)
                    if (!mark.done && (next == null || (mark.position - PlayerPosition).sqrMagnitude < (next.Value - PlayerPosition).sqrMagnitude)) next = mark.position;
                return next ?? Visitor.position;
            }
        }
    }
}
