using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// Where the next life begins, as a picture of the road: the Farm, the Town, the Forest and the Sanctuary in its
    /// clouds, which clear once she has got there. Each place has a wooden sign with its pigs under it: the freed ones
    /// in their coats, the others as pale shapes. A tap on a place she has reached, or on its plate on the road, sends
    /// her walking there, and Play begins there. The Sanctuary is picked in the same way, and then the button is "Visit!". The one that is picked has a bright
    /// outline and grows with a hop, and golden rings spread from the plate she stands on.
    /// </summary>
    public class RoadMap : MonoBehaviour
    {
        /// <summary>One place's spots on the picture, as shares of the window: its picture's foot, its sign, and where she stops on the road.</summary>
        struct Spot
        {
            public string picture;
            public Vector2 foot, sign, stop;
            public float width, signWidth, turned;
            public Spot(string picture, float fx, float fy, float width, float sx, float sy, float signWidth, float turned, float x, float y)
            {
                this.picture = picture; this.width = width; this.signWidth = signWidth; this.turned = turned;
                foot = new Vector2(fx, fy); sign = new Vector2(sx, sy); stop = new Vector2(x, y);
            }
        }

        // Upright, the road climbs the window; on a wide one it runs from left to right.
        static readonly Spot[] Tall =
        {
            new Spot("farm-barn", 0.270f, 0.790f, 208, 0.275f, 0.816f, 190, 2f, 0.60f, 0.806f),
            new Spot("town-shopfront", 0.745f, 0.607f, 190, 0.745f, 0.635f, 180, -2f, 0.42f, 0.572f),
            new Spot("forest-stand", 0.800f, 0.325f, 112, 0.290f, 0.385f, 190, 2f, 0.66f, 0.366f),
        };
        static readonly Vector2[] TallRoad =
        {
            new Vector2(0.33f, 0.745f), new Vector2(0.60f, 0.806f), new Vector2(0.84f, 0.715f), new Vector2(0.72f, 0.620f), new Vector2(0.42f, 0.572f),
            new Vector2(0.25f, 0.490f), new Vector2(0.44f, 0.420f), new Vector2(0.66f, 0.366f), new Vector2(0.665f, 0.290f), new Vector2(0.58f, 0.245f), new Vector2(0.56f, 0.205f),
        };
        static readonly int[] TallStops = { 1, 4, 7, 10 };
        static readonly Spot[] Wide =
        {
            new Spot("farm-barn", 0.155f, 0.575f, 228, 0.155f, 0.625f, 200, 2f, 0.285f, 0.755f),
            new Spot("town-shopfront", 0.450f, 0.405f, 220, 0.450f, 0.455f, 190, -2f, 0.500f, 0.700f),
            new Spot("forest-stand", 0.670f, 0.440f, 122, 0.670f, 0.490f, 200, 2f, 0.775f, 0.765f),
        };
        static readonly Vector2[] WideRoad =
        {
            new Vector2(0.185f, 0.490f), new Vector2(0.285f, 0.755f), new Vector2(0.390f, 0.790f), new Vector2(0.500f, 0.700f), new Vector2(0.590f, 0.620f),
            new Vector2(0.670f, 0.720f), new Vector2(0.775f, 0.765f), new Vector2(0.880f, 0.660f), new Vector2(0.860f, 0.480f), new Vector2(0.795f, 0.365f), new Vector2(0.785f, 0.280f),
        };
        static readonly int[] WideStops = { 1, 3, 6, 10 };

        /// <summary>The Sanctuary's sign: how far down its top is, as a share of the window, and its size. Upright it hangs under the shelter on the left, wide on the right.</summary>
        const float TallSign = 0.190f, WideSign = 0.255f, EndWidth = 202f, EndHeight = 48f;

        /// <summary>Trees and such: picture, x, y (shares of the window) and width.</summary>
        static readonly (string picture, float x, float y, float width)[] TallTrees =
        {
            ("forest-tree", 0.09f, 0.315f, 86), ("forest-tree", 0.92f, 0.290f, 92), ("forest-tree", 0.24f, 0.290f, 72), ("forest-tree", 0.36f, 0.310f, 60), ("forest-tree", 0.95f, 0.425f, 80),
            ("farm-tree", 0.07f, 0.605f, 72), ("farm-tree", 0.93f, 0.840f, 80), ("farm-hay", 0.60f, 0.845f, 74), ("town-hedge", 0.80f, 0.500f, 56), ("town-hedge", 0.90f, 0.512f, 50),
        };
        static readonly (string picture, float x, float y, float width)[] WideTrees =
        {
            ("forest-tree", 0.575f, 0.330f, 92), ("forest-tree", 0.955f, 0.470f, 100), ("forest-tree", 0.940f, 0.780f, 92), ("forest-tree", 0.545f, 0.200f, 76), ("forest-tree", 0.975f, 0.385f, 80),
            ("farm-tree", 0.040f, 0.700f, 84), ("farm-tree", 0.280f, 0.330f, 84), ("farm-tree", 0.060f, 0.200f, 80), ("farm-hay", 0.215f, 0.905f, 84), ("town-hedge", 0.345f, 0.520f, 58), ("town-hedge", 0.690f, 0.930f, 58),
        };

        const float SowSize = 108f, WalkSeconds = 1.1f, StepLength = 26f;
        const int Between = 24;   // points of the road between two corners

        RectTransform sow;
        PigPicture sowPicture;
        float steps, faced = 1f;
        Vector2 stood;
        List<Vector2> path;
        int[] stops;
        readonly List<RectTransform> clouds = new List<RectTransform>();
        float at, from, to, walked = 1f, time;

        /// <summary>The place she is sent to, by its number along the road; the Sanctuary comes after the last.</summary>
        public int Chosen { get; private set; }

        /// <param name="chosen">The place she stands at; she comes walking from the one before it.</param>
        /// <param name="here">Where the life in play is, or -1 when there is none: there the button carries on with it.</param>
        public static RoadMap Build(RectTransform page, IReadOnlyList<StartChoice> road, int chosen, bool arrived, bool sanctuary, Action<int> choose, Action play, Action leave, int here = -1)
        {
            var map = page.gameObject.AddComponent<RoadMap>();
            map.here = here;
            map.Paint(page, road, sanctuary, choose, play, leave);
            map.Chosen = chosen;
            map.to = map.at = map.StopOf(chosen);
            if (!arrived && Application.isPlaying)
            {
                map.at = map.from = chosen > 0 ? map.StopOf(chosen - 1) : 0f;
                map.walked = 0f;
            }
            map.Stand();
            map.Tell();
            map.Light();
            return map;
        }

        float StopOf(int place) => stops[Mathf.Min(place, stops.Length - 1)] * Between;

        /// <summary>Sends her to another place along the road.</summary>
        public void WalkTo(int place)
        {
            Chosen = place;
            from = at;
            to = StopOf(place);
            walked = 0f;
            if (!Application.isPlaying) { walked = 1f; at = to; }
            Stand();
            Tell();
            Light();
        }

        int here = -1, end;
        Text playWord, playNote;

        /// <summary>What the button will do where she stands.</summary>
        void Tell()
        {
            bool visit = Chosen == end;
            if (here < 0) { UiKit.Refit(playWord, visit ? "Visit!" : "Play!", 40); return; }
            UiKit.Refit(playWord, visit ? "Visit!" : Chosen == here ? "Resume" : "Start here", visit ? 40 : 34);
            UiKit.Refit(playNote, visit ? "Her life waits while she rests there." : Chosen == here ? "Her life here waits for you." : "A new life begins. All friends stay free!", 17);
        }

        static Texture2D Load(string name) => Resources.Load<Texture2D>("Places/" + name);

        static Image Picture(Transform parent, string name, float x, float foot, float width, bool shade = true)
        {
            var texture = Load(name);
            if (texture == null) return null;
            float height = width * texture.height / texture.width;
            if (shade) UiKit.Node("Shade", parent, x - width * 0.52f, foot - width * 0.16f, width * 1.04f, width * 0.26f).gameObject.AddComponent<Image>().sprite = UiKit.Shadow;
            var image = UiKit.Node(name, parent, x - width / 2f, foot - height, width, height).gameObject.AddComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            return image;
        }

        /// <summary>A smooth way through every corner of the road.</summary>
        static List<Vector2> Smooth(IReadOnlyList<Vector2> corners, Vector2 size)
        {
            var path = new List<Vector2>();
            Vector2 At(int i) => Vector2.Scale(corners[Mathf.Clamp(i, 0, corners.Count - 1)], size);
            for (int i = 0; i < corners.Count - 1; i++)
                for (int k = 0; k < Between; k++)
                {
                    float u = k / (float)Between;
                    Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                    path.Add(0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u));
                }
            path.Add(At(corners.Count - 1));
            return path;
        }

        static Texture2D dirt, gold;

        static Texture2D RoadProfile(string middle, string side) => MeshPicture.Profile(off =>
            off > 0.88f ? Painter.Hex("#4A2A20") : Color.Lerp(Painter.Hex(middle), Painter.Hex(side), Mathf.SmoothStep(0f, 1f, (off - 0.70f) / 0.06f)));

        void Paint(RectTransform page, IReadOnlyList<StartChoice> road, bool sanctuary, Action<int> choose, Action play, Action leave)
        {
            Vector2 size = page.sizeDelta;
            float w = size.x, h = size.y;
            bool tall = h > w;
            var spots = tall ? Tall : Wide;
            stops = tall ? TallStops : WideStops;
            end = road.Count;
            path = Smooth(tall ? TallRoad : WideRoad, size);

            // The land: meadow, and the woods' floor where the Forest is.
            const float tile = 480f;
            MeshPicture.Ground("Meadow", page, Load("farm-floor"), new Rect(0, 0, w, h), tile);
            var woods = tall ? new Rect(0, h * 0.10f, w, h * 0.38f) : new Rect(w * 0.54f, 0, w * 0.46f, h);
            MeshPicture.Ground("Woods", page, Load("forest-floor"), woods, tile, p => tall
                ? Mathf.Min((p.y - woods.y) / 60f, (woods.yMax - p.y) / 70f) + 0.25f * Mathf.Sin(p.x / 47f)
                : (p.x - woods.x) / 90f + 0.25f * Mathf.Sin(p.y / 47f));
            var meadow = Load("sanctuary-meadow");
            if (sanctuary && meadow != null)
            {
                // The clouds have cleared: there it is, right across an upright window, in the corner of a wide one.
                float shape = meadow.width / (float)meadow.height;
                float wide = tall ? w : Mathf.Min(h * 0.40f * shape, w * 0.45f), high = Mathf.Min(wide / shape, h * 0.40f), mx = w - wide;
                MeshPicture.Ground("Sanctuary", page, meadow, new Rect(mx, 0, wide, high), wide, p =>
                    Mathf.Min((high - p.y) / 60f, tall ? 1f : (p.x - mx) / 60f), !tall);   // wide, its shelter stands on the right, over the sign
            }

            places.Clear();
            taps.Clear();

            int furthest = 0;
            for (int i = 0; i < road.Count; i++) if (road[i].reached) furthest = i;
            if (dirt == null) dirt = RoadProfile("#F3D294", "#DDB273");
            if (gold == null) gold = RoadProfile("#FFE36B", "#F7C343");
            MeshPicture.Band("Road", page, path, 62f, dirt);
            int been = sanctuary ? path.Count : (int)StopOf(furthest) + 1;
            MeshPicture.Band("Road Walked", page, path.GetRange(0, been), 62f, gold);
            for (int i = 8; i < path.Count; i += 7)
                UiKit.Box(page, path[i].x - 4f, path[i].y - 3f, 8, 6, i < been ? Painter.Hex("#FFFBE6") : Painter.Hex("#C99D60"), UiKit.Shape.Fill);

            foreach (var (picture, x, y, width) in tall ? TallTrees : WideTrees)
                // Drawn from the front for the map ("map-farm-tree"), or else the field's, seen from above.
                Picture(page, Load("map-" + picture) != null ? "map-" + picture : picture, x * w, y * h + width / 2f, width);

            // Behind the Forest's stand, over the end of the road.
            if (!sanctuary) Clouds(page, tall, w, h, tall ? new Vector2(w / 2f, h * 0.15f) : new Vector2(w * 0.83f, h * 0.23f));
            for (int i = 0; i < road.Count && i < spots.Length; i++) PlaceButton(page, road[i], spots[i], size, i, choose, i > 0 && !road[i].reached && road[i - 1].reached ? ToOpen(road[i - 1].toGo) : "");

            // The Sanctuary at the end of the road: its board, and what stands over it, can be tapped like a place.
            float signX = tall ? 10f : w - EndWidth - 10f, signY = h * (tall ? TallSign : WideSign);
            var home = new Place();
            places.Add(home);
            var board = new Rect(signX, signY, EndWidth, EndHeight);
            Outline(home, page, board, 8f, Painter.Hex("#FFB814", 0.75f), -2f);
            Outline(home, page, board, 5f, Painter.Hex("#FFFDF0"), -2f);
            UiKit.Sign(page, board.x, board.y, board.width, board.height, "The " + Journey.End, 29, -2f);
            if (sanctuary) TapSpot(page, Journey.End, new Rect(board.x, 30f, board.width, board.yMax - 30f), true, end, choose);
            var last = road[road.Count - 1];
            string gate = sanctuary ? "" : !last.reached ? "friends open the road" : last.toGo > 0 ? ToOpen(last.toGo) : "the road is open!";
            if (gate.Length > 0) UiKit.Word(page, board.center.x - 110f, signY + 48f, 220, 24, gate, 19, Look.Cream, tilt: 0f);

            // The rings lie on the road, under the plates.
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = UiKit.Centre(UiKit.Node("Ring", page, 0, 0, 92, 38)).gameObject.AddComponent<Image>();
                rings[i].sprite = RingSprite();
                rings[i].raycastTarget = false;
            }
            // A plate at every place, golden where she can begin; she stands on one. The Sanctuary's comes out of the clouds with it.
            for (int i = 0; i < (sanctuary ? end + 1 : end) && i < stops.Length; i++)
            {
                bool reached = i == end || road[i].reached;
                var stop = path[(int)StopOf(i)];
                var plate = UiKit.Node("Plate", page, stop.x - 46f, stop.y - 20f, 92, 40).gameObject.AddComponent<Image>();
                plate.sprite = PlateSprite();
                plate.raycastTarget = false;
                if (!reached) plate.color = Painter.Hex("#C9C3BA");
                // The plate can be tapped like its place, and by a thumb: the part that takes it is bigger.
                TapSpot(page, (i == end ? Journey.End : road[i].name) + " Plate", new Rect(stop.x - 58f, stop.y - 46f, 116, 84), reached, i, choose);
            }
            sowPicture = PigPicture.Make(page, "Her", CharacterArt.Load("sow-happy", 70f, 20f), 0, 0, SowSize, SowSize);
            sow = UiKit.Pivot(sowPicture.rectTransform, 0.5f, 0.02f);

            float bottom = h - (tall ? 16f : 22f);
            playWord = UiKit.Button(page, w / 2f - 125, bottom - 62, 250, 62, "Play!", UiKit.Go, UiKit.OnAccent, play, 40).GetComponentInChildren<Text>();
            if (here >= 0) playNote = UiKit.Word(page, w / 2f - 190, bottom - 92, 380, 26, "", 17, Look.Cream, tilt: 0f);
            UiKit.Button(page, tall ? 20 : 26, bottom - 54, 78, 50, "Back", UiKit.Panel, UiKit.Ink, leave, 18);
        }

        /// <summary>"2 more to open": the friends still missing before the road goes on to a place.</summary>
        static string ToOpen(int friends) => $"{friends} more to open";

        /// <summary>A place on the road: its picture, its sign and its pigs, all of it one button.</summary>
        void PlaceButton(RectTransform page, StartChoice stop, Spot spot, Vector2 size, int index, Action<int> choose, string gate)
        {
            Vector2 foot = Vector2.Scale(spot.foot, size), sign = Vector2.Scale(spot.sign, size);
            const float signHeight = 44f, trayHeight = 50f;
            float pitch = Mathf.Min(36f, 224f / Mathf.Max(1, stop.pigs.Count)), tray = pitch * stop.pigs.Count + 20f;
            float half = Mathf.Max(spot.signWidth, tray) / 2f + 2f;
            sign.x = Mathf.Clamp(sign.x, half + 9f, size.x - half - 9f);
            var picture = Load(spot.picture);
            bool above = picture != null && Mathf.Abs(foot.x - sign.x) < 60f;
            // The button is the sign and the pigs, and the picture too when it stands right over them.
            float top = above ? foot.y - spot.width * picture.height / picture.width : sign.y;
            if (above) half = Mathf.Max(half, spot.width / 2f);
            var area = new Rect(sign.x - half, top, half * 2f, sign.y + signHeight + trayHeight - 2f - top);
            var place = new Place();
            places.Add(place);
            taps.Add(area);
            if (!above && picture != null)
            {
                Stands(place, page, spot, foot, stop.reached);
                float tall = spot.width * picture.height / picture.width;
                TapSpot(page, stop.name + " Picture", new Rect(foot.x - spot.width / 2f, foot.y - tall, spot.width, tall), stop.reached, index, choose);
            }

            var root = UiKit.Node(stop.name, page, area.x, area.y, area.width, area.height);
            var face = UiKit.Centre(UiKit.Node("Face", root, 0, 0, area.width, area.height));
            face.gameObject.AddComponent<Image>().color = Color.clear;   // takes the press
            if (above) Stands(place, face, spot, foot - area.position, stop.reached);
            // Behind the pigs and the sign, first the gold and then the white of their outline.
            float signTop = sign.y - area.y;
            foreach (var (grown, colour) in new[] { (8f, Painter.Hex("#FFB814", 0.75f)), (5f, Painter.Hex("#FFFDF0")) })
            {
                Outline(place, face, new Rect(area.width / 2f - tray / 2f, signTop + signHeight - 6f, tray, trayHeight), grown, colour, 0f);
                Outline(place, face, new Rect(area.width / 2f - spot.signWidth / 2f, signTop, spot.signWidth, signHeight), grown, colour, spot.turned);
            }

            var pigs = UiKit.Sheet("Pigs", face, area.width / 2f - tray / 2f, sign.y - area.y + signHeight - 6f, tray, trayHeight, UiKit.Tray).transform;
            for (int i = 0; i < stop.pigs.Count; i++)
            {
                var (name, free) = stop.pigs[i];
                float side = Mathf.Min(32f, pitch + 4f);
                var pig = UiKit.Node(name, pigs, 10f + (i + 0.5f) * pitch - side / 2f, (trayHeight - UiKit.BoardLip - side) / 2f + 4f, side, side).gameObject.AddComponent<Image>();
                pig.preserveAspect = true;
                pig.raycastTarget = false;
                pig.sprite = (free ? PigCoats.Standing(name, 51f, 14f) : null) ?? Shape();
                if (!free) pig.color = Painter.Hex("#A98560", 0.78f);
            }
            var words = UiKit.Sign(face, area.width / 2f - spot.signWidth / 2f, sign.y - area.y, spot.signWidth, signHeight, "The " + stop.name, 30, spot.turned);
            var board = words.transform.parent.GetComponent<Image>();
            if (!stop.reached) board.color = Painter.Hex("#B9B0A8");

            if (gate.Length > 0) UiKit.Word(face, area.width / 2f - 100f, sign.y - area.y - 24f, 200, 26, gate, 21, Look.Gold, tilt: 0f);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = board;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = stop.reached;
            button.onClick.AddListener(() => choose(index));
            ButtonFeel.On(root.gameObject, face);
        }

        static void Shade(Image picture, bool reached)
        {
            if (picture != null && !reached) picture.color = Painter.Hex("#C9C3BA");
        }

        /// <summary>What of a place lights up or grows when it is picked.</summary>
        class Place
        {
            public readonly List<Image> outlines = new List<Image>();
            public readonly List<RectTransform> stands = new List<RectTransform>();
            public float grown;
        }

        readonly List<Place> places = new List<Place>();
        readonly Image[] rings = new Image[2];
        /// <summary>What can be tapped already, so no two lie over each other.</summary>
        readonly List<Rect> taps = new List<Rect>();
        float litFor;
        const float RingSeconds = 1.8f;

        /// <summary>An unseen button over something of a place that isn't its sign.</summary>
        void TapSpot(RectTransform page, string name, Rect at, bool reached, int index, Action<int> choose)
        {
            foreach (var other in taps)
            {
                if (!at.Overlaps(other)) continue;
                // Give way on the side where the least is lost.
                float left = other.xMax - at.xMin, right = at.xMax - other.xMin, top = other.yMax - at.yMin, bottom = at.yMax - other.yMin;
                float least = Mathf.Min(Mathf.Min(left, right), Mathf.Min(top, bottom));
                if (least == left) at.xMin = other.xMax + 0.5f;
                else if (least == right) at.xMax = other.xMin - 0.5f;
                else if (least == top) at.yMin = other.yMax + 0.5f;
                else at.yMax = other.yMin - 0.5f;
            }
            taps.Add(at);
            var spot = UiKit.Node(name, page, at.x, at.y, at.width, at.height).gameObject;
            var image = spot.AddComponent<Image>();
            image.color = Color.clear;
            var button = spot.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = reached;
            button.onClick.AddListener(() => choose(index));
        }

        /// <summary>The room round a building in its outline picture ("map-lit-farm-barn"), as a share of the building's width.</summary>
        const float LitRoom = 0.12f;

        /// <summary>A place's building with its outline behind it; both grow from the foot.</summary>
        void Stands(Place place, Transform parent, Spot spot, Vector2 foot, bool reached)
        {
            var shape = Load("map-lit-" + spot.picture);
            Image light = null;
            if (shape != null)
            {
                float wide = spot.width * (1f + LitRoom * 2f), high = wide * shape.height / shape.width, room = spot.width * LitRoom;
                light = UiKit.Node("Outline", parent, foot.x - wide / 2f, foot.y - high + room, wide, high).gameObject.AddComponent<Image>();
                light.sprite = Sprite.Create(shape, new Rect(0, 0, shape.width, shape.height), new Vector2(0.5f, 0.5f));
                light.raycastTarget = false;
                place.outlines.Add(light);
                place.stands.Add(UiKit.Pivot(light.rectTransform, 0.5f, room / high));
            }
            var building = Picture(parent, spot.picture, foot.x, foot.y, spot.width);
            if (building == null) return;
            Shade(building, reached);
            place.stands.Add(UiKit.Pivot(building.rectTransform, 0.5f, 0f));
            // The ground's shade lies under the outline too.
            if (light != null) light.transform.SetSiblingIndex(building.transform.GetSiblingIndex() - 1);
        }

        static void Outline(Place place, Transform parent, Rect r, float grown, Color colour, float turned)
        {
            var image = UiKit.Sheet("Outline", parent, r.x - grown, r.y - grown, r.width + grown * 2f, r.height + grown * 2f, UiKit.Halo);
            image.color = colour;
            UiKit.Centre(image.rectTransform).localRotation = Quaternion.Euler(0f, 0f, turned);
            place.outlines.Add(image);
        }

        /// <summary>Lights up the place that is picked, and no other.</summary>
        void Light()
        {
            litFor = 0f;
            for (int i = 0; i < places.Count; i++)
                foreach (var outline in places[i].outlines) outline.enabled = i == Chosen;
            Glow(0f);
        }

        /// <summary>The picked building hops up to its bigger size and the others settle back; rings spread from her plate.</summary>
        void Glow(float seconds)
        {
            litFor += seconds;
            for (int i = 0; i < places.Count; i++)
            {
                var place = places[i];
                place.grown = Mathf.MoveTowards(place.grown, i == Chosen ? 1f : 0f, seconds / 0.32f);
                float size = 1f + 0.07f * (i == Chosen ? ButtonFeel.Back(place.grown, 6f) : place.grown);
                foreach (var stands in place.stands) stands.localScale = new Vector3(size, size, 1f);
            }
            if (path == null || Chosen >= stops.Length) return;
            var at = path[(int)StopOf(Chosen)];
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] == null) continue;
                // Once she has got there.
                float t = litFor / RingSeconds - i / (float)rings.Length;
                bool on = walked >= 1f && t >= 0f;
                rings[i].enabled = on;
                if (!on) continue;
                t = Mathf.Repeat(t, 1f);
                rings[i].rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
                rings[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.9f, 1f - (1f - t) * (1f - t));
                rings[i].color = new Color(1f, 1f, 1f, 1f - t * t);
            }
        }

        static Sprite ringPicture;

        /// <summary>A ring lying on the road: white with a golden rim.</summary>
        static Sprite RingSprite()
        {
            if (ringPicture != null) return ringPicture;
            const int w = 276, h = 114;
            var pixels = new Color32[w * h];
            Color white = Painter.Hex("#FFFDF0"), gold = Painter.Hex("#FFB814");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                    float off = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.88f) / 0.11f;   // 0 in the middle of the ring, 1 at its rims
                    var c = Color.Lerp(white, gold, Mathf.Clamp01((off - 0.45f) / 0.15f));
                    c.a = Mathf.Clamp01((1f - off) / 0.15f);
                    pixels[y * w + x] = c;
                }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return ringPicture = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Sprite shape, cloud, platePicture;

        /// <summary>A pig as a plain white shape, for the ones still waiting: tint it.</summary>
        static Sprite Shape()
        {
            if (shape != null) return shape;
            var drawn = Resources.Load<Texture2D>("Characters/sow-calm");
            if (drawn == null || !drawn.isReadable) return null;
            var pixels = drawn.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            var texture = new Texture2D(drawn.width, drawn.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return shape = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }

        static Sprite PlateSprite()
        {
            if (platePicture != null) return platePicture;
            var p = new Painter(new Rect(0, 0, 92, 40));
            p.Ellipse(46, 22, 46, 18, Painter.Hex("#4A2A20"));
            p.Ellipse(46, 21.5f, 43, 15.5f, Painter.Hex("#E8862B"));
            p.Ellipse(46, 17, 43, 14, Painter.Hex("#FFCE54"));
            p.Ellipse(46, 17, 34, 10, Painter.Hex("#FFE07F"));
            return platePicture = p.ToSprite(1f);
        }

        /// <summary>One storybook cloud: puffs with a pale blue edge and underside.</summary>
        static Sprite CloudSprite()
        {
            if (cloud != null) return cloud;
            const int w = 320, h = 180;
            var puffs = new[] { new Vector3(70, 112, 48), new Vector3(118, 78, 58), new Vector3(182, 66, 60), new Vector3(240, 96, 54), new Vector3(180, 122, 50), new Vector3(120, 124, 46), new Vector3(272, 128, 36), new Vector3(46, 134, 32) };
            var pixels = new Color32[w * h];
            Color edge = Painter.Hex("#A9CBE0"), under = Painter.Hex("#D5E7F0"), white = Painter.Hex("#FFFEFA");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float inside = -99f, lit = -99f;
                    foreach (var puff in puffs)
                    {
                        float dx = x - puff.x;
                        inside = Mathf.Max(inside, puff.z - Mathf.Sqrt(dx * dx + (y - puff.y) * (y - puff.y)));
                        lit = Mathf.Max(lit, puff.z - 7f - Mathf.Sqrt(dx * dx + (y - puff.y + 9f) * (y - puff.y + 9f)));
                    }
                    var c = Color.Lerp(edge, Color.Lerp(under, white, Mathf.Clamp01(lit / 3f + 0.5f)), Mathf.Clamp01(inside - 4f));
                    c.a = Mathf.Clamp01(inside + 0.5f);
                    pixels[(h - 1 - y) * w + x] = c;
                }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return cloud = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        void Clouds(RectTransform page, bool tall, float w, float h, Vector2 end)
        {
            // Rows from the back to the front, thickest at the top of the window.
            var puffs = new List<Vector3>();
            if (tall)
            {
                for (float x = -70f, i = 0; x < w; x += 120f, i++) puffs.Add(new Vector3(x, end.y - 175f - (i % 2) * 26f, 230f));
                for (float x = -110f, i = 0; x < w; x += 135f, i++) puffs.Add(new Vector3(x, end.y - 105f + (i % 2) * 18f, 220f));
                puffs.Add(new Vector3(-90f, end.y - 40f, 210f));
                puffs.Add(new Vector3(w - 125f, end.y - 34f, 215f));
                puffs.Add(new Vector3(w / 2f - 190f, end.y - 48f, 200f));
                puffs.Add(new Vector3(w / 2f - 10f, end.y - 44f, 200f));
            }
            else
            {
                for (int i = 0; i < 4; i++) puffs.Add(new Vector3(end.x - 260f + i * 118f, end.y - 190f - (i % 2) * 16f, 240f));
                for (int i = 0; i < 4; i++) puffs.Add(new Vector3(end.x - 290f + i * 128f, end.y - 112f + (i % 2) * 14f, 230f));
                puffs.Add(new Vector3(end.x - 210f, end.y - 58f, 210f));
                puffs.Add(new Vector3(end.x + 6f, end.y - 54f, 210f));
            }
            foreach (var puff in puffs)
            {
                var image = UiKit.Node("Cloud", page, puff.x, puff.y, puff.z, puff.z * 0.5625f).gameObject.AddComponent<Image>();
                image.sprite = CloudSprite();
                image.raycastTarget = false;
                clouds.Add(image.rectTransform);
                drift.Add(puff.x);
            }
        }

        readonly List<float> drift = new List<float>();

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            time += dt;
            Glow(dt);
            if (walked < 1f)
            {
                walked = Mathf.Min(1f, walked + dt / WalkSeconds);
                at = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, walked));
            }
            for (int i = 0; i < clouds.Count; i++)
                clouds[i].anchoredPosition = new Vector2(drift[i] + 7f * Mathf.Sin(time * 0.35f + i * 1.7f), clouds[i].anchoredPosition.y);
            Stand();
        }

        /// <summary>Puts her where she is on the road: walking, or happy on her plate.</summary>
        void Stand()
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, path.Count - 2);
            var p = Vector2.Lerp(path[i], path[i + 1], at - i);
            bool walking = walked < 1f;
            // Her steps follow the ground she covers, and she is glad to be there.
            if (walking && stood != default) steps += (p - stood).magnitude / StepLength * Mathf.PI;
            else if (sowPicture.Walking) { sowPicture.Motion.Wag(1.6f); sowPicture.Motion.Nod(); }
            stood = p;
            sowPicture.Walking = walking;
            sowPicture.Phase = steps;
            // She faces the way she goes (the drawing looks to the left).
            float ahead = (path[i + 1].x - path[i].x) * Mathf.Sign(to - from);
            float facing = walking && ahead > 0.2f ? -1f : 1f;
            if (facing != faced) { faced = facing; sowPicture.Motion.Turned(); }
            float hop = walking ? Mathf.Abs(Mathf.Sin(steps)) * 3f : 0f;
            sow.anchoredPosition = new Vector2(p.x, -(p.y + 6f) + hop);
            sow.localScale = new Vector3(facing, 1f, 1f);
        }
    }

    public partial class Screens
    {
        /// <summary>Where the next life begins: the road she has walked, with her standing where the last one got to.</summary>
        /// <param name="carryOn">A life is in play and waits: this goes on with it, when she stays where she is.</param>
        public void ShowWhereTo(Action leave, Action carryOn = null)
        {
            overGame = bare = false;
            int chosen = -1, here = -1;
            Show(Screen_.Road, page =>
            {
                var road = menu.road != null ? menu.road() : menu.starts();
                bool first = chosen < 0;
                if (first)
                {
                    chosen = 0;
                    for (int i = 0; i < road.Count; i++) if (road[i].picked) chosen = i;
                    if (carryOn != null) here = chosen;
                }
                void Begin()
                {
                    if (chosen == road.Count) menu.visit();
                    else if (chosen == here) carryOn();
                    else menu.startAt(road[chosen].place);
                }
                RoadMap map = null;
                map = RoadMap.Build(page, road, chosen, !first, CanVisit,
                    place =>
                    {
                        // A tap where she already stands begins there; anywhere else she walks over first.
                        if (place == chosen) Begin();
                        else map.WalkTo(chosen = place);
                    },
                    Begin, leave, here);
            }, leave);
        }
    }
}
