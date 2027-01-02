using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Town's visitors and their little games on its street, each about what its visitor is there for:
    /// <list type="bullet">
    /// <item>Race (the tech founder): their little robot runs round two shops, past four flags. She has to be faster; if it wins they go again.</item>
    /// <item>Sniff (the lawyer): three hidden files. Her nose leaves a trail: blue is cold, red is hot.</item>
    /// <item>Votes (the ballot organizer): everyone on the street she walks up to gives a vote.</item>
    /// <item>WalkAlong (the exec): they walk past three shops as long as she is beside them, and think aloud.</item>
    /// <item>Posters (the politician): she pulls three hunters' posters off the shops, by standing at each for a moment.</item>
    /// <item>Creep (the hesitating butcher): she creeps closer while his eyes are shut and keeps still while they are open.</item>
    /// </list>
    /// </summary>
    public partial class HerdSim
    {
        static bool IsTownGame(QuestAction action) => action >= QuestAction.Race && action <= QuestAction.Creep;

        /// <summary>How many parts a visitor's game has.</summary>
        public static int CountOf(GameConfig config, QuestAction action) => action switch
        {
            QuestAction.Race => 4,
            QuestAction.Votes => config.votesNeeded,
            QuestAction.Creep => 1,
            QuestAction.Guide => 1,
            QuestAction.Drawing => 1,
            _ => config.questGameCount,
        };

        void SetUpTownGame(Visitor v)
        {
            var built = Shops;   // the street is set up by now, whatever came first
            foreach (var person in townspeople) (person.voted, person.vote) = (false, 0f);
            var action = v.quest.action;
            if (action == QuestAction.Race) SetUpRace(v);
            else if (action == QuestAction.Sniff)
                for (int i = 0; i < config.questGameCount; i++) marks.Add(new QuestMark { position = FileSpot() });
            else if (action == QuestAction.WalkAlong) SetUpWalk(v);
            else if (action == QuestAction.Posters) SetUpPosters();
            else if (action == QuestAction.Creep)
            {
                // Far enough away that there is something to creep up to.
                for (int tries = 0; tries < 40 && (DistanceTo(v) < config.creepRange + 20f || OutOfSight(v.position)); tries++)
                    v.position = v.target = Map.NearestOpen(RandomVisitorPoint(), Body);
                v.eyesFor = config.eyesShutSeconds.y;
            }
        }

        void UpdateTownGame(Visitor v, float dt, Vector2 direction)
        {
            switch (v.quest.action)
            {
                case QuestAction.Race: Race(v, dt); break;
                case QuestAction.Sniff: Sniff(v, dt); break;
                case QuestAction.Votes: Votes(v, dt); break;
                case QuestAction.WalkAlong: WalkAlong(v, dt); break;
                case QuestAction.Posters: PullPosters(v, dt); break;
                case QuestAction.Creep: Creep(v, dt, direction); break;
            }
        }

        // ---- Race the robot ----

        /// <summary>Where the founder's little robot is, and whether the race is on.</summary>
        public Vector2 Robot { get; private set; }
        public bool Racing { get; private set; }
        int robotNext;
        Vector2 raceStart;

        void SetUpRace(Visitor v)
        {
            float min = config.fenceMargin + 16f, max = config.fieldSize - min;
            // Round two shops that stand side by side: the lane behind them, an alley, the street and another alley.
            var box = Rect.MinMaxRect(130f, 130f, 350f, 300f);
            if (shops.Count >= 2)
            {
                float y = 0f;
                foreach (var shop in shops) y = Mathf.Max(y, shop.corner.y);   // the lower row
                var row = shops.FindAll(s => s.corner.y == y);
                row.Sort((a, b) => a.corner.x.CompareTo(b.corner.x));
                int first = row.Count > 2 && Next() < 0.5f ? 1 : 0;
                Shop a = row[first], b = row[Mathf.Min(first + 1, row.Count - 1)];
                box = Rect.MinMaxRect(a.corner.x - 15f, a.corner.y - 14f, b.corner.x + b.width + 15f, a.front + 22f);
            }
            var corners = new List<Vector2> { new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin), new Vector2(box.xMax, box.yMax), new Vector2(box.xMin, box.yMax) };
            if (Next() < 0.5f) corners.Reverse();
            int start = 0;
            for (int i = 0; i < 4; i++)
            {
                corners[i] = Map.NearestOpen(new Vector2(Mathf.Clamp(corners[i].x, min, max), Mathf.Clamp(corners[i].y, min, max)), Body);
                if (corners[i].y > corners[start].y) start = i;   // from the street, where there is room
            }
            raceStart = Robot = corners[start];
            for (int i = 1; i <= 4; i++) marks.Add(new QuestMark { position = corners[(start + i) % 4] });
            v.position = v.target = Map.NearestOpen(raceStart + new Vector2(raceStart.x < config.fieldSize / 2f ? 34f : -34f, 42f), Body);
            Racing = false;
        }

        void Race(Visitor v, float dt)
        {
            if (!Racing)
            {
                if ((PlayerPosition - raceStart).magnitude > config.playerRadius + 16f) return;
                Racing = true;
                robotNext = 0;
                Shout("Go!", PopKind.Good);
                return;
            }
            var to = marks[robotNext].position - Robot;
            float step = config.robotSpeed * dt;
            if (to.magnitude > step) Robot += to.normalized * step;
            else
            {
                Robot = marks[robotNext].position;
                if (++robotNext >= marks.Count)
                {
                    // It was faster: everything back, and another try.
                    Racing = false;
                    v.count = 0;
                    foreach (var mark in marks) mark.done = false;
                    Robot = raceStart;
                    Shout("The robot won! Again!", PopKind.Bad);
                    return;
                }
            }
            var next = marks[Mathf.Min(v.count, marks.Count - 1)];
            if ((PlayerPosition - next.position).magnitude > config.playerRadius + 16f) return;
            next.done = true;
            StepDone(v, next.position);
        }

        // ---- Sniff out the files ----

        /// <summary>How near the closest hidden file is, the way she would walk there: 0 cold, 1 right under her nose.</summary>
        public float Scent { get; private set; }

        /// <summary>Whether a corner of this hidden file peeks out: she is right beside it.</summary>
        public bool Peeks(QuestMark mark) => !mark.done && (mark.position - PlayerPosition).magnitude <= config.filePeek && Map.Clear(PlayerPosition, mark.position);

        float Smell()
        {
            float near = float.MaxValue;
            foreach (var mark in marks)
            {
                if (!mark.done) near = Mathf.Min(near, Map.Walk(PlayerPosition, mark.position));   // round the houses, so red never means a wall
            }
            return Mathf.Clamp01(1f - (near - config.sniffReach) / config.scentRange);
        }

        /// <summary>A place for a file: out on the street, not in the lanes behind the shops or under a hedge.</summary>
        Vector2 FileSpot()
        {
            var spot = MarkSpot(PlayerPosition);
            for (int tries = 0; tries < 40 && shops.Count > 0 && (Covered(spot) || !shops.Exists(s => spot.y > s.front + 14f && spot.y < s.front + 78f)); tries++) spot = MarkSpot(PlayerPosition);
            return spot;
        }

        void Sniff(Visitor v, float dt)
        {
            foreach (var mark in marks)
            {
                if (mark.done || (mark.position - PlayerPosition).magnitude > config.sniffReach) continue;
                mark.done = true;
                v.band = 0;
                v.pause = 1f;
                StepDone(v, mark.position);
                return;
            }
            v.pause -= dt;
            float scent = Scent = Smell();
            int band = scent > 0.85f ? 2 : scent > 0.65f ? 1 : 0;
            if (band == v.band || v.pause > 0f) return;
            Shout(band > v.band ? band == 2 ? "Hot!" : "Warmer..." : "Colder...", band > v.band ? PopKind.Good : PopKind.Plain);
            v.band = band;
            v.pause = 1f;
        }

        // ---- Win votes ----

        void Votes(Visitor v, float dt)
        {
            var near = NearestVoter;   // one at a time
            if (near == null || (near.position - PlayerPosition).magnitude > config.voteReach) return;
            near.listens = Mathf.Max(near.listens, 0.25f);   // they stop and look at her
            near.vote += dt / Mathf.Max(0.05f, config.voteSeconds);
            if (near.vote < 1f) return;
            near.voted = true;
            StepDone(v, near.position - new Vector2(0f, 20f));
        }

        Townsperson NearestVoter
        {
            get
            {
                Townsperson nearest = null;
                foreach (var person in townspeople)
                    if (!person.voted && !person.gone && person.age >= 0.5f && (nearest == null || (person.position - PlayerPosition).sqrMagnitude < (nearest.position - PlayerPosition).sqrMagnitude)) nearest = person;
                return nearest;
            }
        }

        // ---- Walk beside them ----

        void SetUpWalk(Visitor v)
        {
            float min = config.fenceMargin + 20f, max = config.fieldSize - min;
            var stops = new List<Vector2>();
            if (shops.Count > 0)
            {
                // Along one of the two rows of shops, in front of their counters.
                float y = shops[(int)(Next() * shops.Count) % shops.Count].corner.y;
                foreach (var shop in shops) if (shop.corner.y == y) stops.Add(new Vector2(shop.corner.x + shop.width / 2f, shop.front + 32f));
            }
            else for (int i = 0; i < config.questGameCount; i++) stops.Add(new Vector2(130f + i * 100f, v.position.y));
            stops.Sort((a, b) => a.x.CompareTo(b.x));
            bool back = Next() < 0.5f;
            if (stops.Count > 0 && OnTheWay(stops[stops.Count - 1] + new Vector2(70f, 0f), 60f, 90f)) back = false;   // not from under the signpost
            if (back) stops.Reverse();
            while (stops.Count > config.questGameCount) stops.RemoveAt(stops.Count - 1);
            foreach (var stop in stops) marks.Add(new QuestMark { position = Map.NearestOpen(stop, Body) });
            float way = stops.Count > 1 ? Mathf.Sign(stops[1].x - stops[0].x) : 1f;
            v.position = v.target = Map.NearestOpen(new Vector2(Mathf.Clamp(stops[0].x - way * 70f, min, max), stops[0].y), Body);
        }

        void WalkAlong(Visitor v, float dt)
        {
            v.run = Vector2.zero;
            if (v.pause > 0f)
            {
                // They stand in front of a shop and think.
                v.pause -= dt;
                if (v.pause > 0f) return;
                var seen = marks[Mathf.Min(v.count, marks.Count - 1)];
                seen.done = true;
                StepDone(v, seen.position);
                return;
            }
            if (DistanceTo(v) > Reach(QuestAction.WalkAlong)) return;   // they wait for her
            var goal = marks[Mathf.Min(v.count, marks.Count - 1)].position;
            var to = goal - v.position;
            float step = config.walkAlongSpeed * dt;
            if (to.magnitude > step)
            {
                v.run = Map.Toward(v.position, goal) * config.walkAlongSpeed;
                v.position = v.target = Map.Slide(v.position, v.position + v.run * dt, Body);
                return;
            }
            v.position = v.target = goal;
            v.pause = config.thinkSeconds;
            bool kind = false;
            foreach (var shop in shops)
                if (shop.settings.plant && Mathf.Abs(shop.corner.x + shop.width / 2f - goal.x) < 20f && goal.y > shop.front && goal.y < shop.front + 60f) kind = true;
            string thought = kind ? "People smile here." : v.count == 0 ? "So many parcels..." : v.count == 1 ? "Each one was someone." : "We can do better.";
            Popped?.Invoke(new Pop { text = thought, kind = PopKind.Plain, at = v.position - new Vector2(0f, 46f) });
        }

        // ---- Pull down the posters ----

        /// <summary>How far a poster hangs above the spot where she stands to pull it down.</summary>
        public const float PosterUp = 34f;

        void SetUpPosters()
        {
            var spots = new List<Vector2>();
            foreach (var shop in shops) spots.Add(new Vector2(shop.corner.x + shop.width - 7f, shop.front + 14f));
            while (spots.Count < config.questGameCount) spots.Add(MarkSpot(PlayerPosition));
            while (marks.Count < config.questGameCount)
            {
                int i = (int)(Next() * spots.Count) % spots.Count;
                marks.Add(new QuestMark { position = Map.NearestOpen(spots[i], Body) });
                spots.RemoveAt(i);
            }
        }

        void PullPosters(Visitor v, float dt)
        {
            foreach (var mark in marks)
            {
                if (mark.done) continue;
                bool at = (mark.position - PlayerPosition).magnitude <= config.posterReach;
                mark.progress = Mathf.Max(0f, mark.progress + (at ? dt : -dt) / Mathf.Max(0.05f, config.posterSeconds));
                if (mark.progress < 1f) continue;
                mark.done = true;
                StepDone(v, mark.position - new Vector2(0f, PosterUp));
                return;
            }
        }

        // ---- Creep up on the butcher ----

        /// <summary>He has his eyes open: she must keep still. They flutter for a moment before.</summary>
        public bool EyesOpen => Waiting && Visitor.quest.action == QuestAction.Creep && Visitor.eyes == 2;
        public bool EyesFlutter => Waiting && Visitor.quest.action == QuestAction.Creep && Visitor.eyes == 1;

        /// <summary>Near him she goes on tiptoe, unless a hunter is after her.</summary>
        public bool Tiptoe
        {
            get
            {
                if (!Waiting || Visitor.quest.action != QuestAction.Creep || !Visitor.Arrived || DistanceTo(Visitor) > config.creepRange) return false;
                foreach (var butcher in butchers) if (butcher.state == HunterState.Chasing) return false;
                return true;
            }
        }

        void Creep(Visitor v, float dt, Vector2 direction)
        {
            v.eyesFor -= dt;
            if (v.eyesFor <= 0f)
            {
                v.eyes = (v.eyes + 1) % 3;
                v.eyesFor = v.eyes == 0 ? Mathf.Lerp(config.eyesShutSeconds.x, config.eyesShutSeconds.y, Next()) : v.eyes == 1 ? config.eyesFlutterSeconds : config.eyesOpenSeconds;
            }
            float gap = DistanceTo(v);
            if (gap <= config.creepReach) { StepDone(v, v.position); return; }
            // A finger needs a moment to let go.
            bool moving = direction.sqrMagnitude > 0.01f && CrateStage == CrateStage.None;
            if (v.eyes != 2 || !moving || gap > config.creepRange || config.eyesOpenSeconds - v.eyesFor < config.freezeGrace) return;
            Shout("He saw you move!", PopKind.Bad);
            var away = (v.position - PlayerPosition).normalized * config.creepBack;
            for (int i = 0; i < 6; i++) v.position = Map.Slide(v.position, v.position + away / 6f, Body);
            v.target = v.position;
            v.eyes = 0;
            v.eyesFor = config.eyesShutSeconds.x;
        }

        /// <summary>Where the arrow points in the Town's games; null when only her nose can tell.</summary>
        Vector2? TownGoal(Visitor v)
        {
            switch (v.quest.action)
            {
                case QuestAction.Sniff: return null;
                case QuestAction.Race: return Racing ? marks[Mathf.Min(v.count, marks.Count - 1)].position : raceStart;
                case QuestAction.Votes: return NearestVoter?.position ?? v.position;
                case QuestAction.WalkAlong:
                case QuestAction.Creep: return v.position;
            }
            Vector2? next = null;
            foreach (var mark in marks)
                if (!mark.done && (next == null || (mark.position - PlayerPosition).sqrMagnitude < (next.Value - PlayerPosition).sqrMagnitude)) next = mark.position;
            return next ?? v.position;
        }
    }
}
