using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// A place's map, painted over the whole field in the storybook style: for an indoor place a plank floor
    /// with straw, then barn walls, crates, the door and the troughs. Joined walls share one chunky outline.
    /// </summary>
    public static class PlaceArt
    {
        static Color C(string hex, float alpha = 1f) => Painter.Hex(hex, alpha);
        static readonly Color Ink = PlaceholderArt.Ink;

        /// <summary>
        /// The drawn floor for a place, from Resources/Places/(name)-floor, stretched over the whole field.
        /// Null when there is none, and the floor is painted instead.
        /// </summary>
        public static Sprite FloorPicture(PlaceSettings place, float fieldSize, float ppu) =>
            FloorPicture(place.name.ToLowerInvariant() + "-floor", fieldSize, ppu);

        /// <summary>A piece of a place under snow that lies over its whole field: "floor-winter" or "wall-winter". Null when there is none.</summary>
        public static Sprite Snowy(PlaceSettings place, string piece, float fieldSize, float ppu) =>
            FloorPicture(place.name.ToLowerInvariant() + "-" + piece, fieldSize, ppu);

        /// <summary>The Farm's drawn snowy ground, or null when there is none.</summary>
        public static Sprite WinterFloor(float fieldSize, float ppu) => FloorPicture("farm-floor-winter", fieldSize, ppu);

        static Sprite FloorPicture(string name, float fieldSize, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/" + name);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 1f),
                texture.width / (fieldSize / ppu));
        }

        /// <summary>
        /// A place's walls take seconds to paint, too long as she arrives, so they are painted once when the game is
        /// built (WallBake) and only shown here. The name holds a number made from the map: after a change to the map
        /// the old picture is not used, and the walls are painted as before until the next build.
        /// </summary>
        public static string BakedName(PlaceSettings place)
        {
            uint hash = 2166136261;
            foreach (char c in (place.map ?? "").Replace("\r", "") + place.look + place.indoor) hash = unchecked((hash ^ c) * 16777619);
            return $"baked-{place.name.ToLowerInvariant()}-{hash:x8}";
        }

        /// <summary>The walls of a place over its drawn floor: the finished picture, or else painted now.</summary>
        public static Sprite Walls(MapGrid map, PlaceSettings place, float fieldSize, float ppu, bool paintFloor) =>
            (paintFloor ? null : FloorPicture(BakedName(place), fieldSize, ppu)) ?? Map(map, place, fieldSize, ppu, paintFloor);

        /// <summary>Null when there is nothing to paint (an open field with no walls).</summary>
        /// <param name="paintFloor">False when a drawn floor lies underneath.</param>
        public static Sprite Map(MapGrid map, PlaceSettings place, float fieldSize, float ppu, bool paintFloor = true)
        {
            if (place.look == PlaceLook.Field || (map.empty && !(place.indoor && paintFloor))) return null;   // the barn is a piece
            if (place.look == PlaceLook.Forest) return Forest(map, place, fieldSize, ppu, paintFloor);
            float c = map.cell;
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            if (place.indoor && paintFloor) Floor(p, fieldSize);
            else if (place.look == PlaceLook.Town && paintFloor) Cobbles(p, fieldSize);
            var blocks = place.look == PlaceLook.Town ? Blocks(map) : null;
            bool drawnShops = blocks != null && Picture(place, "shopfront") != null;

            var solid = new List<(Vector2Int square, char kind)>();
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                    if (map.SolidAt(x, y)) solid.Add((new Vector2Int(x, y), map.At(x, y)));

            var wall = WallPicture.Load(place, c);
            // The town's outer ring is drawn from town-wall when there is one, one strip of brick across its whole
            // depth; its houses keep their roofs.
            int ringDepth = blocks != null ? RingDepth(blocks) : 0;
            var ringWall = wall != null && ringDepth > 0 ? WallPicture.Load(place, c * ringDepth) : null;
            bool DrawnRing(Vector2Int s) => ringWall != null && blocks[s.x, s.y] == OuterRing;
            // Crates and the door with a drawn picture are left out here: they are drawn on top, as pieces.
            bool drawnCrate = Picture(place, "crate") != null, drawnDoor = Picture(place, "door") != null;
            solid.RemoveAll(s => (s.kind == MapGrid.Crate && drawnCrate) || (s.kind == MapGrid.Door && drawnDoor));
            foreach (var (s, _) in solid) p.Rectangle(s.x * c + 2f, s.y * c + 5f, c, c, C("#1E140C", 0.25f));   // shadow
            p.Outlined(Ink, 2.5f, () =>
            {
                foreach (var (s, kind) in solid)
                {
                    var square = new Rect(s.x * c, s.y * c, c, c);
                    if (DrawnRing(s))
                    {
                        // Along the nearest edge of the field, from that edge inwards.
                        int last = MapGrid.Squares - 1;
                        int nearest = Mathf.Min(Mathf.Min(s.y, last - s.y), Mathf.Min(s.x, last - s.x));
                        float depth = ringDepth * c;
                        if (s.y == nearest) p.Picture(square, point => ringWall.At(point.x, point.y / depth));
                        else if (last - s.y == nearest) p.Picture(square, point => ringWall.At(point.x, (fieldSize - point.y) / depth));
                        else if (s.x == nearest) p.Picture(square, point => ringWall.At(point.y, point.x / depth));
                        else p.Picture(square, point => ringWall.At(point.y, (fieldSize - point.x) / depth));
                        continue;
                    }
                    if (blocks != null && kind == MapGrid.Wall) { p.Rectangle(square.x, square.y, c, c, Roof(blocks, s)); continue; }
                    if (kind != MapGrid.Wall || wall == null) { p.Rectangle(square.x, square.y, c, c, Fill(kind, place.indoor)); continue; }
                    // Planks follow the wall: across for walls that run sideways, up and down for the others.
                    bool sideways = Run(map, s, 1, 0) >= Run(map, s, 0, 1);
                    p.Picture(square, point => sideways
                        ? wall.At(point.x, (point.y - square.y) / c)
                        : wall.At(point.y, 1f - (point.x - square.x) / c));
                }
            });
            foreach (var (s, kind) in solid)
                if (blocks != null && kind == MapGrid.Wall) { if (!DrawnRing(s)) House(p, map, s, c, blocks, drawnShops); }
                else if (kind != MapGrid.Wall || wall == null) Detail(p, map, s, kind, c, place.indoor);
            if (Picture(place, "trough") == null)
                foreach (var s in map.SquaresOf(MapGrid.Trough)) Trough(p, s.x * c, s.y * c, c);
            return p.ToSprite(ppu);
        }

        /// <summary>The town's streets: warm grey cobbles in rows.</summary>
        static void Cobbles(Painter p, float size)
        {
            p.Rectangle(0, 0, size, size, C("#CFC6B4"));
            var random = new System.Random(9);
            for (float y = 4f; y < size; y += 9f)
                for (float x = (y / 9f % 2f) * 6f; x < size; x += 12f)
                {
                    float shade = (float)random.NextDouble();
                    p.Ellipse(x, y, 5.2f, 3.6f, Color.Lerp(C("#BDB3A0"), C("#D9D1C1"), shade));
                }
        }

        /// <summary>Groups of joined wall squares; -1 is not a wall. Groups touching the field's edge are the town's outer ring.</summary>
        static int[,] Blocks(MapGrid map)
        {
            int n = MapGrid.Squares;
            var blocks = new int[n, n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) blocks[x, y] = -1;
            int next = 0;
            var queue = new Queue<Vector2Int>();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (map.At(x, y) != MapGrid.Wall || blocks[x, y] >= 0) continue;
                    bool edge = false;
                    int id = next++;
                    queue.Enqueue(new Vector2Int(x, y));
                    blocks[x, y] = id;
                    var members = new List<Vector2Int>();
                    while (queue.Count > 0)
                    {
                        var s = queue.Dequeue();
                        members.Add(s);
                        edge |= s.x == 0 || s.y == 0 || s.x == n - 1 || s.y == n - 1;
                        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        {
                            var t = s + d;
                            if (t.x < 0 || t.y < 0 || t.x >= n || t.y >= n || map.At(t.x, t.y) != MapGrid.Wall || blocks[t.x, t.y] >= 0) continue;
                            blocks[t.x, t.y] = id;
                            queue.Enqueue(t);
                        }
                    }
                    if (edge) foreach (var s in members) blocks[s.x, s.y] = OuterRing;
                }
            return blocks;
        }

        const int OuterRing = 1000;

        /// <summary>How many squares deep the town's outer ring is, from the middle of its top edge.</summary>
        static int RingDepth(int[,] blocks)
        {
            int depth = 0, x = MapGrid.Squares / 2;
            while (depth < MapGrid.Squares / 2 && blocks[x, depth] == OuterRing) depth++;
            return depth;
        }
        static readonly string[] Roofs = { "#C8553D", "#4F7CAC", "#D9A441", "#5E9E6E", "#9B6BB0", "#D9784A" };

        static Color Roof(int[,] blocks, Vector2Int s) =>
            blocks[s.x, s.y] == OuterRing ? C("#A65A3A") : C(Roofs[blocks[s.x, s.y] % Roofs.Length]);

        /// <summary>Roof tiles on a house square; a shop front with a striped awning where it faces the street below.</summary>
        static void House(Painter p, MapGrid map, Vector2Int s, float c, int[,] blocks, bool drawnShops)
        {
            float x = s.x * c, y = s.y * c;
            bool ring = blocks[s.x, s.y] == OuterRing;
            var line = ring ? C("#7E412A", 0.8f) : C("#000000", 0.18f);
            if (ring)
            {
                // Bricks.
                for (int row = 0; row < 4; row++)
                {
                    float by = y + row * c / 4f;
                    p.Line(x, by, x + c, by, 1f, line);
                    for (float bx = x + (row % 2) * c / 4f; bx < x + c; bx += c / 2f) p.Line(bx, by, bx, by + c / 4f, 1f, line);
                }
            }
            else
            {
                for (int row = 1; row < 4; row++) p.Line(x + 1f, y + row * c / 4f, x + c - 1f, y + row * c / 4f, 1.2f, line);
                p.Line(x + 2f, y + 2f, x + c - 2f, y + 2f, 1.2f, C("#FFFFFF", 0.35f));
            }
            if (drawnShops || map.SolidAt(s.x, s.y + 1) || s.y + 1 >= MapGrid.Squares) return;
            // The shop front: a window under a striped awning.
            p.Rectangle(x + 3f, y + c - 11f, c - 6f, 9f, C("#FFF2C2"));
            p.Line(x + c / 2f, y + c - 11f, x + c / 2f, y + c - 2f, 1.2f, C("#4A2A20", 0.7f));
            for (int i = 0; i < 4; i++)
                p.Rectangle(x + i * c / 4f, y + c - 15f, c / 4f, 5f, (i + s.x) % 2 == 0 ? C("#E04A3A") : C("#FFF8EC"));
            p.Line(x, y + c - 10f, x + c, y + c - 10f, 1.2f, C("#4A2A20", 0.6f));
        }

        /// <summary>
        /// The Forest: a mossy floor, the river with its log, berry bushes, round tree tops, and the tree stands
        /// over their corn. Trees, bushes and the log with a drawn picture are left out (only their shadows
        /// stay): they are drawn on top, as pieces.
        /// </summary>
        static Sprite Forest(MapGrid map, PlaceSettings place, float fieldSize, float ppu, bool paintFloor)
        {
            bool drawnTree = Picture(place, "tree") != null, drawnBush = Picture(place, "bush") != null, drawnLog = Picture(place, "log") != null;
            bool drawnRiver = Picture(place, "river") != null, drawnCorn = Picture(place, "corn-pile") != null, drawnStand = Picture(place, "stand") != null;
            float c = map.cell;
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            var random = new System.Random(14);
            float R() => (float)random.NextDouble();

            // Moss and fallen leaves, unless the drawn floor lies underneath.
            if (paintFloor)
            {
                p.Rectangle(0, 0, fieldSize, fieldSize, C("#6E9F4A"));
                for (int i = 0; i < 70; i++) p.Ellipse(R() * fieldSize, R() * fieldSize, 10f + R() * 22f, 6f + R() * 12f, C("#5E8E3E", 0.5f));
                for (int i = 0; i < 160; i++)
                    p.Ellipse(R() * fieldSize, R() * fieldSize, 2.2f, 1.3f, C(R() > 0.5f ? "#C9852F" : "#A8612A", 0.55f), R() * 3f);
            }

            // The river: banks, water, ripples.
            var water = new List<Vector2Int>(map.SquaresOf(MapGrid.Water));
            water.AddRange(map.SquaresOf(MapGrid.Log));
            if (drawnRiver) water.Clear();
            foreach (var s in water) p.Rectangle(s.x * c - 3f, s.y * c - 5f, c + 6f, c + 10f, C("#8A6A40"));
            foreach (var s in water) p.Rectangle(s.x * c, s.y * c - 1f, c, c + 2f, C("#4F9BC9"));
            for (int i = 0; i < 40 && water.Count > 0; i++)
            {
                var s = water[random.Next(water.Count)];
                float x = (s.x + R()) * c, y = (s.y + R()) * c;
                p.Line(x - 5f, y, x + 5f, y, 1.4f, C("#BFE3F5", 0.8f));
            }
            // The log, laid across the river onto both banks.
            var logs = new List<Vector2Int>(map.SquaresOf(MapGrid.Log));
            if (logs.Count > 0 && !drawnLog)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var s in logs) { minX = Mathf.Min(minX, s.x * c); minY = Mathf.Min(minY, s.y * c); maxX = Mathf.Max(maxX, (s.x + 1) * c); maxY = Mathf.Max(maxY, (s.y + 1) * c); }
                float w = maxX - minX;
                p.Rectangle(minX + 6f, minY - 6f, w - 6f, maxY - minY + 14f, C("#1E140C", 0.25f));
                p.Outlined(Ink, 2.5f, () => p.RoundRect(minX + 3f, minY - 10f, w - 6f, maxY - minY + 20f, 8f, C("#8B5A2B")));
                for (float y = minY - 2f; y < maxY + 6f; y += 9f) p.Line(minX + 8f, y, maxX - 8f, y + 2f, 1.2f, C("#5A3418", 0.6f));
                p.Outlined(Ink, 2f, () => p.Ellipse((minX + maxX) / 2f, minY - 6f, w / 2f - 5f, 5f, C("#D9A86A")));
                p.Ellipse((minX + maxX) / 2f, minY - 6f, w / 4f, 2.5f, C("#B07A3E"));
            }

            // Berry bushes (the food grows on them).
            foreach (var s in map.SquaresOf(MapGrid.Trough))
            {
                float x = (s.x + 0.5f) * c, y = (s.y + 0.5f) * c;
                p.Ellipse(x + 2f, y + 9f, c * 0.6f, c * 0.25f, C("#1E140C", 0.25f));
                if (drawnBush) continue;
                p.Outlined(Ink, 2.5f, () =>
                {
                    p.Circle(x - 7f, y + 3f, 9f, C("#3F7A35"));
                    p.Circle(x + 7f, y + 3f, 9f, C("#3F7A35"));
                    p.Circle(x, y - 4f, 10f, C("#4A8A3C"));
                });
                p.Circle(x - 9f, y + 6f, 2f, C("#5B3FA8"));
                p.Circle(x + 10f, y + 1f, 2f, C("#5B3FA8"));
            }

            // Trees: round tops of different greens, one outline round each clump.
            var trees = new List<Vector2Int>(map.SquaresOf(MapGrid.Wall));
            foreach (var s in trees) p.Circle((s.x + 0.6f) * c, (s.y + 0.75f) * c, c * 0.72f, C("#1E140C", 0.3f));
            if (drawnTree) trees.Clear();
            string[] greens = { "#2F6B34", "#3A7D3B", "#2B5F35", "#457F3A" };
            p.Outlined(Ink, 2.5f, () =>
            {
                foreach (var s in trees)
                {
                    int h = (s.x * 7 + s.y * 13) % 4;
                    p.Circle((s.x + 0.5f) * c + (h - 1.5f) * 1.5f, (s.y + 0.5f) * c + (h % 2 - 0.5f) * 3f, c * 0.7f, C(greens[h]));
                }
            });
            foreach (var s in trees)
            {
                int h = (s.x * 7 + s.y * 13) % 4;
                p.Circle((s.x + 0.4f) * c, (s.y + 0.35f) * c, c * 0.28f, C("#6FAF52", 0.55f + h * 0.05f));
            }
            // The hunters' tree stands, and the corn each one looks over.
            if (!drawnCorn) foreach (var s in map.SquaresOf(MapGrid.Bait)) ForestArt.CornPile(p, (s.x + 0.5f) * c, (s.y + 0.5f) * c, c, random);
            if (!drawnStand) foreach (var s in map.SquaresOf(MapGrid.Stand)) ForestArt.Stand(p, (s.x + 0.5f) * c, (s.y + 0.5f) * c, c);
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// The hiding spots (H on the map), drawn above her so she disappears into them: hedges, or ferns in
        /// the Forest. Null when there are none.
        /// </summary>
        public static Sprite Hedges(MapGrid map, float fieldSize, float ppu, bool ferns = false)
        {
            var squares = new List<Vector2Int>(map.SquaresOf(MapGrid.Hide));
            if (squares.Count == 0) return null;
            float c = map.cell;
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            if (ferns) { Ferns(p, squares, c); return p.ToSprite(ppu); }
            foreach (var s in squares) p.Ellipse((s.x + 0.5f) * c + 2f, (s.y + 0.5f) * c + 9f, c * 0.55f, c * 0.25f, C("#1E140C", 0.22f));
            p.Outlined(Ink, 2.5f, () =>
            {
                foreach (var s in squares)
                {
                    float x = (s.x + 0.5f) * c, y = (s.y + 0.5f) * c;
                    p.Circle(x - 7f, y + 2f, 9f, C("#4C8A3F"));
                    p.Circle(x + 7f, y + 2f, 9f, C("#4C8A3F"));
                    p.Circle(x, y - 5f, 10f, C("#57994A"));
                }
            });
            foreach (var s in squares)
            {
                float x = (s.x + 0.5f) * c, y = (s.y + 0.5f) * c;
                p.Circle(x - 3f, y - 9f, 3.5f, C("#7CC35F"));
                p.Circle(x + 8f, y - 1f, 2.5f, C("#7CC35F"));
                p.Circle(x - 9f, y + 1f, 2.2f, C("#7CC35F"));
            }
            return p.ToSprite(ppu);
        }

        /// <summary>
        /// The drawn hiding spot for a place, Resources/Places/(name)-fern in the Forest or (name)-hedge
        /// elsewhere, centred and big enough to cover her in one square. Null when there is none.
        /// </summary>
        /// <param name="snow">The snow that lies on it, a picture of the same size.</param>
        public static Sprite HidePicture(PlaceSettings place, float cell, float ppu, bool snow = false)
        {
            var texture = Picture(place, (place.look == PlaceLook.Forest ? "fern" : "hedge") + (snow ? "-winter" : ""));
            if (texture == null) return null;
            bool planter = place.look == PlaceLook.Town;   // a bush in a planter, seen from the front like the shops: it stands on its square
            float width = cell * (planter ? 2f : 1.8f);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, planter ? 0.38f : 0.5f), texture.width / (width / ppu));
        }

        /// <summary>The soft shadows under the hiding spots, for the drawn ones (the painted ones have their own).</summary>
        public static Sprite HideShadows(MapGrid map, float fieldSize, float ppu, bool planters = false)
        {
            float c = map.cell;
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            foreach (var s in map.SquaresOf(MapGrid.Hide))
                if (planters) p.Ellipse((s.x + 0.5f) * c + 2f, (s.y + 0.5f) * c + 18f, c * 0.85f, c * 0.24f, C("#1E140C", 0.28f));
                else p.Ellipse((s.x + 0.5f) * c + 3f, (s.y + 0.5f) * c + 8f, c * 0.75f, c * 0.4f, C("#1E140C", 0.25f));
            return p.ToSprite(ppu);
        }

        /// <summary>Ferns: fronds fanning out from the middle of each square.</summary>
        static void Ferns(Painter p, List<Vector2Int> squares, float c)
        {
            foreach (var s in squares) p.Ellipse((s.x + 0.5f) * c + 2f, (s.y + 0.5f) * c + 9f, c * 0.6f, c * 0.25f, C("#1E140C", 0.25f));
            foreach (var s in squares)
            {
                float x = (s.x + 0.5f) * c, y = (s.y + 0.55f) * c;
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.PI * (1.05f + i * 0.15f);
                    var tip = new Vector2(x + Mathf.Cos(a) * 17f, y + Mathf.Sin(a) * 15f);
                    var mid = new Vector2((x + tip.x) / 2f, (y + tip.y) / 2f);
                    p.Outlined(Ink, 2f, () => p.Ellipse(mid.x, mid.y, 10f, 4.2f, C(i % 2 == 0 ? "#3F8A3A" : "#4E9B44"), a));
                }
                for (int i = 0; i < 2; i++)
                {
                    float a = i == 0 ? 0.35f : Mathf.PI - 0.35f;
                    p.Outlined(Ink, 2f, () => p.Ellipse(x + Mathf.Cos(a) * 8f, y + 3f, 9f, 3.8f, C("#3F8A3A"), a));
                }
            }
        }

        /// <summary>Where the posters go up: on some shop fronts.</summary>
        public static List<Vector2> PosterSpots(MapGrid map)
        {
            var spots = new List<Vector2>();
            int count = 0;
            for (int y = 0; y < MapGrid.Squares - 1; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                    if (map.At(x, y) == MapGrid.Wall && !map.SolidAt(x, y + 1) && count++ % 5 == 2)
                        spots.Add(new Vector2((x + 0.5f) * map.cell, (y + 0.35f) * map.cell));
            return spots;
        }

        /// <summary>A "have you seen this pig?" poster, centred: the drawn one, Resources/Places/(name)-poster, if there is one.</summary>
        public static Sprite Poster(PlaceSettings place, float ppu)
        {
            var texture = Picture(place, "poster");
            if (texture != null)
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.height / (26f / ppu));
            var p = new Painter(new Rect(-11, -14, 22, 28));
            p.Outlined(Ink, 1.8f, () => p.Rectangle(-8, -11, 16, 21, C("#FFF6DF")));
            p.Outlined(Ink, 1.2f, () =>
            {
                p.Circle(0, -2, 5.5f, C("#F6A5B8"));
                p.Ellipse(0, 0, 2.6f, 1.8f, C("#EE8FA6"));
            });
            p.Rectangle(-6, 6, 12, 2f, C("#C8553D"));
            return p.ToSprite(ppu);
        }

        /// <summary>A drawn piece of a place, Resources/Places/(name)-(piece), or null.</summary>
        public static Texture2D Picture(PlaceSettings place, string piece) =>
            Resources.Load<Texture2D>("Places/" + place.name.ToLowerInvariant() + "-" + piece);

        /// <summary>A drawn crate, trough or door, placed over its squares.</summary>
        public class Piece
        {
            public char kind;
            /// <summary>The middle of the picture, in field pixels.</summary>
            public Vector2 centre;
            /// <summary>The door has three: shut, cracking (while she can break out) and bursting; the rest one.</summary>
            public Sprite[] frames;
            /// <summary>Above the floor's other pieces when higher.</summary>
            public int order;
            /// <summary>Degrees, turned anticlockwise on screen.</summary>
            public float turn;
            public bool flip;
            public Color tint = Color.white;
            /// <summary>What it looks like under snow (the Farm's trees), faded in over it for winter. Null for none.</summary>
            public Sprite winter;
            /// <summary>The barn with its door open, under snow.</summary>
            public Sprite winterOpen;
            /// <summary>Stretches the picture across (the log, to span both log squares).</summary>
            public float widen = 1f;
            /// <summary>Squashes it up and down (a shop front on a short house).</summary>
            public float tall = 1f;
        }

        /// <summary>The kind of a drawn shop front: not a map square, it stands along the bottom of a house.</summary>
        public const char Shop = 's';
        /// <summary>The kind of a drawn roof, one over each house, tinted the house's colour.</summary>
        public const char RoofPiece = 'r';
        /// <summary>The kind of a stretch of the Farm's drawn fence.</summary>
        public const char FencePiece = 'f';
        /// <summary>How wide the barn is drawn, and where its doorstep is in the picture (shares, from the top left).</summary>
        const float BarnWidth = 140f;
        static readonly Vector2 BarnStep = new Vector2(0.625f, 0.835f);
        /// <summary>The lantern light that falls out of the open barn door onto the ground: soft, with no edge.</summary>
        public static Sprite BarnLight(float ppu)
        {
            var p = new Painter(new Rect(-46, -28, 92, 56));
            for (int i = 0; i < 14; i++) p.Ellipse(0, 0, 44f - i * 3f, 26f - i * 1.8f, C("#FFD978", 0.07f));
            return p.ToSprite(ppu);
        }

        /// <summary>A fence post's width, as a share of the fence picture's (one stands at each end).</summary>
        const float FencePost = 0.105f;

        /// <summary>
        /// The pieces with a drawn picture: one crate over each row of crate squares, one picture on each
        /// trough, and the door over its squares, standing on their bottom edge.
        /// </summary>
        public static List<Piece> Pieces(MapGrid map, PlaceSettings place, float ppu)
        {
            if (place.look == PlaceLook.Field) return FarmPieces(place, MapGrid.Squares * map.cell, ppu);
            var pieces = new List<Piece>();
            if (map.empty) return pieces;
            float c = map.cell;
            // Sized by width; the height follows the picture.
            Sprite Fit(Texture2D texture, float width) => texture == null ? null : Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width / (width / ppu));
            float Height(Texture2D texture, float width) => width * texture.height / texture.width;

            // Crates with pigs in them are drawn by CrateSowViews instead.
            var crate = CrateSowViews.Drawn(place) ? null : Picture(place, "crate");
            if (crate != null)
                for (int y = 0; y < MapGrid.Squares; y++)
                    for (int x = 0; x < MapGrid.Squares; x++)
                    {
                        if (map.At(x, y) != MapGrid.Crate || map.At(x - 1, y) == MapGrid.Crate) continue;
                        int length = 1;
                        while (map.At(x + length, y) == MapGrid.Crate) length++;
                        float width = length * c + 2f;
                        pieces.Add(new Piece { kind = MapGrid.Crate, centre = new Vector2((x + length / 2f) * c, (y + 0.5f) * c), frames = new[] { Fit(crate, width) } });
                    }

            bool forest = place.look == PlaceLook.Forest;
            // In the Forest the troughs are berry bushes, a little bigger, over the end of the log.
            var trough = Picture(place, forest ? "bush" : "trough");
            if (trough != null)
                foreach (var s in map.SquaresOf(MapGrid.Trough))
                    pieces.Add(new Piece
                    {
                        kind = MapGrid.Trough, order = forest ? 1 : 0, flip = forest && (s.x + s.y) % 2 == 0,
                        centre = new Vector2((s.x + 0.5f) * c, (s.y + (forest ? 0.45f : 0.6f)) * c),
                        frames = new[] { Fit(trough, forest ? c * 1.5f : c + 12f) },
                    });
            if (forest) pieces.AddRange(ForestPieces(map, place, ppu));
            if (place.look == PlaceLook.Town) pieces.AddRange(TownPieces(map, place, ppu));

            var door = Picture(place, "door");
            var squares = new List<Vector2Int>(map.SquaresOf(MapGrid.Door));
            if (door != null && squares.Count > 0)
            {
                int left = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
                foreach (var s in squares) { left = Mathf.Min(left, s.x); right = Mathf.Max(right, s.x); bottom = Mathf.Max(bottom, s.y); }
                float width = (right - left + 1) * c + 4f, height = Height(door, width);
                var crack = Picture(place, "door-crack");
                var burst = Picture(place, "door-burst");
                pieces.Add(new Piece
                {
                    kind = MapGrid.Door,
                    centre = new Vector2((left + right + 1) * c / 2f, (bottom + 1) * c + 1f - height / 2f),
                    frames = new[] { Fit(door, width), Fit(crack, width) ?? Fit(door, width), Fit(burst, width * 2.4f) },
                });
            }
            return pieces;
        }

        /// <summary>
        /// The Forest's drawn trees and log: a tree top on every tree square, each turned, mirrored and shaded a
        /// little so the wood does not repeat, kept inside the field; and one log down each column of log
        /// squares, so two lie side by side across the river onto both banks.
        /// </summary>
        static List<Piece> ForestPieces(MapGrid map, PlaceSettings place, float ppu)
        {
            var pieces = new List<Piece>();
            float c = map.cell, field = MapGrid.Squares * c;
            var tree = Picture(place, "tree");
            if (tree != null)
            {
                float width = c * 1.65f;
                var sprite = Sprite.Create(tree, new Rect(0, 0, tree.width, tree.height), new Vector2(0.5f, 0.5f), tree.width / (width / ppu));
                foreach (var s in map.SquaresOf(MapGrid.Wall))
                {
                    int h = (s.x * 7 + s.y * 13) % 5;
                    var centre = new Vector2((s.x + 0.5f) * c + (h - 2) * 1.2f, (s.y + 0.5f) * c + (h % 2 - 0.5f) * 2.4f);
                    centre.x = Mathf.Clamp(centre.x, width / 2f, field - width / 2f);
                    centre.y = Mathf.Clamp(centre.y, width / 2f, field - width / 2f);
                    float shade = 0.84f + h * 0.04f;
                    pieces.Add(new Piece
                    {
                        kind = MapGrid.Wall, centre = centre, frames = new[] { sprite }, order = 1,
                        turn = (h - 2) * 25f + (s.y % 3) * 40f, flip = (s.x + s.y) % 2 == 0, tint = new Color(shade, shade, shade),
                    });
                }
            }
            // The river right across the field (its ends go under the trees), the water over the river squares
            // and the banks onto the ground either side. Under everything else.
            var river = Picture(place, "river");
            var wet = new List<Vector2Int>(map.SquaresOf(MapGrid.Water));
            wet.AddRange(map.SquaresOf(MapGrid.Log));
            if (river != null && wet.Count > 0)
            {
                int top = int.MaxValue, bottom = int.MinValue;
                foreach (var s in wet) { top = Mathf.Min(top, s.y); bottom = Mathf.Max(bottom, s.y); }
                pieces.Add(new Piece
                {
                    kind = MapGrid.Water, order = -1, centre = new Vector2(field / 2f, (top + bottom + 1) * c / 2f),
                    frames = new[] { Sprite.Create(river, new Rect(0, 0, river.width, river.height), new Vector2(0.5f, 0.5f), river.width / (field / ppu)) },
                });
            }
            // The corn put out under each stand.
            var corn = Picture(place, "corn-pile");
            if (corn != null)
            {
                var sprite = Sprite.Create(corn, new Rect(0, 0, corn.width, corn.height), new Vector2(0.5f, 0.5f), corn.width / (c * 1.4f / ppu));
                foreach (var s in map.SquaresOf(MapGrid.Bait))
                    pieces.Add(new Piece { kind = MapGrid.Bait, centre = new Vector2((s.x + 0.5f) * c, (s.y + 0.55f) * c), frames = new[] { sprite }, flip = s.x % 2 == 0 });
            }
            var log = Picture(place, "log");
            var squares = new List<Vector2Int>(map.SquaresOf(MapGrid.Log));
            if (log != null && squares.Count > 0)
            {
                var columns = new SortedDictionary<int, (int top, int bottom)>();
                foreach (var s in squares)
                    columns[s.x] = columns.TryGetValue(s.x, out var span) ? (Mathf.Min(span.top, s.y), Mathf.Max(span.bottom, s.y)) : (s.y, s.y);
                foreach (var pair in columns)
                {
                    // Sized by length, onto the banks; then widened to fill its column.
                    float length = (pair.Value.bottom - pair.Value.top + 1) * c + 22f, width = c - 1f;
                    float natural = length * log.width / log.height;
                    pieces.Add(new Piece
                    {
                        kind = MapGrid.Log, order = 0, flip = pair.Key % 2 == 0, widen = width / natural,
                        centre = new Vector2((pair.Key + 0.5f) * c, (pair.Value.top + pair.Value.bottom + 1) * c / 2f),
                        frames = new[] { Sprite.Create(log, new Rect(0, 0, log.width, log.height), new Vector2(0.5f, 0.5f), log.height / (length / ppu)) },
                    });
                }
            }
            return pieces;
        }

        /// <summary>
        /// The Town's drawn houses: a roof over each, stretched to the house and tinted its colour; and a shop front
        /// along the bottom, as wide as the house, standing on the street below it, squashed a little on a house
        /// too short for it so some roof always shows above. The outer ring of brick has neither.
        /// </summary>
        static List<Piece> TownPieces(MapGrid map, PlaceSettings place, float ppu)
        {
            var pieces = new List<Piece>();
            // A street with shops of its own has their fronts drawn by ShopViews, where they can change.
            var shop = place.shops != null && place.shops.Length > 0 ? null : Picture(place, "shopfront");
            var roof = Picture(place, "roof");
            if (shop == null && roof == null) return pieces;
            float c = map.cell;
            var blocks = Blocks(map);
            var boxes = new SortedDictionary<int, RectInt>();
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                {
                    int id = blocks[x, y];
                    if (id < 0 || id == OuterRing) continue;
                    if (!boxes.TryGetValue(id, out var box)) { boxes[id] = new RectInt(x, y, 1, 1); continue; }
                    int minX = Mathf.Min(box.xMin, x), minY = Mathf.Min(box.yMin, y), maxX = Mathf.Max(box.xMax, x + 1), maxY = Mathf.Max(box.yMax, y + 1);
                    boxes[id] = new RectInt(minX, minY, maxX - minX, maxY - minY);
                }
            foreach (var pair in boxes)
            {
                var box = pair.Value;
                if (roof != null)
                {
                    float roofWidth = box.width * c + 2f, roofHeight = box.height * c + 2f;
                    var tint = Color.Lerp(Roof(blocks, new Vector2Int(box.xMin, box.yMin)), Color.white, 0.2f);
                    pieces.Add(new Piece
                    {
                        kind = RoofPiece, tint = tint, tall = roofHeight / (roofWidth * roof.height / roof.width),
                        centre = new Vector2((box.xMin + box.xMax) * c / 2f, (box.yMin + box.yMax) * c / 2f),
                        frames = new[] { Sprite.Create(roof, new Rect(0, 0, roof.width, roof.height), new Vector2(0.5f, 0.5f), roof.width / (roofWidth / ppu)) },
                    });
                }
                if (shop == null) continue;
                float width = box.width * c + 4f, natural = width * shop.height / shop.width;
                float height = Mathf.Min(natural, box.height * c - 8f);
                pieces.Add(new Piece
                {
                    kind = Shop, tall = height / natural, order = 1,
                    centre = new Vector2((box.xMin + box.xMax) * c / 2f, box.yMax * c + 1f - height / 2f),
                    frames = new[] { Sprite.Create(shop, new Rect(0, 0, shop.width, shop.height), new Vector2(0.5f, 0.5f), shop.width / (width / ppu)) },
                });
            }
            return pieces;
        }

        /// <summary>
        /// The Farm's drawn fence and trees. The fence runs round the field where the painted one did, four
        /// stretches to a side (turned for the left and right), each sharing its end posts with the next; the
        /// trees stand where the painted ones did, each turned and mirrored a little.
        /// </summary>
        static List<Piece> FarmPieces(PlaceSettings place, float field, float ppu)
        {
            var pieces = new List<Piece>();
            var fence = Picture(place, "fence");
            if (fence != null)
            {
                const float inset = 34f;
                const int stretches = 4;
                float stretch = (field - inset * 2f) / stretches, width = stretch / (1f - FencePost);
                var sprite = Sprite.Create(fence, new Rect(0, 0, fence.width, fence.height), new Vector2(0.5f, 0.5f), fence.width / (width / ppu));
                for (int i = 0; i < stretches; i++)
                {
                    float along = inset + (i + 0.5f) * stretch;
                    bool flip = i % 2 == 1;
                    pieces.Add(new Piece { kind = FencePiece, frames = new[] { sprite }, flip = flip, centre = new Vector2(along, inset) });
                    pieces.Add(new Piece { kind = FencePiece, frames = new[] { sprite }, flip = !flip, centre = new Vector2(along, field - inset) });
                    pieces.Add(new Piece { kind = FencePiece, frames = new[] { sprite }, flip = flip, turn = 90f, centre = new Vector2(inset, along) });
                    pieces.Add(new Piece { kind = FencePiece, frames = new[] { sprite }, flip = !flip, turn = 90f, centre = new Vector2(field - inset, along) });
                }
            }
            // The barn stands with its doorstep where she slips in; frames: shut, open.
            var barn = place.barnDoor != Vector2.zero ? Picture(place, "barn") : null;
            var barnArea = new Rect();
            if (barn != null)
            {
                float height = BarnWidth * barn.height / barn.width;
                barnArea = new Rect(place.barnDoor.x - BarnWidth * BarnStep.x, place.barnDoor.y - height * BarnStep.y, BarnWidth, height);
                Sprite Side(string piece)
                {
                    var t = Picture(place, piece);
                    return t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width / (BarnWidth / ppu));
                }
                var shut = Side("barn");
                pieces.Add(new Piece
                {
                    kind = MapGrid.Barn, order = 2, centre = barnArea.center, frames = new[] { shut, Side("barn-open") ?? shut },
                    winter = Side("barn-winter"), winterOpen = Side("barn-open-winter"),
                });
            }
            var tree = Picture(place, "tree");
            if (tree != null)
            {
                const float width = 48f;
                var sprite = Sprite.Create(tree, new Rect(0, 0, tree.width, tree.height), new Vector2(0.5f, 0.5f), tree.width / (width / ppu));
                var snowy = Picture(place, "tree-winter");
                var winter = snowy == null ? null : Sprite.Create(snowy, new Rect(0, 0, snowy.width, snowy.height), new Vector2(0.5f, 0.5f), snowy.width / (width / ppu));
                var spots = PlaceholderArt.Trees;
                for (int i = 0; i < spots.Length; i++)
                {
                    var centre = spots[i] - new Vector2(0f, 4f);
                    centre.x = Mathf.Clamp(centre.x, width / 2f, field - width / 2f);
                    centre.y = Mathf.Clamp(centre.y, width / 2f, field - width / 2f);
                    if (barn != null && barnArea.Contains(centre)) continue;   // the barn stands there
                    pieces.Add(new Piece { kind = MapGrid.Wall, order = 1, frames = new[] { sprite }, winter = winter, centre = centre, flip = i % 2 == 0, turn = (i * 37 % 5 - 2) * 20f });
                }
            }
            return pieces;
        }

        /// <summary>How many wall squares in a line pass through <paramref name="s"/> in the direction (dx, dy).</summary>
        static int Run(MapGrid map, Vector2Int s, int dx, int dy)
        {
            int count = 1;
            for (int i = 1; map.At(s.x + dx * i, s.y + dy * i) == MapGrid.Wall; i++) count++;
            for (int i = 1; map.At(s.x - dx * i, s.y - dy * i) == MapGrid.Wall; i++) count++;
            return count;
        }

        /// <summary>
        /// A drawn wall piece from Resources/Places/(name)-wall: planks running left to right on green. Only its
        /// band of wood is used, shrunk once to the size it is drawn, and repeated along a wall with every
        /// other copy mirrored, so the joins never show.
        /// </summary>
        class WallPicture
        {
            Color[] texels;
            int across, along;
            float length;   // field pixels before it repeats

            public static WallPicture Load(PlaceSettings place, float thickness)
            {
                var texture = Resources.Load<Texture2D>("Places/" + place.name.ToLowerInvariant() + "-wall");
                if (texture == null || !texture.isReadable) return null;
                var source = texture.GetPixels32();
                int w = texture.width, h = texture.height, first = -1, last = -1;
                for (int y = 0; y < h; y++)
                {
                    int green = 0;
                    for (int x = 0; x < w; x++)
                    {
                        var px = source[y * w + x];
                        if (px.g > 180 && px.r < 120 && px.b < 120) green++;
                    }
                    if (green < w / 100) { if (first < 0) first = y; last = y; }
                }
                if (first < 0 || last - first < 8) return null;
                int inset = Mathf.RoundToInt((last - first) * 0.04f);   // its own thin outline: the game draws a chunky one
                first += inset;
                last -= inset;
                int band = last - first + 1;

                var picture = new WallPicture { across = Mathf.CeilToInt(thickness * 3f) };
                picture.length = thickness * w / band;
                picture.along = Mathf.CeilToInt(picture.length * 3f);
                picture.texels = new Color[picture.across * picture.along];
                for (int j = 0; j < picture.across; j++)
                for (int i = 0; i < picture.along; i++)
                {
                    // Average the block of source pixels this texel covers.
                    int sx0 = i * w / picture.along, sx1 = Mathf.Max(sx0 + 1, (i + 1) * w / picture.along);
                    int sy0 = last - (j + 1) * band / picture.across + 1, sy1 = Mathf.Max(sy0 + 1, last - j * band / picture.across + 1);
                    Color sum = Color.clear;
                    int count = 0;
                    for (int y = sy0; y < sy1; y++)
                    for (int x = sx0; x < sx1; x++) { sum += (Color)source[y * w + x]; count++; }
                    var colour = sum / count;
                    colour.a = 1f;
                    picture.texels[j * picture.along + i] = colour;
                }
                return picture;
            }

            /// <param name="distance">Field pixels along the wall.</param>
            /// <param name="side">0 at one face of the wall, 1 at the other.</param>
            public Color At(float distance, float side)
            {
                float t = Mathf.Repeat(distance / length, 2f);
                float u = t < 1f ? t : 2f - t;
                int i = Mathf.Clamp((int)(u * along), 0, along - 1);
                int j = Mathf.Clamp((int)(side * across), 0, across - 1);
                return texels[j * along + i];
            }
        }

        static Color Fill(char kind, bool indoor) =>
            kind == MapGrid.Crate ? C("#A7B3BC") : kind == MapGrid.Door ? C("#B23A2E") : C(indoor ? "#7B5133" : "#B98250");

        /// <summary>Planks running across the floor, a few loose bits of straw.</summary>
        static void Floor(Painter p, float size)
        {
            p.Rectangle(0, 0, size, size, C("#C99B66"));
            for (float y = 12f; y < size; y += 16f) p.Line(0, y, size, y, 1.2f, C("#A97C4B", 0.8f));
            var random = new System.Random(4);
            float R() => (float)random.NextDouble();
            for (float y = 12f; y < size; y += 16f)
                for (float x = R() * 90f; x < size; x += 70f + R() * 90f)
                    p.Line(x, y - 16f, x, y, 1.1f, C("#A97C4B", 0.7f));   // board ends
            for (int i = 0; i < 160; i++)
            {
                float x = R() * size, y = R() * size, angle = R() * Mathf.PI, length = 5f + R() * 7f;
                p.Line(x, y, x + Mathf.Cos(angle) * length, y + Mathf.Sin(angle) * length, 1.3f,
                    C(i % 3 == 0 ? "#F2D27A" : "#E3B95C", 0.85f));
            }
        }

        static void Detail(Painter p, MapGrid map, Vector2Int s, char kind, float c, bool indoor)
        {
            float x = s.x * c, y = s.y * c;
            if (kind == MapGrid.Crate)
            {
                for (int i = 1; i < 4; i++) p.Line(x + c * i / 4f, y + 3f, x + c * i / 4f, y + c - 3f, 1.6f, C("#6B7884"));
                p.Line(x + 2f, y + 3f, x + c - 2f, y + 3f, 1.2f, C("#DCE3E8", 0.9f));
            }
            else if (kind == MapGrid.Door)
            {
                // A barn door: white frame and a cross brace over each half.
                var white = C("#F4EBDD");
                bool leftEdge = map.At(s.x - 1, s.y) != MapGrid.Door, rightEdge = map.At(s.x + 1, s.y) != MapGrid.Door;
                p.Line(x + 2f, y + 2f, x + c - 2f, y + c - 2f, 2.2f, white);
                p.Line(x + c - 2f, y + 2f, x + 2f, y + c - 2f, 2.2f, white);
                p.Line(x, y + 2f, x + c, y + 2f, 2.2f, white);
                p.Line(x, y + c - 2f, x + c, y + c - 2f, 2.2f, white);
                if (leftEdge) p.Line(x + 2f, y, x + 2f, y + c, 2.2f, white);
                if (rightEdge) p.Line(x + c - 2f, y, x + c - 2f, y + c, 2.2f, white);
            }
            else
            {
                var plank = C(indoor ? "#5E3B23" : "#8F5F36");
                p.Line(x + 2f, y + c / 3f, x + c - 2f, y + c / 3f, 1.3f, plank);
                p.Line(x + 2f, y + c * 2f / 3f, x + c - 2f, y + c * 2f / 3f, 1.3f, plank);
                p.Line(x + 3f, y + 3f, x + c - 3f, y + 3f, 1.2f, C(indoor ? "#9C6C46" : "#D9A774", 0.8f));
            }
        }

        /// <summary>A low wooden trough with feed in it.</summary>
        static void Trough(Painter p, float x, float y, float c)
        {
            p.Outlined(Ink, 2f, () =>
            {
                p.RoundRect(x + 1f, y + 6f, c - 2f, c - 9f, 4f, C("#8E5B34"));
            });
            p.RoundRect(x + 4f, y + 9f, c - 8f, c - 15f, 3f, C("#D9A441"));
            for (int i = 0; i < 6; i++) p.Circle(x + 6f + i * 2.4f, y + 11f + (i % 2) * 2f, 1.4f, C("#F2C866"));
        }
    }
}
