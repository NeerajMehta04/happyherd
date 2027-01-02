using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The little one who has lost her way: the sanctuary founder looks for her.</summary>
    public class LostPiglet
    {
        public Vector2 position, run;
        /// <summary>The sow has found her, so she follows.</summary>
        public bool found;
        /// <summary>She keeps still: a hunter is looking, or the sow is too far ahead.</summary>
        public bool scared, left;
        /// <summary>Seconds of courage an Oink has given her.</summary>
        public float brave;
        internal float told;
    }

    public enum LightPhase { Show, Repeat, Done, Wrong }

    /// <summary>
    /// The Forest's visitors and their little games under its trees:
    /// <list type="bullet">
    /// <item>Guide (the sanctuary founder): a piglet has lost her way. She follows the sow, but not into the river, and she keeps still while a hunter looks.</item>
    /// <item>Samples (the environmental lawyer): murky water from the farm drifts down the river; she wades in and fills three bottles.</item>
    /// <item>Lights (the scientist): four stones light up one after another, and she steps on them in the same order. Each round is one longer.</item>
    /// <item>Drawing (the children's author): she walks along a dotted line, and it becomes a heart round the old trees.</item>
    /// </list>
    /// </summary>
    public partial class HerdSim
    {
        public static bool IsForestGame(QuestAction action) => action >= QuestAction.Guide && action <= QuestAction.Drawing;

        void SetUpForestGame(Visitor v)
        {
            Piglet = null;
            if (v.quest.action == QuestAction.Guide) SetUpPiglet(v);
            else if (v.quest.action == QuestAction.Samples) SetUpRiver(v);
            else if (v.quest.action == QuestAction.Lights) SetUpLights(v);
            else SetUpDrawing(v);
        }

        void UpdateForestGame(Visitor v, float dt)
        {
            if (v.quest.action == QuestAction.Guide) Guide(v, dt);
            else if (v.quest.action == QuestAction.Samples) Samples(dt, v);
            else if (v.quest.action == QuestAction.Lights) Lights(v, dt);
            else DrawAlong(v, dt);
        }

        bool IsWater(Vector2 point) => Map.KindAt(point) == MapGrid.Water;

        // ---- Lead the piglet home ----

        /// <summary>The lost piglet of the sanctuary founder's game, or null.</summary>
        public LostPiglet Piglet { get; private set; }
        /// <summary>The same place with the river as a wall: the way a piglet sees it.</summary>
        MapGrid dry;

        void SetUpPiglet(Visitor v)
        {
            dry = new MapGrid((Place.map ?? "").Replace(MapGrid.Water, MapGrid.Wall), config.fieldSize);
            v.position = v.target = dry.NearestOpen(v.position, Body);
            var best = v.position;
            float bestMiss = float.MaxValue, min = Edge + 20f;
            for (int tries = 0; tries < 60 && bestMiss > 0f; tries++)
            {
                var spot = Map.RandomPoint(Next, min, config.fieldSize - min, Body);
                // In the open, some way from the founder, and not where the sow stands already.
                float way = dry.Walk(spot, v.position);
                float miss = Mathf.Max(config.pigletWay.x - way, way - config.pigletWay.y, 0f) + Mathf.Max(0f, 80f - (spot - PlayerPosition).magnitude)
                    + (Map.KindAt(spot) != MapGrid.Floor || OnTheWay(spot, 50f, 50f) ? 300f : 0f) + (dry.Steps(spot, v.position) < 0 ? 1000f : 0f);
                if (miss < bestMiss) { bestMiss = miss; best = spot; }
            }
            Piglet = new LostPiglet { position = best };
        }

        void Guide(Visitor v, float dt)
        {
            var p = Piglet;
            p.told -= dt;
            p.brave = Mathf.Max(0f, p.brave - dt);
            float gap = (PlayerPosition - p.position).magnitude;
            if (!p.found)
            {
                if (gap > config.pigletReach) return;
                p.found = true;
                Shout("Found her! Lead her home!", PopKind.Good);
                return;
            }
            if ((p.position - v.position).magnitude < Reach(QuestAction.Guide)) { p.run = Vector2.zero; StepDone(v, p.position); return; }

            bool hunted = false;
            foreach (var hunter in standHunters) hunted |= hunter.sees;
            p.scared = hunted && p.brave <= 0f;
            // She waits where she is until the sow comes back for her; an Oink calls her from further away.
            p.left = p.brave <= 0f && gap > (p.left ? config.pigletCall * 0.75f : config.pigletCall);
            if (p.scared || p.left)
            {
                p.run = Vector2.zero;
                Squeak(p, p.scared ? "Eek!" : "Wait for me!");
                return;
            }
            if (gap < 32f) { p.run = Vector2.zero; return; }
            float pace = p.brave > 0f ? config.pigletBraveSpeed : config.pigletSpeed;
            // The river is too deep for such short legs: she goes round by the log.
            bool deep = IsWater(PlayerPosition);
            var goal = deep ? dry.NearestOpen(PlayerPosition, Body) : PlayerPosition;
            var from = p.position;
            var left = goal - from;
            var to = left.magnitude < 6f ? from : dry.Slide(from, from + dry.Toward(from, goal) * Mathf.Min(left.magnitude, pace * dt), Body * 0.9f);
            p.run = (to - from) / Mathf.Max(0.001f, dt);
            p.position = to;
            if (deep) Squeak(p, "Too deep! Use the log!");
        }

        void Squeak(LostPiglet p, string says)
        {
            if (p.told > 0f) return;
            p.told = 3f;
            Popped?.Invoke(new Pop { text = says, kind = PopKind.Plain, at = p.position - new Vector2(0f, 24f) });
        }

        /// <summary>An Oink near her gives the piglet courage: she hurries to the sow, hunters or not.</summary>
        void Hearten()
        {
            if (Piglet == null || !Piglet.found || (Piglet.position - PlayerPosition).magnitude > BlastReach) return;
            Piglet.brave = config.pigletBraveSeconds;
            Piglet.told = 1f;
            Popped?.Invoke(new Pop { text = "Coming!", kind = PopKind.Good, at = Piglet.position - new Vector2(0f, 24f) });
        }

        // ---- Samples from the river ----

        /// <summary>The river's middle and its two ends, where the murky water comes in and goes out.</summary>
        public float RiverMiddle { get; private set; }
        public Vector2 RiverEnds { get; private set; }

        /// <summary>The river runs under the log here: nothing can be reached.</summary>
        public bool UnderTheLog(Vector2 point) => Map.KindAt(point) == MapGrid.Log;

        void SetUpRiver(Visitor v)
        {
            float top = float.MaxValue, bottom = 0f, left = float.MaxValue, right = 0f;
            foreach (var square in Map.SquaresOf(MapGrid.Water))
            {
                top = Mathf.Min(top, square.y * Map.cell);
                bottom = Mathf.Max(bottom, (square.y + 1) * Map.cell);
                left = Mathf.Min(left, square.x * Map.cell);
                right = Mathf.Max(right, (square.x + 1) * Map.cell);
            }
            if (bottom <= 0f) (top, bottom, left, right) = (config.fieldSize / 2f - 24f, config.fieldSize / 2f + 24f, Edge, config.fieldSize - Edge);   // a place without a river
            RiverMiddle = (top + bottom) / 2f;
            RiverEnds = new Vector2(left, right);
            int count = config.questGameCount;
            float first = Next();
            for (int i = 0; i < count; i++)
                marks.Add(new QuestMark { position = new Vector2(Mathf.Lerp(left, right, (first + i / (float)count) % 1f), RiverMiddle), kind = i });
            // The lawyer waits on the bank, in the open.
            float side = v.position.y < RiverMiddle ? top - 22f : bottom + 22f;
            var at = v.position;
            for (int tries = 0; tries < 40; tries++)
            {
                at = new Vector2(Mathf.Lerp(left + 24f, right - 24f, Next()), side);
                if (Map.Fits(at, Body) && Map.KindAt(at) == MapGrid.Floor && !Covered(at) && !OnTheWay(at, 70f, 70f) && !OutOfSight(at)) break;
            }
            v.position = v.target = Map.NearestOpen(at, Body);
        }

        void Samples(float dt, Visitor v)
        {
            QuestMark full = null;
            foreach (var mark in marks)
            {
                if (mark.done) continue;
                mark.position.x += config.murkSpeed * dt;
                // Out at one end, and more of it comes in at the other.
                if (mark.position.x > RiverEnds.y) mark.position.x = RiverEnds.x;
                bool at = IsWater(PlayerPosition) && !UnderTheLog(mark.position) && (mark.position - PlayerPosition).magnitude <= config.sampleReach;
                // What is in a bottle stays in it, so one that slips away under the log is filled up the next time.
                if (at) mark.progress += dt / Mathf.Max(0.05f, config.sampleSeconds);
                if (mark.progress >= 1f) full = mark;
            }
            if (full == null) return;
            full.done = true;
            StepDone(v, full.position);
        }

        // ---- The scientist's lights ----

        /// <summary>The four stones, in the order of their colours, and what is going on.</summary>
        public IReadOnlyList<Vector2> Stones => stones;
        public LightPhase LightsAre { get; private set; }
        /// <summary>The stone that is lit now, or -1; the one she stands on, and how sure she is of it (0 to 1).</summary>
        public int LitStone { get; private set; } = -1;
        public int AtStone { get; private set; } = -1;
        public float StoneSure { get; private set; }
        /// <summary>The pattern to repeat, and how much of it she has done.</summary>
        public IReadOnlyList<int> Pattern => pattern;
        public int PatternDone { get; private set; }
        /// <summary>A stone rings: lit by the scientist or stepped on.</summary>
        public event Action<int> StoneRang;

        readonly Vector2[] stones = new Vector2[4];
        readonly List<int> pattern = new List<int>();
        float lightTime;
        int lightNext;

        void SetUpLights(Visitor v)
        {
            if (!PlaceStones(out var stand))
            {
                // No clearing for them: round the middle, as well as it goes.
                var middle = Map.NearestOpen(Vector2.one * (config.fieldSize / 2f), Body);
                for (int i = 0; i < 4; i++)
                {
                    float turn = (i - 1) * Mathf.PI / 2f;
                    stones[i] = Map.NearestOpen(middle + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * config.stoneGap, Body);
                }
                stand = Map.NearestOpen(middle - new Vector2(0f, config.stoneGap * 2f), Body);
            }
            StonesMiddle = (stones[0] + stones[1] + stones[2] + stones[3]) / 4f;
            v.position = v.target = stand;
            NewPattern(config.lightsFirst);
        }

        /// <summary>The middle of the four stones.</summary>
        public Vector2 StonesMiddle { get; private set; }

        /// <summary>Four stones in one clearing, wherever there is room: apart from each other, and with nothing between them.</summary>
        bool PlaceStones(out Vector2 stand)
        {
            var set = new List<Vector2>();
            float min = Edge + 22f, max = config.fieldSize - min;
            for (int tries = 0; tries < 800; tries++)
            {
                var middle = Map.RandomPoint(Next, min + 30f, max - 30f, Body);
                set.Clear();
                for (int i = 0; i < 24 && set.Count < 4; i++)
                {
                    var spot = Near(middle, config.stoneGap * 1.6f);
                    if (StoneFits(spot, min, max) && set.TrueForAll(other => (other - spot).magnitude >= config.stoneGap && Map.Clear(other, spot) && !WaterBetween(other, spot))) set.Add(spot);
                }
                if (set.Count < 4) continue;
                var mean = (set[0] + set[1] + set[2] + set[3]) / 4f;
                // The scientist stands close by, over none of them.
                for (int i = 0; i < 24; i++)
                {
                    stand = Near(mean, config.stoneGap * 2.4f);
                    var at = stand;
                    if (!StoneFits(at, min, max) || OutOfSight(at) || !set.TrueForAll(stone => (stone - at).magnitude >= 42f && !(Mathf.Abs(stone.x - at.x) < 30f && stone.y < at.y && stone.y > at.y - 66f))) continue;
                    // Their notes go up as the stones go round.
                    set.Sort((a, b) => Mathf.Atan2(a.y - mean.y, a.x - mean.x).CompareTo(Mathf.Atan2(b.y - mean.y, b.x - mean.x)));
                    for (int k = 0; k < 4; k++) stones[k] = set[k];
                    return true;
                }
            }
            stand = default;
            return false;
        }

        Vector2 Near(Vector2 middle, float most)
        {
            float turn = Next() * Mathf.PI * 2f, far = Mathf.Sqrt(Next()) * most;
            return middle + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
        }

        bool StoneFits(Vector2 spot, float min, float max)
        {
            if (spot.x < min || spot.y < min || spot.x > max || spot.y > max || !Map.Fits(spot, Body + 1f) || Map.KindAt(spot) != MapGrid.Floor || OnTheWay(spot, 56f, 56f)) return false;
            // Nor half under a fern, a bush or the corn.
            foreach (char kind in new[] { MapGrid.Trough, MapGrid.Bait, MapGrid.Hide })
                foreach (var square in Map.SquaresOf(kind)) if ((Map.Centre(square) - spot).magnitude < (kind == MapGrid.Hide ? 34f : 26f)) return false;
            return true;
        }

        bool WaterBetween(Vector2 a, Vector2 b)
        {
            for (int k = 1; k < 8; k++) if (IsWater(Vector2.Lerp(a, b, k / 8f))) return true;
            return false;
        }

        bool DryFloor(Vector2 point, float radius) => Map.Fits(point, radius) && !IsWater(point);

        void NewPattern(int length)
        {
            pattern.Clear();
            for (int i = 0; i < length; i++)
            {
                // Never the same twice running: two flashes would look like one.
                int next = pattern.Count == 0 ? (int)(Next() * 4f) % 4 : (pattern[pattern.Count - 1] + 1 + (int)(Next() * 3f) % 3) % 4;
                pattern.Add(next);
            }
            ShowPattern();
        }

        void ShowPattern()
        {
            LightsAre = LightPhase.Show;
            LitStone = -1;
            lightNext = PatternDone = 0;
            StoneSure = 0f;
            lightTime = 0.6f;
        }

        void Ring(int stone, float seconds)
        {
            LitStone = stone;
            lightTime = seconds;
            StoneRang?.Invoke(stone);
        }

        int StoneUnder()
        {
            for (int i = 0; i < 4; i++) if ((stones[i] - PlayerPosition).magnitude <= config.stoneReach) return i;
            return -1;
        }

        void Lights(Visitor v, float dt)
        {
            lightTime -= dt;
            switch (LightsAre)
            {
                case LightPhase.Show:
                    // They wait until she is there to watch.
                    if (lightNext == 0 && LitStone < 0 && (PlayerPosition - StonesMiddle).magnitude > config.stoneWatch) lightTime = Mathf.Max(lightTime, 0.6f);
                    if (lightTime > 0f) return;
                    if (LitStone >= 0) { LitStone = -1; lightTime = config.lightOffSeconds; return; }
                    if (lightNext < pattern.Count) { Ring(pattern[lightNext++], config.lightOnSeconds); return; }
                    LightsAre = LightPhase.Repeat;
                    // The stone she happens to stand on is no answer, unless it is the right one.
                    AtStone = StoneUnder();
                    StoneSure = AtStone == pattern[0] ? 0f : -1f;
                    Shout("Your turn!", PopKind.Plain);
                    return;
                case LightPhase.Repeat:
                    if (lightTime <= 0f) LitStone = -1;
                    int at = StoneUnder();
                    if (at != AtStone) { AtStone = at; StoneSure = 0f; }
                    if (at < 0 || StoneSure < 0f) return;
                    StoneSure += dt / Mathf.Max(0.05f, config.stoneSureSeconds);
                    if (StoneSure < 1f) return;
                    StoneSure = -1f;   // once for each step on it
                    if (at != pattern[PatternDone])
                    {
                        LightsAre = LightPhase.Wrong;
                        lightTime = 0.9f;
                        LitStone = -1;
                        Shout("Not that one. Watch again!", PopKind.Plain);
                        return;
                    }
                    Ring(at, 0.35f);
                    if (++PatternDone < pattern.Count) return;
                    LightsAre = LightPhase.Done;
                    lightTime = 0.9f;
                    StepDone(v, stones[at]);
                    return;
                default:
                    if (LightsAre == LightPhase.Done && lightTime < 0.5f) LitStone = -1;
                    if (lightTime > 0f) return;
                    if (LightsAre == LightPhase.Done) NewPattern(config.lightsFirst + v.count); else ShowPattern();
                    return;
            }
        }

        // ---- Draw a heart ----

        /// <summary>The heart's middle, how big it is from there, and how much of its line she has walked (0 to 1).</summary>
        public Vector2 HeartMiddle { get; private set; }
        public Vector2 HeartSize { get; private set; }
        public float HeartSeconds => config.heartSeconds;
        public float Drawn => marks.Count == 0 ? 0f : drawnCount / (float)marks.Count;
        /// <summary>The dots at the two ends of her line: the next ones on. Both are the first dot before she has begun.</summary>
        public (int back, int on) LineEnds => drawnCount == 0 ? (0, 0) : ((drawnFrom + marks.Count - 1) % marks.Count, (drawnFrom + drawnCount) % marks.Count);

        int drawnFrom, drawnCount;
        bool toldHalf;

        /// <summary>A point on a heart one unit wide and high each way: 0 is its tip, and it goes round once.</summary>
        public static Vector2 HeartPoint(float round)
        {
            float t = (round + 0.5f) * Mathf.PI * 2f;
            return new Vector2(Mathf.Pow(Mathf.Sin(t), 3f), -(13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t)) / 16f - 0.15f);
        }

        /// <summary>Dots along the heart's line, all the same way apart, as seen from its middle.</summary>
        static List<Vector2> HeartDots(Vector2 size, int count)
        {
            const int fine = 360;
            var line = new List<Vector2>();
            float length = 0f;
            for (int i = 0; i < fine; i++) line.Add(Vector2.Scale(HeartPoint(i / (float)fine), size));
            for (int i = 0; i < fine; i++) length += (line[(i + 1) % fine] - line[i]).magnitude;
            var dots = new List<Vector2>();
            float along = 0f;
            for (int i = 0; i < fine && dots.Count < count; i++)
            {
                if (along >= length * dots.Count / count - 0.001f) dots.Add(line[i]);
                along += (line[(i + 1) % fine] - line[i]).magnitude;
            }
            return dots;
        }

        void SetUpDrawing(Visitor v)
        {
            drawnFrom = drawnCount = 0;
            toldHalf = false;
            // The biggest heart that she can walk round here; the trees may stand inside it.
            List<Vector2> dots = null;
            for (float high = config.heartSize; dots == null && high >= config.heartSize * 0.55f; high -= 6f)
            {
                var size = new Vector2(high * 0.86f, high);
                var shape = HeartDots(size, config.heartDots);
                float bestGap = float.MaxValue;
                for (float y = 24f + high; y <= config.fieldSize - 24f - high; y += 12f)
                    for (float x = 24f + size.x; x <= config.fieldSize - 24f - size.x; x += 12f)
                    {
                        var middle = new Vector2(x, y);
                        float gap = (middle - v.position).magnitude;
                        if (gap >= bestGap) continue;
                        if (!shape.TrueForAll(dot => DryFloor(middle + dot, Body) && !OnTheWay(middle + dot, 40f, 40f))) continue;
                        (dots, bestGap, HeartMiddle, HeartSize) = (shape, gap, middle, size);
                    }
            }
            if (dots == null)
            {
                (HeartMiddle, HeartSize) = (Vector2.one * (config.fieldSize / 2f), new Vector2(0.86f, 1f) * (config.heartSize * 0.7f));
                dots = HeartDots(HeartSize, config.heartDots);
            }
            for (int i = 0; i < dots.Count; i++) dots[i] = Map.NearestOpen(HeartMiddle + dots[i], Body);
            foreach (var dot in dots) marks.Add(new QuestMark { position = dot });
            // The author watches from beside it.
            var best = v.position;
            float bestMiss = float.MaxValue;
            for (int tries = 0; tries < 60 && bestMiss > 0f; tries++)
            {
                var spot = Map.RandomPoint(Next, Edge + 20f, config.fieldSize - Edge - 20f, Body);
                float near = float.MaxValue;
                foreach (var dot in dots) near = Mathf.Min(near, (dot - spot).magnitude);
                float miss = Mathf.Max(0f, 34f - near) * 3f + Mathf.Max(0f, near - 70f) + (Map.KindAt(spot) != MapGrid.Floor || OnTheWay(spot, 60f, 60f) || OutOfSight(spot) ? 200f : 0f)
                    + (Mathf.Abs(spot.x - HeartMiddle.x) < HeartSize.x * 0.8f && Mathf.Abs(spot.y - HeartMiddle.y) < HeartSize.y * 0.8f ? 200f : 0f);
                if (miss < bestMiss) { bestMiss = miss; best = spot; }
            }
            v.position = v.target = best;
        }

        void DrawAlong(Visitor v, float dt)
        {
            int n = marks.Count;
            if (drawnCount >= n)
            {
                // A moment to see the whole heart.
                v.pause -= dt;
                v.timer = Mathf.Max(v.timer, 1f);
                if (v.pause <= 0f) StepDone(v, HeartMiddle);
                return;
            }
            bool Close(int i) => (marks[i].position - PlayerPosition).magnitude <= config.drawReach;
            if (drawnCount == 0)
            {
                for (int i = 0; i < n && drawnCount == 0; i++) if (Close(i)) (drawnFrom, drawnCount) = (i, 1);
            }
            else
            {
                // On at either end of the line; one dot may be cut short.
                for (int skip = 1; skip >= 0; skip--)
                {
                    if (drawnCount + skip < n && Close((drawnFrom + drawnCount + skip) % n)) drawnCount += skip + 1;
                    else if (drawnCount + skip < n && Close((drawnFrom + n * 2 - 1 - skip) % n)) { drawnFrom = (drawnFrom + n * 2 - 1 - skip) % n; drawnCount += skip + 1; }
                }
            }
            for (int i = 0; i < drawnCount; i++) marks[(drawnFrom + i) % n].done = true;
            if (!toldHalf && drawnCount * 2 >= n) { toldHalf = true; Shout("Half a heart!", PopKind.Good); }
            if (drawnCount >= n) { v.pause = config.heartSeconds; Shout("A heart!", PopKind.Good); }
        }

        /// <summary>Where the arrow points in the Forest's games.</summary>
        Vector2? ForestGoal(Visitor v)
        {
            if (v.quest.action == QuestAction.Guide) return Piglet == null || Piglet.found && !Piglet.left ? v.position : Piglet.position;
            if (v.quest.action == QuestAction.Lights) return StonesMiddle;
            Vector2? next = null;
            if (v.quest.action == QuestAction.Drawing && drawnCount > 0)
            {
                if (drawnCount >= marks.Count) return HeartMiddle;
                var (back, on) = LineEnds;
                return (marks[back].position - PlayerPosition).sqrMagnitude < (marks[on].position - PlayerPosition).sqrMagnitude ? marks[back].position : marks[on].position;
            }
            foreach (var mark in marks)
                if (!mark.done && (next == null || (mark.position - PlayerPosition).sqrMagnitude < (next.Value - PlayerPosition).sqrMagnitude)) next = mark.position;
            return next;
        }
    }
}
