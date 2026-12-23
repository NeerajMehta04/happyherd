using UnityEngine;

namespace HappyHerd
{
    /// <summary>A colour wash over the field and drifting petals, motes, leaves or snow for the season.</summary>
    public class SeasonView : MonoBehaviour
    {
        class Bit
        {
            public Transform body;
            public SpriteRenderer renderer;
            public Vector2 position;
            public float speed, sway, phase, spin, size, recheck;
            public bool active;
        }

        static readonly Color[] Washes =
        {
            new Color(1.00f, 0.75f, 0.85f, 0.05f),   // spring: a hint of blossom
            new Color(1.00f, 0.88f, 0.40f, 0.10f),   // summer: warm sun
            new Color(0.95f, 0.50f, 0.15f, 0.16f),   // autumn: amber
            new Color(0.80f, 0.90f, 1.00f, 0.05f),   // winter: the snowy field itself carries the look
        };
        static readonly int[] Counts = { 14, 12, 24, 44 };
        static readonly string[][] Palettes =
        {
            new[] { "#F9A8D4", "#FBCFE8", "#FFFFFF" },
            new[] { "#FFE08A", "#FFF1B8" },
            new[] { "#E8772E", "#C2410C", "#E5A01F", "#B9472A" },
            new[] { "#FFFFFF", "#CFE3F5", "#A9CBEA" },
        };

        readonly Bit[] bits = new Bit[44];
        Sprite leaf, dot;
        SpriteRenderer wash, snowField;
        float snow;
        /// <summary>How snowy it is, 0 to 1: it fades in when winter comes and out again after.</summary>
        public float Snow => snow;
        /// <summary>A life that begins in winter begins on a snowy field.</summary>
        public void Snap(Season season) => snow = season == Season.Winter ? 1f : 0f;
        float fieldSize;
        System.Random random = new System.Random(3);

        public void Init(float size, SpriteRenderer washOverlay, SpriteRenderer snowyField)
        {
            fieldSize = size;
            wash = washOverlay;
            snowField = snowyField;
            float ppu = HappyHerdGame.PixelsPerUnit;
            leaf = NatureArt.Leaf(ppu);
            dot = NatureArt.Dot(ppu);
            for (int i = 0; i < bits.Length; i++)
            {
                var body = HappyHerdGame.Make("Bit", dot, 40, transform);
                bits[i] = new Bit
                {
                    body = body,
                    renderer = body.GetComponent<SpriteRenderer>(),
                    position = new Vector2(Next() * size, Next() * size),
                };
                bits[i].renderer.enabled = false;
                bits[i].recheck = Next();
            }
        }

        float Next() => (float)random.NextDouble();

        public void Sync(HerdSim sim, float dt)
        {
            int season = (int)sim.Season;
            // Indoors there is no sky: no season wash (over the dark it only lifts the shadows into a haze)
            // and nothing drifting down.
            bool indoor = sim.Place.indoor;
            wash.color = Color.Lerp(wash.color, indoor ? Color.clear : Washes[season], Mathf.Clamp01(dt * 1.5f));
            // The meadow fades into a snowy landscape for winter, and back.
            snow = Mathf.MoveTowards(snow, season == (int)Season.Winter ? 1f : 0f, dt * 0.7f);
            snowField.color = new Color(1f, 1f, 1f, snow);

            for (int i = 0; i < bits.Length; i++)
            {
                var bit = bits[i];
                if (indoor)
                {
                    bit.active = bit.renderer.enabled = false;
                    continue;
                }
                if (!bit.active)
                {
                    bit.recheck -= dt;
                    if (bit.recheck <= 0f) Respawn(bit, i, season, false);
                    continue;
                }
                bit.phase += dt;
                bool rising = season == (int)Season.Summer;
                bit.position.y += (rising ? -bit.speed : bit.speed) * dt;
                bit.position.x += Mathf.Sin(bit.phase * bit.sway) * 22f * dt;
                bit.body.rotation = Quaternion.Euler(0, 0, bit.phase * bit.spin);
                if (bit.position.y > fieldSize || bit.position.y < 0f || bit.position.x < 0f || bit.position.x > fieldSize)
                {
                    Respawn(bit, i, season, true);
                    continue;
                }
                var colour = bit.renderer.color;
                float edge = Mathf.Min(bit.position.y, fieldSize - bit.position.y) / 24f;
                float twinkle = rising ? 0.55f + 0.45f * Mathf.Sin(bit.phase * 3f) : 1f;
                colour.a = Mathf.Clamp01(edge) * twinkle * 0.9f;
                bit.renderer.color = colour;
                bit.body.position = HappyHerdGame.ToWorld(bit.position, fieldSize);
            }
        }

        void Respawn(Bit bit, int index, int season, bool wrapped)
        {
            bit.recheck = 1f;
            bit.active = index < Counts[season];
            bit.renderer.enabled = bit.active;
            if (!bit.active) return;

            bool leafy = season == (int)Season.Spring || season == (int)Season.Autumn;
            bit.renderer.sprite = leafy ? leaf : dot;
            var palette = Palettes[season];
            var colour = Painter.Hex(palette[(int)(Next() * palette.Length) % palette.Length]);
            bit.renderer.color = colour;
            bit.size = season == (int)Season.Winter ? 0.8f + Next() * 0.8f : 0.8f + Next() * 0.6f;
            bit.body.localScale = Vector3.one * bit.size;
            bool rising = season == (int)Season.Summer;
            bit.position = new Vector2(Next() * fieldSize, wrapped ? (rising ? fieldSize : 0f) : Next() * fieldSize);
            bit.speed = season == (int)Season.Winter ? 16f + Next() * 16f : season == (int)Season.Autumn ? 18f + Next() * 14f : rising ? 5f + Next() * 6f : 12f + Next() * 8f;
            bit.sway = 1f + Next() * 1.8f;
            bit.phase = Next() * 6f;
            bit.spin = leafy ? 60f + Next() * 120f : 0f;
        }
    }
}
