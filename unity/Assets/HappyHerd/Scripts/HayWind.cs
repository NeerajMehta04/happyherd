using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The wind that takes the hay: loose straws lift off the pile in gusts, tumble away across the field and lie
    /// for a moment before they fade. More come off as the pile gets thin.
    /// </summary>
    public class HayWind : MonoBehaviour
    {
        class Straw
        {
            public SpriteRenderer view;
            public Vector2 position;
            public float speed, height, rise, spin, angle, life, size;
        }

        const int Most = 90;
        static readonly string[] Colours = { "#F4D06A", "#E7BE55", "#D9A53C" };

        readonly Straw[] straws = new Straw[Most];
        float fieldSize, due;
        int next;

        public void Init(float size)
        {
            fieldSize = size;
            var sprite = StrawSprite(HappyHerdGame.PixelsPerUnit);
            for (int i = 0; i < Most; i++)
            {
                // Behind the ferns and hedges (32), in front of everyone else, like the other bits.
                var view = HappyHerdGame.Make("Straw", sprite, Effects.ParticleOrder, transform).GetComponent<SpriteRenderer>();
                view.enabled = false;
                straws[i] = new Straw { view = view };
            }
        }

        /// <summary>One straw: a thin, slightly bent stalk with the storybook outline.</summary>
        static Sprite StrawSprite(float ppu)
        {
            var p = new Painter(new Rect(-8, -4, 16, 8));
            var ink = Painter.Hex("#8A5A1E");
            p.Line(-4.5f, 0.4f, 0.5f, -0.3f, 1.5f, ink);
            p.Line(0.5f, -0.3f, 4.5f, 0.1f, 1.5f, ink);
            p.Line(-4.5f, 0.4f, 0.5f, -0.3f, 0.9f, Color.white);
            p.Line(0.5f, -0.3f, 4.5f, 0.1f, 0.9f, Color.white);
            return p.ToSprite(ppu);
        }

        /// <summary>How hard it blows just now, 0 to 1: it comes in gusts.</summary>
        public static float Gust(float age) => Mathf.Pow(0.5f + 0.5f * Mathf.Sin(age * 3.4f - 1.2f), 1.5f);

        public void Sync(HayPile hay, float radius, float dt)
        {
            if (dt <= 0f) return;
            if (hay != null && hay.age > 0.4f)
            {
                due += dt * Mathf.Lerp(8f, 40f, Gust(hay.age)) * (hay.Hides ? 0.8f : 1.5f);
                for (; due >= 1f; due -= 1f) Lift(hay, radius);
            }
            foreach (var s in straws)
            {
                if (s.life <= 0f) continue;
                s.life -= dt;
                if (s.life <= 0f) { s.view.enabled = false; continue; }
                s.rise -= 95f * dt;
                s.height += s.rise * dt;
                if (s.height <= 0f)
                {
                    // Touches the ground, hops on a little and comes to rest.
                    s.height = 0f;
                    s.rise = Mathf.Abs(s.rise) * 0.45f;
                    s.speed *= 0.6f;
                    s.spin *= 0.5f;
                }
                s.position.x += s.speed * dt;
                s.angle += s.spin * dt;
                Show(s);
            }
        }

        void Lift(HayPile hay, float radius)
        {
            var s = straws[next];
            next = (next + 1) % Most;
            // Off the top of what is left, from anywhere along it.
            float across = Random.Range(-0.9f, 0.9f);
            s.position = hay.position + new Vector2(across * radius * hay.Width, radius * 0.5f + Random.Range(-4f, 5f));
            s.height = (1f - across * across) * radius * 1.5f * hay.Height * Random.Range(0.4f, 1f);
            s.speed = hay.wind * Random.Range(55f, 130f);
            s.rise = Random.Range(8f, 46f);
            s.spin = -hay.wind * Random.Range(120f, 420f);
            s.angle = Random.Range(0f, 360f);
            s.life = Random.Range(0.9f, 1.7f);
            s.size = Random.Range(0.7f, 1.25f);
            s.view.color = Painter.Hex(Colours[Random.Range(0, Colours.Length)]);
            s.view.transform.localScale = Vector3.one * s.size;
            s.view.enabled = true;
            Show(s);
        }

        void Show(Straw s)
        {
            bool inside = s.position.x > 4f && s.position.x < fieldSize - 4f;
            var colour = s.view.color;
            colour.a = inside ? Mathf.Clamp01(s.life / 0.4f) : 0f;
            s.view.color = colour;
            s.view.transform.position = HappyHerdGame.ToWorld(s.position - new Vector2(0f, s.height), fieldSize);
            s.view.transform.rotation = Quaternion.Euler(0f, 0f, s.angle);
        }
    }
}
