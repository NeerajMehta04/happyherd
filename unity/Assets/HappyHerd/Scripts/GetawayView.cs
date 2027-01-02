using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the Getaway over the whole field: the scenery scrolls by, the truck bounces, she walks along the bed
    /// among the bales, the farmer's pickup closes in, bales roll back to him, and the filmmaker drives alongside.
    /// </summary>
    public class GetawayView : MonoBehaviour
    {
        const float Speed = 260f;   // how fast the scenery passes, in field pixels a second
        const float BarWidth = 200f;

        /// <summary>Where things go, in field pixels: the painted truck, or the drawn one (a longer cab, a shorter bed).</summary>
        class Layout
        {
            public float bedBack, bedFront;
            /// <summary>Where she stands: on the straw, high enough to look over the side of the bed.</summary>
            public float sowFeet;
            /// <summary>The front of the farmer's pickup when he has caught up, and when he is far behind.</summary>
            public float farmerClose, farmerFar;
            /// <summary>The front of the filmmaker's car while she films.</summary>
            public float filmX;
            /// <summary>Where the stacked bales sit on the bed, the last to go first: the top row goes before the bottom one, the back before the front.</summary>
            public Vector2[] stack;
            /// <summary>The blinking dot on her camera, from the front of her car.</summary>
            public Vector2 rec;
        }

        static readonly Layout Painted = new Layout
        {
            bedBack = GetawayArt.BedBack, bedFront = GetawayArt.BedFront, sowFeet = 306f,
            farmerClose = GetawayArt.BedBack - 6f, farmerFar = 20f, filmX = 140f,
            stack = new[] { new Vector2(178, 316), new Vector2(212, 316), new Vector2(178, 294), new Vector2(212, 294), new Vector2(195, 272) },
            rec = new Vector2(-36f, 292f),
        };

        /// <summary>The drawn pickup stands from x = 118 to 488 on y = 420; its bed rails run from 129 to 271, their top at 269.</summary>
        static readonly Layout Drawn = new Layout
        {
            bedBack = 129f, bedFront = 271f, sowFeet = 262f,
            farmerClose = 145f, farmerFar = 60f, filmX = 150f,
            stack = new[] { new Vector2(229, 264), new Vector2(190, 264), new Vector2(151, 264), new Vector2(210, 241), new Vector2(171, 241) },
            rec = new Vector2(-84f, 252f),
        };

        Layout layout = Painted;

        float fieldSize, ppu;
        bool built;
        Getaway shown;
        float distance, lastSowX, pleased, scared;
        bool facingRight;
        Transform root, far, near, dashes, truck, farmerTruck, farmer, filmCar, rec, barFill;
        /// <summary>How far each band slides before it looks the same again.</summary>
        float farPeriod, nearPeriod, dashPeriod;
        SpriteRenderer sow;
        readonly List<Transform> wheels = new List<Transform>(), farmerWheels = new List<Transform>();
        readonly List<SpriteRenderer> bales = new List<SpriteRenderer>(), roadBales = new List<SpriteRenderer>();
        Sprite bale, calm, happy, scaredSow, charge, oink;
        PigBody bones;
        readonly PigMotion motion = new PigMotion();
        bool drawnSow;
        float stride;
        float oinking;

        public void Init(float size)
        {
            fieldSize = size;
            ppu = HappyHerdGame.PixelsPerUnit;
        }

        /// <summary>The bales pushed off fly back; called by the game when one goes.</summary>
        public void Oink() => oinking = 0.5f;

        /// <summary>Where she stands on the truck, for the words over her head.</summary>
        public Vector2 SowAt(Getaway getaway) =>
            new Vector2(Mathf.Lerp(layout.bedBack + 26f, layout.bedFront - 18f, getaway.SowX), layout.sowFeet - 18f);

        void Build()
        {
            built = true;
            root = new GameObject("Getaway").transform;
            root.SetParent(transform, false);
            var corner = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            Transform At(string name, Sprite sprite, int order, Vector2 field)
            {
                var t = HappyHerdGame.Make(name, sprite, order, root);
                t.position = HappyHerdGame.ToWorld(field, fieldSize);
                return t;
            }
            At("Sky", GetawayArt.DrawnSky(fieldSize, ppu) ?? GetawayArt.Sky(fieldSize, ppu), 60, Vector2.zero);
            farPeriod = nearPeriod = fieldSize;
            dashPeriod = 80f;
            // The drawn scenery is in tiles, each the mirror of the one before so the joins always meet.
            far = Band("Far Hills", GetawayArt.DrawnHills(true, ppu), GetawayArt.FarHillsWidth, 61, ref farPeriod)
                ?? At("Far Hills", GetawayArt.Hills(fieldSize, 250f, 90f, Painter.Hex("#9FCF86"), 1, ppu), 61, Vector2.zero);
            near = Band("Near Hills", GetawayArt.DrawnHills(false, ppu), GetawayArt.NearHillsWidth, 62, ref nearPeriod)
                ?? At("Near Hills", GetawayArt.Hills(fieldSize, 300f, 70f, Painter.Hex("#79B161"), 4, ppu), 62, Vector2.zero);
            // The drawn road has its dashes in it, so the whole road slides.
            dashes = Band("Road", GetawayArt.DrawnRoad(ppu, out float roadWidth), roadWidth, 63, ref dashPeriod);
            if (dashes == null)
            {
                At("Road", GetawayArt.Road(fieldSize, ppu), 63, Vector2.zero);
                dashes = At("Dashes", GetawayArt.Dashes(fieldSize, ppu), 64, Vector2.zero);
            }

            // The drawn vehicles have their wheels and drivers in the picture; the painted ones get them added.
            var drawnTruck = GetawayArt.Drawn("pickup", 118f, 420f, 370f, ppu);
            layout = drawnTruck != null ? Drawn : Painted;

            var drawnCar = GetawayArt.Drawn("film-car", -150f, 326f, 150f, ppu);
            filmCar = At("Film Car", drawnCar ?? GetawayArt.FilmCar(ppu), 65, new Vector2(-200f, 0f));
            rec = HappyHerdGame.Make("Rec", GetawayArt.Dot(Painter.Hex("#EF4444"), 3.5f, ppu), 66, filmCar);
            rec.localPosition = new Vector3(layout.rec.x, -layout.rec.y, 0f) / ppu;
            if (drawnCar == null)
                foreach (float x in new[] { -88f, -22f })
                {
                    var wheel = HappyHerdGame.Make("Wheel", GetawayArt.Wheel(10f, ppu), 66, filmCar);
                    wheel.localPosition = new Vector3(x, -344f, 0f) / ppu;
                }

            // Smaller than hers: further back on the road.
            var drawnPickup = GetawayArt.Drawn("farmer-pickup", -230f, 410f, 230f, ppu);
            farmerTruck = At("Farmer Truck", drawnPickup ?? GetawayArt.FarmerPickup(ppu), 67, new Vector2(-200f, 0f));
            if (drawnPickup == null)
            {
                var drawnFarmer = CharacterArt.Load("farmer", 80f, 0f) ?? HunterArt.Farmer(ppu);
                farmer = HappyHerdGame.Make("Farmer", drawnFarmer, 66, farmerTruck);   // at the wheel, behind the door
                farmer.localPosition = new Vector3(-46f, -388f, 0f) / ppu;
                foreach (float x in new[] { -140f, -30f })
                {
                    var wheel = HappyHerdGame.Make("Wheel", GetawayArt.Wheel(18f, ppu), 68, farmerTruck);
                    wheel.localPosition = new Vector3(x, -398f, 0f) / ppu;
                    farmerWheels.Add(wheel);
                }
            }

            bale = GetawayArt.Drawn("bale", 42f, ppu) ?? GetawayArt.Bale(ppu);
            for (int i = 0; i < 8; i++)
            {
                var r = At("Road Bale", bale, 69, Vector2.zero).GetComponent<SpriteRenderer>();
                r.enabled = false;
                roadBales.Add(r);
            }

            truck = new GameObject("Truck").transform;
            truck.SetParent(root, false);
            truck.position = corner;
            // The bed is full of straw: in shade behind the slats, and loose along the rail in front of her feet and the bales.
            var straw = drawnTruck == null ? null : GetawayArt.Drawn("straw", 131f, 313f, 139f, ppu);
            if (straw != null) HappyHerdGame.Make("Straw", straw, 69, truck).localPosition = Vector3.zero;
            var strawTop = drawnTruck == null ? null : GetawayArt.Drawn("straw-top", 131f, 276f, 139f, ppu);
            if (strawTop != null) HappyHerdGame.Make("Straw Top", strawTop, 72, truck).localPosition = Vector3.zero;
            foreach (var spot in layout.stack)
            {
                var r = HappyHerdGame.Make("Bale", bale, 70, truck).GetComponent<SpriteRenderer>();
                r.transform.position = HappyHerdGame.ToWorld(spot, fieldSize);
                r.flipX = bales.Count % 2 == 1;   // so the stack is not one picture five times
                bales.Add(r);
            }
            calm = CharacterArt.Load("sow-calm", 58f, 17f) ?? PlaceholderArt.Pig(15f, ppu);
            happy = CharacterArt.Load("sow-happy", 58f, 17f) ?? calm;
            scaredSow = CharacterArt.Load("sow-scared", 58f, 17f) ?? calm;
            charge = CharacterArt.Load("sow-charge", 58f, 17f) ?? calm;
            oink = CharacterArt.Load("sow-oink", 58f, 17f) ?? happy;
            sow = HappyHerdGame.Make("Sow", calm, 71, truck).GetComponent<SpriteRenderer>();
            bones = new PigBody(sow);
            drawnSow = CharacterArt.Load("sow-calm", 58f, 17f) != null;
            var body = HappyHerdGame.Make("Truck Body", drawnTruck ?? GetawayArt.Pickup(ppu), drawnTruck != null ? 73 : 72, truck);
            body.position = corner;
            if (drawnTruck == null)
                foreach (float x in new[] { 190f, 410f })
                {
                    var wheel = HappyHerdGame.Make("Wheel", GetawayArt.Wheel(26f, ppu), 73, truck);
                    wheel.position = HappyHerdGame.ToWorld(new Vector2(x, 392f), fieldSize);
                    wheels.Add(wheel);
                }

            At("Time Bar", GetawayArt.BarFrame(BarWidth, ppu), 74, new Vector2((fieldSize - BarWidth) / 2f, 70f));
            barFill = At("Time Left", GetawayArt.BarFill(BarWidth - 6f, ppu), 75, new Vector2((fieldSize - BarWidth) / 2f + 3f, 73f));
            barFill.GetComponent<SpriteRenderer>().color = Painter.Hex("#3F9D4B");

            // The scenery scrolls past the field's edges: paper-coloured curtains round the field hide it.
            var white = Texture2D.whiteTexture;
            var square = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
            float size = fieldSize / ppu, wide = size * 6f;
            foreach (var (x, y, w, h) in new[] { (-(size + wide) / 2f, 0f, wide, wide), ((size + wide) / 2f, 0f, wide, wide), (0f, (size + wide) / 2f, size, wide), (0f, -(size + wide) / 2f, size, wide) })
            {
                var curtain = HappyHerdGame.Make("Curtain", square, 76, root);
                curtain.localPosition = new Vector3(x, y, 0f);
                curtain.localScale = new Vector3(w, h, 1f);
                curtain.GetComponent<SpriteRenderer>().color = UiKit.Paper;
            }
        }

        public void Sync(HerdSim sim, float dt)
        {
            var g = sim.Getaway;
            if (g == null)
            {
                if (root != null) root.gameObject.SetActive(false);
                shown = null;
                return;
            }
            if (!built) Build();
            root.gameObject.SetActive(true);
            if (g != shown)
            {
                shown = g;
                distance = 0f;
                lastSowX = g.SowX;
                g.BaleHit += () => pleased = 1f;
                g.BalePushed += _ => Oink();
                g.Caught += _ => scared = 1.2f;
            }

            distance += Speed * dt;
            pleased = Mathf.Max(0f, pleased - dt);
            scared = Mathf.Max(0f, scared - dt);
            oinking = Mathf.Max(0f, oinking - dt);
            Slide(far, -(distance * 0.08f % farPeriod));
            Slide(near, -(distance * 0.2f % nearPeriod));
            Slide(dashes, -(distance % dashPeriod));

            // The truck bounces on the road; its wheels spin.
            float bounce = -Mathf.Abs(Mathf.Sin(distance * 0.045f)) * 2.2f;
            truck.position = HappyHerdGame.ToWorld(new Vector2(0f, bounce), fieldSize);
            foreach (var wheel in wheels) wheel.localRotation = Quaternion.Euler(0, 0, -distance * 1.6f);

            // She walks along the bed among the bales.
            float x = Mathf.Lerp(layout.bedBack + 26f, layout.bedFront - 18f, g.SowX);
            sow.transform.position = HappyHerdGame.ToWorld(new Vector2(x, layout.sowFeet + bounce), fieldSize);
            bool walking = Mathf.Abs(g.SowX - lastSowX) > 0.0005f;
            if (walking) facingRight = g.SowX > lastSowX;
            lastSowX = g.SowX;
            sow.sprite = g.Hurrying ? charge : oinking > 0f ? oink : scared > 0f || g.Gap < 0.18f ? scaredSow : pleased > 0f ? happy : walking && !facingRight ? charge : calm;
            bool leaps = sow.sprite == charge;
            stride = walking ? stride + dt * 11f : 0f;
            if (pleased > 0f) motion.Wag(0.3f);
            motion.Update(dt, walking && !leaps, stride);
            sow.flipX = facingRight;   // the pictures face left, towards the back of the truck
            sow.transform.localRotation = Quaternion.Euler(0, 0, walking ? Mathf.Sin(distance * 0.12f) * 5f : 0f);
            if (!drawnSow || leaps) bones.Flat(); else bones.Bend(motion, 0f, 0f, 0f, sow.sprite == calm);
            for (int i = 0; i < bales.Count; i++) bales[i].enabled = i < g.Bales;

            // The farmer's pickup: off to the left when far behind, nose to the tailgate when he catches up.
            float front = FarmerFront(g.Gap);
            farmerTruck.position = HappyHerdGame.ToWorld(new Vector2(front, Mathf.Sin(distance * 0.05f) * 1.5f), fieldSize);
            foreach (var wheel in farmerWheels) wheel.localRotation = Quaternion.Euler(0, 0, -distance * 2.2f);
            if (farmer != null) farmer.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 6f) * 4f);

            for (int i = 0; i < roadBales.Count; i++)
            {
                bool on = i < g.OnRoad.Count;
                roadBales[i].enabled = on;
                if (!on) continue;
                var rolling = g.OnRoad[i];
                float t = rolling.start > 0f ? Mathf.Clamp01(rolling.left / rolling.start) : 0f;
                float bx = Mathf.Lerp(front + 6f, layout.bedBack - 10f, t);
                float hop = -Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 18f * t;   // tumbles off the tailgate, then bounces
                roadBales[i].transform.position = HappyHerdGame.ToWorld(new Vector2(bx, 398f + hop), fieldSize);
                roadBales[i].transform.localRotation = Quaternion.Euler(0, 0, t * 540f);
            }

            // The filmmaker drives up alongside while she films, then falls away.
            bool filming = g.Filming;
            var carAt = HappyHerdGame.ToWorld(new Vector2(filming ? layout.filmX : -160f, 0f), fieldSize);
            filmCar.position = Vector3.Lerp(filmCar.position, carAt, Mathf.Clamp01(dt * 2f));
            rec.gameObject.SetActive(filming && Mathf.Repeat(Time.time, 1f) < 0.6f);

            barFill.localScale = new Vector3(Mathf.Clamp01(1f - g.Time / g.Seconds), 1f, 1f);
        }

        /// <summary>Where the front of the farmer's pickup is, for a gap of 1 (far behind) to 0 (caught up).</summary>
        float FarmerFront(float gap) => Mathf.Lerp(layout.farmerClose, layout.farmerFar, Mathf.Clamp01(gap));

        /// <summary>
        /// A band of drawn tiles from x = 0, every other one mirrored, enough to cover the field as it slides by
        /// one period (two tiles, which <paramref name="period"/> is set to). Null when there is no picture.
        /// </summary>
        Transform Band(string name, Sprite tile, float width, int order, ref float period)
        {
            if (tile == null) return null;
            var band = new GameObject(name).transform;
            band.SetParent(root, false);
            band.position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            for (int i = 0, count = GetawayArt.BandTiles(width, fieldSize); i < count; i++)
            {
                var piece = HappyHerdGame.Make(name + " " + i, tile, order, band);
                bool mirrored = i % 2 == 1;
                piece.GetComponent<SpriteRenderer>().flipX = mirrored;
                // A mirrored tile turns about the field's left edge, so it is moved one tile further along.
                piece.localPosition = new Vector3((mirrored ? i + 1 : i) * width / ppu, 0f, 0f);
            }
            period = width * 2f;
            return band;
        }

        void Slide(Transform band, float x) => band.position = HappyHerdGame.ToWorld(new Vector2(x, 0f), fieldSize);
    }
}
