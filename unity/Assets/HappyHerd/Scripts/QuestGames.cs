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
        /// <summary>Which of the chef's vegetables it is, and where it has just hopped away from.</summary>
        public int kind;
        public Vector2 from;
    }

    /// <summary>
    /// Visitors whose task is a little game on the field, played by walking and Oinking:
    /// <list type="bullet">
    /// <item>LeadCamera: they follow her; she leads their camera to the crates. While a farmer has seen her it stays hidden.</item>
    /// <item>OinkOnCue: a ring closes round them; an Oink while it is gold makes a picture. One Oink to a ring.</item>
    /// <item>Fetch: she picks up their dropped papers and brings them back. A farmer who grabs her makes her drop them.</item>
    /// <item>Tag: they run from her and she catches them. They dash off after each catch, and tire as she chases.</item>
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
            action == QuestAction.LeadCamera || action == QuestAction.OinkOnCue || action == QuestAction.Fetch
            || action == QuestAction.Tag || IsTownGame(action) || IsFarmGame(action) || IsForestGame(action);

        /// <summary>How many parts the waiting visitor's game has.</summary>
        public int QuestGameCount => CountOf(config, Visitor?.quest.action ?? QuestAction.Fetch);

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
            else if (IsTownGame(quest.action)) SetUpTownGame(Visitor);
            else if (IsFarmGame(quest.action)) SetUpFarmGame(Visitor);
            else if (IsForestGame(quest.action)) SetUpForestGame(Visitor);
        }

        /// <summary>An open spot away from the visitor and the other marks.</summary>
        Vector2 MarkSpot(Vector2 visitor)
        {
            float min = Edge + 14f, max = config.fieldSize - min;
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

        void UpdateGame(Visitor v, float dt, Vector2 direction)
        {
            if (!v.Arrived || v.intro < config.questIntroSeconds) return;
            if (v.quest.action == QuestAction.LeadCamera) LeadCamera(v, dt);
            else if (v.quest.action == QuestAction.OinkOnCue) TurnCue(v, dt);
            else if (v.quest.action == QuestAction.Fetch) Fetch(v);
            else if (v.quest.action == QuestAction.Tag) Tag(v, dt);
            else if (IsFarmGame(v.quest.action)) UpdateFarmGame(v, dt);
            else if (IsForestGame(v.quest.action)) UpdateForestGame(v, dt);
            else UpdateTownGame(v, dt, direction);
        }

        void StepDone(Visitor v, Vector2 at, int by = 1)
        {
            v.count += by;
            QuestStep?.Invoke(at, v.count);
            if (v.count >= QuestGameCount) Succeed();
            else Shout($"{(v.quest.action == QuestAction.Tag ? "Got them! " : "")}{v.count} of {QuestGameCount}", PopKind.Good);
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

        // ---- Tag ----

        /// <summary>The child is here to play: no new farmer or butcher comes until the game is over.</summary>
        public bool Playing => Waiting && Visitor.quest.action == QuestAction.Tag;

        void Tag(Visitor v, float dt)
        {
            float gap = DistanceTo(v);
            if (!v.safe && gap <= config.tagReach)
            {
                v.run = Vector2.zero;
                v.pause = config.tagPauseSeconds;
                v.chased = 0f;
                v.safe = true;
                StepDone(v, v.position);
                return;
            }
            if (v.pause > 0f)
            {
                v.run = Vector2.zero;
                v.pause -= dt;
                // Just caught: off they dash, and can't be caught again until they have a start.
                if (v.pause <= 0f && v.safe) v.dash = config.tagDashSeconds;
                return;
            }
            if (v.dash > 0f) { v.dash -= dt; if (v.dash <= 0f) v.safe = false; }
            else if (gap > config.tagShyRange) { v.run = Vector2.zero; return; }   // they wait for her, hopping
            else v.chased += dt;

            float speed = v.dash > 0f ? config.tagDashSpeed
                : config.tagSpeed * Mathf.Max(config.tagTiredest, 1f - config.tagTiring * v.chased);
            if (IsMud(v.position)) speed *= config.mudSpeed;
            v.run = TagWay(v) * speed;
            v.position = v.target = Map.Slide(v.position, v.position + v.run * dt, Body);
        }

        /// <summary>Which way the child runs: away from her, not into a wall, and curving off before the corners.</summary>
        Vector2 TagWay(Visitor v)
        {
            const float ahead = 55f;
            float min = config.fenceMargin + 6f, max = config.fieldSize - config.fenceMargin - 6f;
            float Outside(Vector2 p) => Mathf.Max(0f, min - p.x) + Mathf.Max(0f, p.x - max) + Mathf.Max(0f, min - p.y) + Mathf.Max(0f, p.y - max);
            // A rock or a wall can leave them standing by the fence: then every way that leads back in will do.
            float now = Outside(v.position);
            var middle = Vector2.one * (config.fieldSize / 2f);
            var going = v.run.sqrMagnitude > 0f ? v.run.normalized : Vector2.zero;
            var best = Vector2.zero;
            float most = float.NegativeInfinity;
            for (int i = 0; i < 24; i++)
            {
                float angle = i / 24f * Mathf.PI * 2f;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var next = v.position + way * 12f;
                float outside = Outside(next);
                if (outside > 0f && outside >= now || !Map.Fits(next, Body)) continue;
                // Only as far as this way is open: a rock across it makes it a poor one.
                float open = 12f;
                while (open < ahead && Map.Fits(v.position + way * Mathf.Min(ahead, open + 10f), Body)) open += 10f;
                var there = v.position + way * Mathf.Min(ahead, open);
                there = new Vector2(Mathf.Clamp(there.x, min, max), Mathf.Clamp(there.y, min, max));
                float score = (there - PlayerPosition).magnitude - (there - middle).magnitude * 0.18f + Vector2.Dot(way, going) * 14f;
                if (score > most) { most = score; best = way; }
            }
            return best;
        }

        /// <summary>An Oink near the child makes them stop and giggle for a moment: easy to catch.</summary>
        void Giggle(Visitor v)
        {
            if (!v.Arrived || v.safe || DistanceTo(v) > Reach(QuestAction.Blast)) return;
            v.pause = config.tagGiggleSeconds;
            Popped?.Invoke(new Pop { text = "Hee hee!", kind = PopKind.Good, at = v.position - new Vector2(0f, 30f) });
        }

        /// <summary>Where the arrow beside her points: the next mark of a game, or the visitor.</summary>
        public Vector2? NextGoal
        {
            get
            {
                if (!Waiting) return null;
                if (Visitor.quest.action == QuestAction.OinkOnCue || !IsGame(Visitor.quest.action) || !Visitor.Arrived) return Visitor.position;
                if (IsTownGame(Visitor.quest.action)) return TownGoal(Visitor);
                if (IsFarmGame(Visitor.quest.action)) return FarmGoal(Visitor);
                if (IsForestGame(Visitor.quest.action)) return ForestGoal(Visitor);
                Vector2? next = null;
                foreach (var mark in marks)
                    if (!mark.done && (next == null || (mark.position - PlayerPosition).sqrMagnitude < (next.Value - PlayerPosition).sqrMagnitude)) next = mark.position;
                return next ?? Visitor.position;
            }
        }
    }
}
