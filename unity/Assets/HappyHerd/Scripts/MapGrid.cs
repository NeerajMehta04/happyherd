using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// A place's map: 20 by 20 squares typed as text rows, from the top. Walls stop her and the hunters,
    /// who find their way round them. An empty map is the open field, where nothing changes.
    /// </summary>
    public class MapGrid
    {
        public const int Squares = 20;
        public const char Floor = '.', Wall = '#', Crate = 'C', Door = 'D', Trough = 'F', Hide = 'H', Water = 'W', Log = 'L',
            Stand = 'S', Bait = 'B', Barn = 'A';

        public readonly float cell;
        /// <summary>True when there are no walls at all: every question has the open-field answer.</summary>
        public readonly bool empty;
        readonly char[,] cells = new char[Squares, Squares];
        readonly int[] distance = new int[Squares * Squares];
        Vector2Int flowTarget = new Vector2Int(-1, -1);

        public MapGrid(string map, float fieldSize)
        {
            cell = fieldSize / Squares;
            var rows = (map ?? "").Replace("\r", "").Split('\n');
            empty = true;
            for (int y = 0; y < Squares; y++)
                for (int x = 0; x < Squares; x++)
                {
                    char c = y < rows.Length && x < rows[y].Length ? rows[y][x] : Floor;
                    cells[x, y] = c;
                    if (IsSolid(c)) empty = false;
                }
        }

        public static bool IsSolid(char c) => c == Wall || c == Crate || c == Door || c == Stand || c == Barn;

        /// <summary>The square at (x, y). Outside the grid is floor: hunters walk in from beyond the fence.</summary>
        public char At(int x, int y) => x < 0 || y < 0 || x >= Squares || y >= Squares ? Floor : cells[x, y];

        public bool SolidAt(int x, int y) => IsSolid(At(x, y));

        /// <summary>The kind of square a point is on.</summary>
        public char KindAt(Vector2 point)
        {
            var square = SquareOf(point);
            return At(square.x, square.y);
        }

        public Vector2Int SquareOf(Vector2 point) =>
            new Vector2Int(Mathf.FloorToInt(point.x / cell), Mathf.FloorToInt(point.y / cell));

        public Vector2 Centre(Vector2Int square) => new Vector2((square.x + 0.5f) * cell, (square.y + 0.5f) * cell);

        /// <summary>Every square holding <paramref name="kind"/>, for the views and later the troughs.</summary>
        public IEnumerable<Vector2Int> SquaresOf(char kind)
        {
            for (int y = 0; y < Squares; y++)
                for (int x = 0; x < Squares; x++)
                    if (cells[x, y] == kind) yield return new Vector2Int(x, y);
        }

        /// <summary>The middle of the door squares, or null when there is no door.</summary>
        public Vector2? DoorCentre
        {
            get
            {
                if (doorChecked) return doorCentre;
                doorChecked = true;
                var sum = Vector2.zero;
                int count = 0;
                foreach (var square in SquaresOf(Door)) { sum += Centre(square); count++; }
                if (count > 0) doorCentre = sum / count;
                return doorCentre;
            }
        }

        Vector2? doorCentre;
        bool doorChecked;

        Vector3[] rocks;
        float feet;

        /// <summary>
        /// Round rocks (x, y, radius) everyone has to go round; null for none. They lie where the feet are,
        /// <paramref name="feetBelow"/> under a body's middle.
        /// </summary>
        public void SetRocks(Vector3[] stones, float feetBelow)
        {
            rocks = stones != null && stones.Length > 0 ? stones : null;
            feet = feetBelow;
        }

        Vector2 RockAt(int i) => new Vector2(rocks[i].x, rocks[i].y - feet);

        /// <summary>The point itself, or the nearest one beside the rock it is on.</summary>
        public Vector2 BesideRocks(Vector2 point, float radius)
        {
            for (int i = 0; rocks != null && i < rocks.Length; i++)
            {
                var off = point - RockAt(i);
                float reach = rocks[i].z + radius;
                if (off.sqrMagnitude < reach * reach) point = RockAt(i) + (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down) * (reach + 0.01f);
            }
            return point;
        }

        /// <summary>
        /// A step that ends on a rock goes along its edge instead, so nobody sticks to a round stone. Whoever is on
        /// one already may walk off it, but not further on.
        /// </summary>
        Vector2 RoundRocks(Vector2 from, Vector2 to, float radius)
        {
            for (int i = 0; rocks != null && i < rocks.Length; i++)
            {
                var centre = RockAt(i);
                Vector2 was = from - centre, now = to - centre;
                float reach = Mathf.Min(rocks[i].z + radius, was.magnitude);
                if (now.magnitude >= reach || reach < 0.01f) continue;
                var outward = was.normalized;
                var along = new Vector2(-outward.y, outward.x);
                var step = to - from;
                float side = Vector2.Dot(step, along);
                // Straight at it, she still goes round at better than half speed.
                float pace = Mathf.Max(Mathf.Abs(side), step.magnitude * 0.6f) * (side < 0f ? -1f : 1f);
                to = centre + (was + along * pace).normalized * reach;
            }
            return to;
        }

        /// <summary>Turns a straight way aside to pass the nearest rock that lies on it.</summary>
        Vector2 PastRocks(Vector2 from, Vector2 way, float length)
        {
            float nearest = length;
            var turned = way;
            for (int i = 0; rocks != null && i < rocks.Length; i++)
            {
                var to = RockAt(i) - from;
                float reach = rocks[i].z + WalkRadius + 1f, distance = to.magnitude, ahead = Vector2.Dot(to, way);
                if (ahead <= 0f || ahead - reach >= nearest || distance < 0.01f) continue;
                float side = way.x * to.y - way.y * to.x;   // which side of the way it lies on
                if (Mathf.Abs(side) >= reach) continue;
                nearest = ahead;
                var straightAt = to / distance;
                float angle = (distance > reach ? Mathf.Asin(reach / distance) : Mathf.PI / 2f) * (side > 0f ? -1f : 1f);
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                turned = new Vector2(straightAt.x * c - straightAt.y * s, straightAt.x * s + straightAt.y * c);
            }
            return turned;
        }

        /// <summary>Whether a round body of <paramref name="radius"/> at <paramref name="point"/> touches no wall and no rock.</summary>
        public bool Fits(Vector2 point, float radius) => BesideRocks(point, radius) == point && ClearOfWalls(point, radius);

        bool ClearOfWalls(Vector2 point, float radius)
        {
            if (empty) return true;
            int x0 = Mathf.FloorToInt((point.x - radius) / cell), x1 = Mathf.FloorToInt((point.x + radius) / cell);
            int y0 = Mathf.FloorToInt((point.y - radius) / cell), y1 = Mathf.FloorToInt((point.y + radius) / cell);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!SolidAt(x, y)) continue;
                    var nearest = new Vector2(Mathf.Clamp(point.x, x * cell, (x + 1) * cell),
                        Mathf.Clamp(point.y, y * cell, (y + 1) * cell));
                    if ((point - nearest).sqrMagnitude < radius * radius) return false;
                }
            return true;
        }

        /// <summary>
        /// Moves from <paramref name="from"/> towards <paramref name="to"/>, stopping at walls and sliding
        /// along them. A body that starts inside a wall moves freely, so nothing is ever stuck.
        /// </summary>
        public Vector2 Slide(Vector2 from, Vector2 to, float radius)
        {
            var at = SlideWalls(from, to, radius);
            if (rocks == null) return at;
            var round = RoundRocks(from, at, radius);
            return round == at || ClearOfWalls(round, radius) ? round : from;
        }

        Vector2 SlideWalls(Vector2 from, Vector2 to, float radius)
        {
            if (empty || !ClearOfWalls(from, radius)) return to;
            var move = to - from;
            int steps = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / Mathf.Max(1f, radius * 0.5f)));
            var step = move / steps;
            var at = from;
            for (int i = 0; i < steps; i++)
            {
                if (ClearOfWalls(at + step, radius)) at += step;
                else if (step.x != 0f && ClearOfWalls(at + new Vector2(step.x, 0f), radius)) at.x += step.x;
                else if (step.y != 0f && ClearOfWalls(at + new Vector2(0f, step.y), radius)) at.y += step.y;
            }
            return at;
        }

        /// <summary>Whether the straight line from <paramref name="a"/> to <paramref name="b"/> crosses no wall.</summary>
        /// <param name="fromInside">Ignore the square <paramref name="a"/> is on (a hunter up in his tree stand).</param>
        public bool Clear(Vector2 a, Vector2 b, bool fromInside = false)
        {
            if (empty) return true;
            var start = SquareOf(a);
            int samples = Mathf.CeilToInt(Vector2.Distance(a, b) / (cell / 3f));
            for (int i = 1; i < samples; i++)
            {
                var square = SquareOf(Vector2.Lerp(a, b, i / (float)samples));
                if (fromInside && square == start) continue;
                if (SolidAt(square.x, square.y)) return false;
            }
            return true;
        }

        /// <summary>
        /// Whether a round body can walk straight from <paramref name="a"/> to <paramref name="b"/> without catching on
        /// a corner. (<see cref="Clear"/> is for looking: a line with no width.)
        /// </summary>
        public bool ClearToWalk(Vector2 a, Vector2 b, float radius)
        {
            if (empty) return true;
            int samples = Mathf.CeilToInt(Vector2.Distance(a, b) / (cell / 10f));
            for (int i = 1; i < samples; i++)
                if (!ClearOfWalls(Vector2.Lerp(a, b, i / (float)samples), radius)) return false;
            return true;
        }

        /// <summary>A hair under the walkers' body radius (10), so brushing along a wall is not taken for a blocked way.</summary>
        const float WalkRadius = 9.98f;

        /// <summary>
        /// The way to walk from <paramref name="from"/> to reach <paramref name="target"/>: straight when
        /// nothing is in the way, otherwise round the walls along the shortest path of squares, and past the rocks.
        /// </summary>
        public Vector2 Toward(Vector2 from, Vector2 target)
        {
            var way = RoundWalls(from, target);
            return rocks == null ? way : PastRocks(from, way, Vector2.Distance(from, target));
        }

        Vector2 RoundWalls(Vector2 from, Vector2 target)
        {
            var straight = target - from;
            straight = straight.sqrMagnitude > 0f ? straight.normalized : Vector2.zero;
            if (empty || (Clear(from, target) && ClearToWalk(from, target, WalkRadius))) return straight;
            Flow(SquareOf(target));
            var here = SquareOf(from);
            if (!Inside(here) || distance[Index(here)] < 0) return straight;

            var best = here;
            int bestDistance = distance[Index(here)];
            foreach (var next in Neighbours(here))
            {
                int d = distance[Index(next)];
                if (d >= 0 && d < bestDistance) { best = next; bestDistance = d; }
            }
            if (best == here) return straight;
            var way = Centre(best) - from;
            return way.sqrMagnitude > 0f ? way.normalized : straight;
        }

        /// <summary>How many squares a walk from one point to the other takes; -1 if walls shut it off.</summary>
        public int Steps(Vector2 from, Vector2 to)
        {
            if (empty) return Mathf.Max(Mathf.Abs(SquareOf(from).x - SquareOf(to).x), Mathf.Abs(SquareOf(from).y - SquareOf(to).y));
            Flow(SquareOf(to));
            var here = SquareOf(from);
            return Inside(here) ? distance[Index(here)] : -1;
        }

        /// <summary>About how far a walk from one point to the other is, in pixels: smooth from step to step, and straight when nothing is in the way.</summary>
        public float Walk(Vector2 from, Vector2 to)
        {
            float straight = Vector2.Distance(from, to), best = float.MaxValue;
            if (empty || Clear(from, to)) return straight;
            Flow(SquareOf(to));
            var here = SquareOf(from);
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    var square = here + new Vector2Int(x, y);
                    if (!Inside(square) || distance[Index(square)] < 0) continue;
                    // The squares are counted round corners, never across: slanting ways are shorter than that.
                    best = Mathf.Min(best, Vector2.Distance(from, Centre(square)) + distance[Index(square)] * cell * 0.85f);
                }
            return best < float.MaxValue ? Mathf.Max(straight, best) : straight;
        }

        /// <summary>A random spot between <paramref name="min"/> and <paramref name="max"/> where a body fits.</summary>
        public Vector2 RandomPoint(Func<float> next, float min, float max, float radius)
        {
            var point = Vector2.zero;
            for (int tries = 0; tries < 30; tries++)
            {
                point = new Vector2(min + next() * (max - min), min + next() * (max - min));
                if (Fits(point, radius)) return point;
            }
            return NearestOpen(point, radius);
        }

        /// <summary>The point itself if a body fits there, or else the middle of the nearest square that fits.</summary>
        public Vector2 NearestOpen(Vector2 point, float radius)
        {
            if (Fits(point, radius)) return point;
            var start = SquareOf(point);
            for (int ring = 1; ring < Squares; ring++)
            {
                Vector2 best = point;
                float bestDistance = float.MaxValue;
                for (int y = start.y - ring; y <= start.y + ring; y++)
                    for (int x = start.x - ring; x <= start.x + ring; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x - start.x), Mathf.Abs(y - start.y)) != ring) continue;
                        var centre = Centre(new Vector2Int(x, y));
                        if (!Inside(new Vector2Int(x, y)) || !Fits(centre, radius)) continue;
                        float d = (centre - point).sqrMagnitude;
                        if (d < bestDistance) { best = centre; bestDistance = d; }
                    }
                if (bestDistance < float.MaxValue) return best;
            }
            return point;
        }

        static bool Inside(Vector2Int s) => s.x >= 0 && s.y >= 0 && s.x < Squares && s.y < Squares;
        static int Index(Vector2Int s) => s.y * Squares + s.x;

        /// <summary>The open squares next to <paramref name="s"/>, diagonals only where no corner is cut.</summary>
        IEnumerable<Vector2Int> Neighbours(Vector2Int s)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var n = new Vector2Int(s.x + dx, s.y + dy);
                    if (!Inside(n) || SolidAt(n.x, n.y)) continue;
                    if (dx != 0 && dy != 0 && (SolidAt(s.x + dx, s.y) || SolidAt(s.x, s.y + dy))) continue;
                    yield return n;
                }
        }

        /// <summary>Steps from every square to <paramref name="target"/>, worked out again only when she moves square.</summary>
        void Flow(Vector2Int target)
        {
            target = new Vector2Int(Mathf.Clamp(target.x, 0, Squares - 1), Mathf.Clamp(target.y, 0, Squares - 1));
            if (target == flowTarget) return;
            flowTarget = target;
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;
            var queue = new Queue<Vector2Int>();
            distance[Index(target)] = 0;
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                var s = queue.Dequeue();
                foreach (var n in Neighbours(s))
                {
                    if (distance[Index(n)] >= 0) continue;
                    distance[Index(n)] = distance[Index(s)] + 1;
                    queue.Enqueue(n);
                }
            }
        }
    }
}
