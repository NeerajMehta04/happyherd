using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The light of the hour and the season over the field. It multiplies the colours under it instead of lying over them
    /// like a dark sheet, so dark lines stay crisp and night is blue and deep: moonlight in the clearings, shade under
    /// the trees, a soft pool of light round her, warm light where people are, the moon in the river and fireflies.
    /// Worked out on a small texture, which is cheap enough for phones.
    /// </summary>
    public class SkyLight : MonoBehaviour
    {
        const int Res = 64, Order = 46, GlowOrder = 47, Flies = 14, Glints = 16;
        /// <summary>The night shade (see <see cref="HerdSim.NightShade"/>) at which the night has its full colours.</summary>
        const float Full = 0.36f;

        /// <summary>One small light, with a material of its own.</summary>
        class Gleam
        {
            public SpriteRenderer picture;
            public Material own;
            public Transform transform;
            public Color colour;
            public bool enabled { get => picture.enabled; set => picture.enabled = value; }
            public Color color { get => colour; set { colour = value; own.SetColor(Tint, value); } }
        }

        static readonly int Tint = Shader.PropertyToID("_Tint"), Light = Shader.PropertyToID("_Light");

        class Spark
        {
            public Gleam picture;
            public Vector2 at;
            public float phase, speed, way;
        }

        GameConfig config;
        float size;
        Texture2D texture;
        readonly Color32[] pixels = new Color32[Res * Res];
        /// <summary>How open to the moon each spot is, 0 (under the trees) to 1.</summary>
        readonly float[] open = new float[Res * Res];
        readonly Vector3[] lit = new Vector3[Res * Res];
        SpriteRenderer overlay;
        Gleam moon;
        Material adds;
        Sprite soft, disc;
        readonly Spark[] flies = new Spark[Flies], glints = new Spark[Glints];
        readonly List<Vector2> water = new List<Vector2>();
        readonly List<(Gleam picture, Vector2 at)> lamps = new List<(Gleam, Vector2)>();
        readonly List<(Vector2 at, float radius, float strength, Vector3 colour)> lights = new List<(Vector2, float, float, Vector3)>();
        MapGrid seen;
        Vector3 season = Vector3.one, drawn;
        bool snapped = true;
        float time, dark;
        Vector2 moonAt;
        /// <summary>How clearly the moon is seen in the water: it breaks up where someone wades.</summary>
        float still = 1f;
        readonly System.Random random = new System.Random(9);

        float Next() => (float)random.NextDouble();
        static Vector3 V(Color c) => new Vector3(c.r, c.g, c.b);

        public void Init(GameConfig config)
        {
            this.config = config;
            size = config.fieldSize;
            var shader = Resources.Load<Shader>("Shaders/SkyLight");
            texture = new Texture2D(Res, Res, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float across = size / HappyHerdGame.PixelsPerUnit;
            overlay = HappyHerdGame.Make("Light", Sprite.Create(texture, new Rect(0, 0, Res, Res), new Vector2(0f, 1f), Res / across, 0, SpriteMeshType.FullRect), Order, transform).GetComponent<SpriteRenderer>();
            overlay.transform.position = HappyHerdGame.ToWorld(Vector2.zero, size);
            if (shader == null) { overlay.enabled = false; enabled = false; return; }
            overlay.sharedMaterial = new Material(shader);   // twice the colour under it times this one
            overlay.sharedMaterial.SetTexture(Light, texture);
            adds = new Material(shader);
            adds.SetFloat("_From", 1f);
            adds.SetFloat("_To", 1f);
            soft = Dab(32, d => Mathf.Pow(1f - d, 2.2f));
            disc = Dab(64, d => Mathf.Clamp01((0.62f - d) / 0.06f) * 0.85f + 0.3f * Mathf.Pow(1f - d, 2f));
            for (int i = 0; i < Flies; i++) flies[i] = new Spark { picture = Glow("Firefly", soft), at = new Vector2(Next(), Next()) * size, phase = Next() * 20f, speed = 0.7f + Next() * 0.8f, way = Next() * 6.3f };
            for (int i = 0; i < Glints; i++) glints[i] = new Spark { picture = Glow("Glint", soft), phase = Next() * 6.3f, speed = 0.8f + Next() };
            moon = Glow("Moon in the water", disc);
        }

        Gleam Glow(string name, Sprite sprite)
        {
            var picture = HappyHerdGame.Make(name, sprite, GlowOrder, transform).GetComponent<SpriteRenderer>();
            var own = new Material(adds);
            own.SetTexture(Light, sprite.texture);
            picture.sharedMaterial = own;
            picture.enabled = false;
            return new Gleam { picture = picture, own = own, transform = picture.transform };
        }

        /// <summary>A round white dab, one field pixel for each of its own; how bright by the distance from its middle.</summary>
        static Sprite Dab(int wide, System.Func<float, float> bright)
        {
            var dab = new Texture2D(wide, wide, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    float d = new Vector2(x + 0.5f - wide / 2f, y + 0.5f - wide / 2f).magnitude / (wide / 2f);
                    dab.SetPixel(x, y, new Color(1f, 1f, 1f, d >= 1f ? 0f : Mathf.Clamp01(bright(d))));
                }
            dab.Apply();
            return Sprite.Create(dab, new Rect(0, 0, wide, wide), new Vector2(0.5f, 0.5f), HappyHerdGame.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A new life starts in its season's light, without fading in.</summary>
        public void Snap() => snapped = true;

        /// <summary>A new place: where the moon comes through, where the water is and where lamps burn.</summary>
        void Look(HerdSim sim)
        {
            seen = sim.Map;
            float cell = size / Res;
            var shade = new float[Res * Res];
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    char kind = seen.KindAt(new Vector2((x + 0.5f) * cell, (y + 0.5f) * cell));
                    shade[y * Res + x] = kind == MapGrid.Wall || kind == MapGrid.Stand ? 0f : kind == MapGrid.Hide ? 0.45f : kind == MapGrid.Water ? 1.1f : 0.85f;
                }
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    float sum = 0f, all = 0f;
                    for (int j = -2; j <= 2; j++)
                        for (int i = -2; i <= 2; i++)
                        {
                            float weight = 1f / (1f + i * i + j * j);
                            sum += weight * shade[Mathf.Clamp(y + j, 0, Res - 1) * Res + Mathf.Clamp(x + i, 0, Res - 1)];
                            all += weight;
                        }
                    // Broad slanting beams, and darker towards the edges.
                    float px = (x + 0.5f) * cell, py = (y + 0.5f) * cell;
                    float beam = Mathf.SmoothStep(0f, 1f, Mathf.PerlinNoise((px + py * 0.7f) * 0.016f + 5f, (py - px * 0.7f) * 0.004f + 9f));
                    float edge = Mathf.Min(Mathf.Min(px, size - px), Mathf.Min(py, size - py)) / size;
                    open[y * Res + x] = Mathf.Clamp01(sum / all * (0.62f + 0.55f * beam) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(edge / 0.16f)));
                }

            water.Clear();
            foreach (var square in seen.SquaresOf(MapGrid.Water)) water.Add(seen.Centre(square));
            foreach (var (picture, _) in lamps) { Destroy(picture.own); Destroy(picture.transform.gameObject); }
            lamps.Clear();
            void Lamp(Vector2 at, float wide)
            {
                var picture = Glow("Lamp", soft);
                picture.transform.position = HappyHerdGame.ToWorld(at, size);
                picture.transform.localScale = new Vector3(wide / 16f, wide / 22f, 1f);
                lamps.Add((picture, at));
            }
            if (sim.Place.barnDoor != Vector2.zero) Lamp(sim.Place.barnDoor + new Vector2(0f, -14f), 40f);
            if (sim.Place.indoor) return;
            foreach (var shop in sim.Shops) Lamp(new Vector2(shop.corner.x + shop.width * 0.42f, shop.front - 12f), 46f);
            // The moon lies in the water where it is widest, away from the log.
            if (water.Count > 0)
            {
                var best = water[0];
                float most = -1f;
                foreach (var spot in water)
                {
                    float around = 0f;
                    foreach (var other in water) if ((other - spot).magnitude < seen.cell * 2.3f) around++;
                    around -= Mathf.Abs(spot.x - size * 0.27f) / size * 4f;
                    if (around > most) { most = around; best = spot; }
                }
                moonAt = best;
                moon.transform.position = HappyHerdGame.ToWorld(best, size);
            }
            foreach (var glint in glints) Move(glint);
        }

        void Move(Spark glint)
        {
            if (water.Count == 0) return;
            glint.at = water[(int)(Next() * water.Count) % water.Count] + new Vector2(Next() - 0.5f, Next() - 0.5f) * seen.cell;
        }

        /// <param name="crate">How far the world is dulled while she nurses in the crate, 0 to 1.</param>
        public void Sync(HerdSim sim, float crate, float dt)
        {
            if (!enabled) return;
            if (seen != sim.Map) Look(sim);
            time += dt;
            bool indoor = sim.Place.indoor;
            // It comes up again over a few seconds, rather than with a snap at midnight.
            float shade = indoor ? 0f : Mathf.Clamp01(sim.NightShade / Full);
            dark = snapped || indoor ? shade : Mathf.MoveTowards(dark, shade, dt * (shade > dark ? 1f : 0.35f));
            float night = dark;
            var to = indoor ? Vector3.one : V(config.LightOf(sim.Season));
            season = snapped ? to : Vector3.Lerp(season, to, Mathf.Clamp01(dt * 1.5f));
            // The sun stands low at dawn and dusk; then the blue takes over.
            float low = indoor ? 0f : Mathf.Max(sim.HuntingLight, sim.LowSun) * (1f - night);
            // The blue of the night over the warm light of autumn would be a murky grey, so the season steps back.
            var day = Vector3.Scale(Vector3.Lerp(season, Vector3.one, night * 0.8f), Vector3.Lerp(Vector3.one, V(config.lowSunLight), low));
            day = Vector3.Lerp(day, Vector3.Scale(day, V(config.crateLight)), crate);

            if (night > 0f) Night(sim, day, night);
            else if (snapped || (day - drawn).sqrMagnitude > 0.000004f) Plain(day);
            drawn = night > 0f ? Vector3.zero : day;
            snapped = false;
            Glows(sim, night, dt);
        }

        void Plain(Vector3 day)
        {
            var flat = Half(day);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = flat;
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        static Color32 Half(Vector3 light) => new Color(light.x / 2f, light.y / 2f, light.z / 2f, 1f);

        void Night(HerdSim sim, Vector3 day, float night)
        {
            lights.Clear();
            Vector3 cool = V(config.moonPool), warm = V(config.lampLight);
            lights.Add((sim.CrateStage == CrateStage.None ? sim.PlayerPosition : sim.CratePosition, config.moonPoolRadius, 1f, cool));
            foreach (var friend in sim.Friends) lights.Add((friend.position, 52f, 0.6f, cool));
            foreach (var food in sim.Foods) lights.Add((food.position, 30f, 0.5f, cool));
            foreach (var farmer in sim.Farmers) lights.Add((farmer.position, 74f, 0.95f, warm));   // his lantern
            foreach (var butcher in sim.Butchers) lights.Add((butcher.position, 58f, 0.8f, warm));
            if (sim.Visitor != null) lights.Add((sim.Visitor.position, 70f, 0.9f, warm));
            foreach (var (_, at) in lamps) lights.Add((at + new Vector2(0f, 22f), 84f, 1f, warm));
            // The shops' signs are lit, so their names can be read all night.
            foreach (var shop in sim.Shops)
                for (int i = -1; i <= 1; i++) lights.Add((new Vector2(shop.corner.x + shop.width / 2f + i * 27f, shop.front - 62f), 32f, 0.95f, warm));
            if (sim.RoadOpen && sim.Place.roadOut != Vector2.zero) lights.Add((sim.Place.roadOut, 80f, 0.9f, warm));
            foreach (var fly in flies) if (fly.picture.enabled) lights.Add((fly.at, 22f, 0.4f * fly.picture.color.a, warm));

            Vector3 shade = V(config.nightShadeLight), moonlight = V(config.moonLight);
            if (sim.Season == Season.Winter) moonlight = Vector3.Lerp(moonlight, cool, 0.18f);   // snow throws the light back
            for (int i = 0; i < lit.Length; i++) lit[i] = Vector3.Lerp(shade, moonlight, open[i]);
            float cell = size / Res;
            foreach (var (at, radius, strength, colour) in lights)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((at.x - radius) / cell)), x1 = Mathf.Min(Res - 1, Mathf.CeilToInt((at.x + radius) / cell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((at.y - radius) / cell)), y1 = Mathf.Min(Res - 1, Mathf.CeilToInt((at.y + radius) / cell));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f) * cell - at.x, dy = (y + 0.5f) * cell - at.y, far = 1f - (dx * dx + dy * dy) / (radius * radius);
                        if (far > 0f) lit[y * Res + x] = Vector3.Lerp(lit[y * Res + x], Vector3.Max(lit[y * Res + x], colour), far * far * strength);
                    }
            }
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                    pixels[(Res - 1 - y) * Res + x] = Half(Vector3.Scale(day, Vector3.Lerp(Vector3.one, lit[y * Res + x], night)));
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        /// <summary>Whether someone whose feet are here stands over the moon.</summary>
        bool Near(Vector2 feet) => Mathf.Abs(feet.x - moonAt.x) < 40f && feet.y > moonAt.y - 22f && feet.y < moonAt.y + 50f;

        void Glows(HerdSim sim, float night, float dt)
        {
            bool wet = night > 0f && water.Count > 0;
            moon.enabled = wet;
            if (wet)
            {
                bool waded = Near(sim.PlayerPosition) || sim.Visitor != null && Near(sim.Visitor.position);
                foreach (var friend in sim.Friends) waded |= Near(friend.position);
                foreach (var butcher in sim.Butchers) waded |= Near(butcher.position);
                still = Mathf.MoveTowards(still, waded ? 0f : 1f, dt * (waded ? 5f : 1f));
                moon.color = new Color(1f, 0.97f, 0.84f, 0.75f * night * still);
                moon.transform.localScale = new Vector3(0.72f + 0.05f * Mathf.Sin(time * 1.3f), 0.56f + 0.03f * Mathf.Sin(time * 1.9f + 1f), 1f);
            }
            for (int i = 0; i < Glints; i++)
            {
                var glint = glints[i];
                glint.picture.enabled = wet;
                if (!wet) continue;
                glint.phase += dt * glint.speed;
                if (glint.phase > Mathf.PI) { glint.phase = 0f; Move(glint); }
                glint.picture.transform.position = HappyHerdGame.ToWorld(glint.at, size);
                glint.picture.transform.localScale = new Vector3(0.75f, 0.12f, 1f);
                glint.picture.color = new Color(0.72f, 0.86f, 1f, 0.7f * night * Mathf.Sin(glint.phase));
            }
            // Fireflies on warm nights; most of them in summer, none in the snow or in town.
            int count = sim.Season == Season.Winter || sim.Shops.Count > 0 || sim.Place.indoor ? 0 : sim.Season == Season.Summer ? Flies : sim.Season == Season.Spring ? 9 : 5;
            for (int i = 0; i < Flies; i++)
            {
                var fly = flies[i];
                bool on = night > 0.35f && i < count;
                if (on)
                {
                    fly.phase += dt * fly.speed;
                    fly.way += dt * 1.4f * Mathf.Sin(fly.phase * 0.9f + i);
                    fly.at += new Vector2(Mathf.Cos(fly.way), Mathf.Sin(fly.way) * 0.7f) * (15f * dt);
                    fly.at = new Vector2(Mathf.Repeat(fly.at.x, size), Mathf.Repeat(fly.at.y, size));
                    float blink = Mathf.Clamp01(0.35f + 0.8f * Mathf.Sin(fly.phase * 1.7f)) * Mathf.Clamp01((night - 0.35f) * 3f);
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(fly.at.x, size - fly.at.x), Mathf.Min(fly.at.y, size - fly.at.y)) / 20f);
                    fly.picture.color = new Color(0.9f, 1f, 0.42f, blink * edge);
                    fly.picture.transform.position = HappyHerdGame.ToWorld(fly.at, size);
                    fly.picture.transform.localScale = Vector3.one * 0.62f;
                }
                fly.picture.enabled = on;
            }
            foreach (var (picture, _) in lamps)
            {
                picture.enabled = night > 0f && sim.Room == null;
                picture.color = new Color(1f, 0.72f, 0.32f, night * (0.34f + 0.03f * Mathf.Sin(time * 3f + picture.transform.position.x * 4f)));
            }
        }
    }
}
