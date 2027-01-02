using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws a place's floor, walls and drawn pieces (crates, troughs, the door), the mud wallows and the hay pile.</summary>
    public class TerrainViews : MonoBehaviour
    {
        float fieldSize, hayRadius;
        Transform hayRoot;
        SpriteRenderer hayBack, hayFront, walls, floor, floorSnow, wallSnow;
        float floorShade = 1f;
        HayWind hayWind;
        readonly System.Collections.Generic.List<GameObject> mudViews = new System.Collections.Generic.List<GameObject>();
        readonly System.Collections.Generic.Dictionary<int, Sprite> wallSprites = new System.Collections.Generic.Dictionary<int, Sprite>();
        readonly System.Collections.Generic.Dictionary<int, Sprite> floorSprites = new System.Collections.Generic.Dictionary<int, Sprite>();
        int shownPlace = -1;

        /// <summary>Each place's drawn pieces, made the first time she is there.</summary>
        readonly System.Collections.Generic.Dictionary<int, GameObject> pieceSets = new System.Collections.Generic.Dictionary<int, GameObject>();
        readonly System.Collections.Generic.Dictionary<int, (SpriteRenderer renderer, Sprite[] frames, Vector3 home)> doors =
            new System.Collections.Generic.Dictionary<int, (SpriteRenderer, Sprite[], Vector3)>();
        readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<SpriteRenderer>> posters =
            new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<SpriteRenderer>>();
        /// <summary>The Farm's trees under snow, faded in over the green ones.</summary>
        readonly System.Collections.Generic.List<SpriteRenderer> snowy = new System.Collections.Generic.List<SpriteRenderer>();
        /// <summary>The barn: its picture and its snow, each shut and open, with the light on its doorstep.</summary>
        SpriteRenderer barn, barnSnow, barnLight, barnCircle;
        PlaceArt.Piece barnPiece;
        float barnGlow;
        float posterPop;
        SpriteRenderer burst;
        float burstAge = -1f;
        const float BurstSeconds = 0.9f;

        public void Init(GameConfig config)
        {
            fieldSize = config.fieldSize;
            hayRadius = config.hayRadius;
            float ppu = HappyHerdGame.PixelsPerUnit;
            // The drawn wallow if there is one, as wide as the painted one.
            var mudPicture = Resources.Load<Texture2D>("Places/farm-mud");
            var mud = mudPicture != null
                ? Sprite.Create(mudPicture, new Rect(0, 0, mudPicture.width, mudPicture.height), new Vector2(0.5f, 0.5f), mudPicture.width / (config.mudRadius * 2.6f / ppu))
                : NatureArt.Mud(config.mudRadius, ppu);
            foreach (var spot in config.mudSpots)
            {
                var view = HappyHerdGame.Make("Mud", mud, 1, transform);
                view.position = HappyHerdGame.ToWorld(spot, fieldSize);
                mudViews.Add(view.gameObject);
            }
            // Above the grass and mud, below everyone walking about.
            floor = HappyHerdGame.Make("Floor", null, -2, transform).GetComponent<SpriteRenderer>();
            floor.transform.position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            walls = HappyHerdGame.Make("Walls", null, -1, transform).GetComponent<SpriteRenderer>();
            floorSnow = HappyHerdGame.Make("Floor in the Snow", null, -2, transform).GetComponent<SpriteRenderer>();
            wallSnow = HappyHerdGame.Make("Snow on the Walls", null, 0, transform).GetComponent<SpriteRenderer>();
            floorSnow.transform.position = wallSnow.transform.position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            walls.transform.position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);

            hayRoot = new GameObject("Hay").transform;
            hayRoot.SetParent(transform, false);
            hayBack = HappyHerdGame.Make("Hay Back", NatureArt.DrawnHay("farm-hay", hayRadius, ppu) ?? NatureArt.HayBack(hayRadius, ppu), 5, hayRoot).GetComponent<SpriteRenderer>();
            hayFront = HappyHerdGame.Make("Hay Front", NatureArt.DrawnHay("farm-hay-front", hayRadius, ppu) ?? NatureArt.HayFront(hayRadius, ppu), 32, hayRoot).GetComponent<SpriteRenderer>();
            hayRoot.gameObject.SetActive(false);
            hayWind = new GameObject("Hay Wind").AddComponent<HayWind>();
            hayWind.transform.SetParent(transform, false);
            hayWind.Init(fieldSize);
        }

        GameObject MakePieces(HerdSim sim)
        {
            var set = new GameObject("Pieces: " + sim.Place.name);
            set.transform.SetParent(transform, false);
            foreach (var piece in PlaceArt.Pieces(sim.Map, sim.Place, HappyHerdGame.PixelsPerUnit))
            {
                // On the floor, under the food in the troughs and everyone walking about.
                string name = piece.kind == MapGrid.Barn ? "Barn" : piece.kind == MapGrid.Door ? "Door" : piece.kind == MapGrid.Crate ? "Crate" : piece.kind == MapGrid.Wall ? "Tree"
                    : piece.kind == MapGrid.Log ? "Log" : piece.kind == MapGrid.Water ? "River" : piece.kind == MapGrid.Bait ? "Corn Pile"
                    : piece.kind == PlaceArt.Shop ? "Shop" : piece.kind == PlaceArt.FencePiece ? "Fence" : piece.kind == PlaceArt.RoofPiece ? "Roof" : sim.Place.look == PlaceLook.Forest ? "Bush" : "Trough";
                var view = HappyHerdGame.Make(name, piece.frames[0], piece.order, set.transform);
                view.position = HappyHerdGame.ToWorld(piece.centre, fieldSize);
                view.localRotation = Quaternion.Euler(0, 0, piece.turn);
                view.localScale = new Vector3(piece.widen, piece.tall, 1f);
                var look = view.GetComponent<SpriteRenderer>();
                look.flipX = piece.flip;
                look.color = piece.tint;
                if (piece.winter != null)
                {
                    var cover = HappyHerdGame.Make("Snow", piece.winter, piece.order + 1, view).GetComponent<SpriteRenderer>();
                    cover.flipX = piece.flip;
                    snowy.Add(cover);
                    if (piece.kind == MapGrid.Barn) barnSnow = cover;
                }
                if (piece.kind == MapGrid.Barn)
                {
                    barn = look;
                    barnPiece = piece;
                    var step = HappyHerdGame.ToWorld(sim.Place.barnDoor + new Vector2(0f, 8f), fieldSize);
                    barnLight = HappyHerdGame.Make("Barn Light", PlaceArt.BarnLight(HappyHerdGame.PixelsPerUnit), 1, set.transform).GetComponent<SpriteRenderer>();
                    barnLight.transform.position = step;
                    barnCircle = HappyHerdGame.Make("Barn Doorstep", QuestViews.ReachSprite(24f), 5, set.transform).GetComponent<SpriteRenderer>();
                    barnCircle.transform.position = step;
                }
                if (piece.kind == MapGrid.Door) doors[shownPlace] = (view.GetComponent<SpriteRenderer>(), piece.frames, view.position);
            }
            // Hedges cover her when she hides in one, like the hay: drawn ones one by one, each turned a little.
            float ppu = HappyHerdGame.PixelsPerUnit;
            var hide = PlaceArt.HidePicture(sim.Place, sim.Map.cell, ppu);
            var hideSnow = PlaceArt.HidePicture(sim.Place, sim.Map.cell, ppu, snow: true);
            var spots = new System.Collections.Generic.List<Vector2Int>(sim.Map.SquaresOf(MapGrid.Hide));
            if (hide != null && spots.Count > 0)
            {
                HappyHerdGame.Make("Hiding Shadows", PlaceArt.HideShadows(sim.Map, fieldSize, ppu, sim.Place.look == PlaceLook.Town), 2, set.transform).position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
                foreach (var s in spots)
                {
                    var view = HappyHerdGame.Make(sim.Place.look == PlaceLook.Forest ? "Fern" : "Hedge", hide, 32, set.transform);
                    view.position = HappyHerdGame.ToWorld(new Vector2((s.x + 0.5f) * sim.Map.cell, (s.y + 0.5f) * sim.Map.cell), fieldSize);
                    if (sim.Place.look != PlaceLook.Town) view.localRotation = Quaternion.Euler(0, 0, ((s.x * 7 + s.y * 13) % 5 - 2) * 9f);
                    bool flip = (s.x + s.y) % 2 == 0;
                    view.GetComponent<SpriteRenderer>().flipX = flip;
                    if (hideSnow == null) continue;
                    var cap = HappyHerdGame.Make("Snow", hideSnow, 33, view).GetComponent<SpriteRenderer>();
                    cap.flipX = flip;
                    snowy.Add(cap);
                }
            }
            else
            {
                var hedges = PlaceArt.Hedges(sim.Map, fieldSize, ppu, sim.Place.look == PlaceLook.Forest);
                if (hedges != null) HappyHerdGame.Make("Hedges", hedges, 32, set.transform).position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            }
            var sheets = new System.Collections.Generic.List<SpriteRenderer>();
            if (sim.Place.posters)
            {
                var poster = PlaceArt.Poster(sim.Place, ppu);
                foreach (var spot in PlaceArt.PosterSpots(sim.Map))
                {
                    var sheet = HappyHerdGame.Make("Poster", poster, 0, set.transform);
                    sheet.position = HappyHerdGame.ToWorld(spot, fieldSize);
                    sheet.gameObject.SetActive(false);
                    sheets.Add(sheet.GetComponent<SpriteRenderer>());
                }
            }
            posters[shownPlace] = sheets;
            return set;
        }

        /// <summary>How snowy it is, 0 to 1 (<see cref="SeasonView.Snow"/>).</summary>
        public void SetSnow(float snow)
        {
            floorSnow.enabled = wallSnow.enabled = snow > 0f;
            float white = Mathf.Min(1f, floorShade + 0.1f);
            floorSnow.color = new Color(white, white, white, snow);
            wallSnow.color = new Color(1f, 1f, 1f, snow);
            foreach (var cover in snowy)
            {
                cover.enabled = snow > 0f;
                cover.color = new Color(1f, 1f, 1f, snow);
            }
        }

        /// <summary>The posters pop up on the shop fronts while they are up.</summary>
        void SyncPosters(HerdSim sim)
        {
            if (!posters.TryGetValue(shownPlace, out var sheets) || sheets.Count == 0) return;
            posterPop = sim.PostersUp ? Mathf.Min(1f, posterPop + Time.deltaTime * 4f) : 0f;
            float scale = 1f - Mathf.Pow(1f - posterPop, 3f);
            for (int i = 0; i < sheets.Count; i++)
            {
                sheets[i].gameObject.SetActive(sim.PostersUp);
                sheets[i].transform.localScale = Vector3.one * scale * 1.5f;
                sheets[i].transform.localRotation = Quaternion.Euler(0, 0, (i % 3 - 1) * 6f);
            }
        }

        /// <summary>The door cracks and glows while she is strong enough to break out, and rattles now and then.</summary>
        void SyncDoor(HerdSim sim)
        {
            if (!doors.TryGetValue(shownPlace, out var door)) return;
            bool cracking = sim.BreakingOut;
            door.renderer.sprite = door.frames[cracking ? 1 : 0];
            float shake = cracking && Mathf.Repeat(Time.time, 1.1f) < 0.3f ? Mathf.Sin(Time.time * 50f) * 1.2f : 0f;
            door.renderer.transform.position = door.home + new Vector3(shake / HappyHerdGame.PixelsPerUnit, 0f, 0f);
        }

        /// <summary>The barn door stands open while she can slip in: warm light falls out and a gold circle marks the doorstep.</summary>
        void SyncBarn(HerdSim sim)
        {
            if (barn == null) return;
            bool open = sim.BarnOpen || sim.SneakedIn && sim.CaughtLeft > 0f;
            // A farmer who carries her in finds it open too, and it shuts behind them.
            bool wide = open || sim.CarryShare > 0.25f && sim.ShutShare < CaptureView.DoorsShutAt;
            barn.sprite = barnPiece.frames[wide ? 1 : 0];
            if (barnSnow != null) barnSnow.sprite = wide && barnPiece.winterOpen != null ? barnPiece.winterOpen : barnPiece.winter;
            barnGlow = Mathf.MoveTowards(barnGlow, open ? 1f : 0f, Time.deltaTime * 2f);
            barnLight.enabled = barnCircle.enabled = barnGlow > 0f;
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            barnLight.color = new Color(1f, 1f, 1f, barnGlow * (0.7f + 0.3f * breath));
            barnLight.transform.localScale = Vector3.one * (1f + 0.08f * breath);
            barnCircle.color = new Color(1f, 0.82f, 0.4f, barnGlow * (0.6f + 0.3f * breath + 0.1f * sim.BarnShare));
            barnCircle.transform.localScale = Vector3.one * (1f - 0.35f * sim.BarnShare);   // it closes round her as she slips in
        }

        /// <summary>The door flies apart where it stood, over the next place as she arrives there.</summary>
        /// <param name="outside">Where the barn door is outside, to fly apart there instead.</param>
        public void BurstDoor(Vector2? outside = null)
        {
            if (!doors.TryGetValue(shownPlace, out var door) || door.frames[2] == null) return;
            if (burst == null) burst = HappyHerdGame.Make("Door Burst", null, 55, transform).GetComponent<SpriteRenderer>();
            burst.sprite = door.frames[2];
            burst.transform.position = outside is Vector2 at ? HappyHerdGame.ToWorld(at - new Vector2(0f, 14f), fieldSize)
                : door.home + new Vector3(0f, -26f / HappyHerdGame.PixelsPerUnit, 0f);
            burstAge = 0f;
            SyncBurst();
        }

        void SyncBurst()
        {
            if (burst == null) return;
            burst.enabled = burstAge >= 0f;
            if (burstAge < 0f) return;
            float t = burstAge / BurstSeconds;
            burst.transform.localScale = Vector3.one * (0.85f + 0.45f * (1f - Mathf.Pow(1f - t, 3f)));
            burst.color = new Color(1f, 1f, 1f, 1f - t * t);
            burstAge += Time.deltaTime;
            if (burstAge >= BurstSeconds) burstAge = -1f;
        }

        public void Sync(HerdSim sim, float dt)
        {
            if (shownPlace != sim.PlaceIndex)
            {
                shownPlace = sim.PlaceIndex;
                float ppu = HappyHerdGame.PixelsPerUnit;
                if (!floorSprites.TryGetValue(shownPlace, out var drawn))
                    floorSprites[shownPlace] = drawn = PlaceArt.FloorPicture(sim.Place, fieldSize, ppu);
                if (!wallSprites.TryGetValue(shownPlace, out var sprite))
                    wallSprites[shownPlace] = sprite = PlaceArt.Walls(sim.Map, sim.Place, fieldSize, ppu, paintFloor: drawn == null);
                floor.sprite = drawn;
                // An open field's drawn grass lies under the winter snow; an indoor or walled place's floor over it.
                // A place with a winter floor of its own shows it between the two.
                bool field = sim.Place.look == PlaceLook.Field;
                floorSnow.sprite = field ? null : PlaceArt.Snowy(sim.Place, "floor-winter", fieldSize, ppu);
                wallSnow.sprite = field ? null : PlaceArt.Snowy(sim.Place, "wall-winter", fieldSize, ppu);
                floorShade = sim.Place.floorShade;
                floor.sortingOrder = field ? -4 : floorSnow.sprite != null ? -3 : -2;
                floor.color = new Color(sim.Place.floorShade, sim.Place.floorShade, sim.Place.floorShade);
                walls.sprite = sprite;
                foreach (var mud in mudViews) mud.SetActive(sim.Place.mud);
                foreach (var set in pieceSets.Values) set.SetActive(false);
                if (!pieceSets.TryGetValue(shownPlace, out var pieces)) pieceSets[shownPlace] = pieces = MakePieces(sim);
                pieces.SetActive(true);
            }
            SyncDoor(sim);
            SyncBarn(sim);
            SyncBurst();
            SyncPosters(sim);

            var hay = sim.Hay;
            hayWind.Sync(hay, hayRadius, dt);
            hayRoot.gameObject.SetActive(hay != null);
            if (hay == null) return;

            // Pops up when it appears; then the wind blows it flat, its foot staying where it lies, and it trembles in the gusts.
            float pop = Mathf.Clamp01(hay.age / 0.3f);
            float grown = 0.4f + 0.6f * (1f - Mathf.Pow(1f - pop, 3f)), gust = HayWind.Gust(hay.age);
            float tall = grown * hay.Height * (1f - 0.05f * gust * Mathf.Abs(Mathf.Sin(hay.age * 21f)));
            hayRoot.localScale = new Vector3(grown * hay.Width * (1f + 0.02f * gust), tall, 1f);
            float foot = hayRadius * 0.78f;   // how far the pile's foot lies below its middle (NatureArt.DrawnHay)
            hayRoot.position = HappyHerdGame.ToWorld(hay.position + new Vector2(hay.wind * gust * 1.5f, foot * (1f - tall)), fieldSize);
            var color = new Color(1f, 1f, 1f, Mathf.Clamp01(hay.timeLeft / 0.8f));
            hayBack.color = hayFront.color = color;

            // Walking past below it, she is in front; inside or above it, the tuft covers her.
            bool below = sim.PlayerPosition.y > hay.position.y + hayRadius * 0.55f;
            hayFront.sortingOrder = below ? 5 : 32;
        }
    }
}
