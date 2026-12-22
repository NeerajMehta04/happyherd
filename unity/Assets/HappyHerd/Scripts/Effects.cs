using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What a burst throws out: round bits, or the drawn sparkles, hearts and puffs.</summary>
    public enum Shape { Dot, Sparkle, Heart, Puff }

    /// <summary>Particles, blast wave, screen flashes and shake, as in the web game.</summary>
    public class Effects : MonoBehaviour
    {
        class Particle
        {
            public SpriteRenderer view;
            public Vector2 position, velocity;
            public float size, life, angle;
            public Color color;
            public bool slash, swoosh;
            public float grow = 1f;
        }

        /// <summary>How much bigger a drawn sparkle, heart or puff is than a dot of the same size, so its shape reads.</summary>
        public const float ShapeSize = 3f;
        /// <summary>Puffs of dust and smoke are bigger still.</summary>
        public const float PuffSize = 4.2f;
        /// <summary>How far the drawn ring in oink-wave lies from its centre, as a share of half the picture.</summary>
        public const float WaveRing = 0.676f;
        /// <summary>How long the drawn swoosh is, in field pixels.</summary>
        public const float SwooshLength = 58f;
        /// <summary>
        /// The bits fly in front of her (30) and the hunters, but behind the hedges and ferns (32), so hiding
        /// still covers them.
        /// </summary>
        public const int ParticleOrder = 31;

        readonly List<Particle> particles = new();
        Sprite dot, pixel, swoosh;
        /// <summary>The drawn shapes by Shape; a missing one falls back to the dot.</summary>
        readonly Sprite[] shapes = new Sprite[4];
        SpriteRenderer wave, hit, baby, glow;
        float fieldSize, waveRadius, waveAlpha, hitAlpha, babyAlpha, glowAlpha, shake, waveSpeed = 275f;
        Color waveColor = Color.white;
        Vector2 waveCentre;

        /// <summary>Camera offset in world units.</summary>
        public Vector3 Shake
        {
            get
            {
                float amount = shake > 0f ? Mathf.Sin(shake * 40f) * 6f * shake : 0f;
                return new Vector3(-amount, amount * 0.5f, 0f) / HappyHerdGame.PixelsPerUnit;
            }
        }

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;

            var p = new Painter(new Rect(-8, -8, 16, 16));
            p.Circle(0, 0, 8, Color.white);
            dot = p.ToSprite(ppu);

            // A sprite exactly one field pixel across, so its scale is its size in pixels.
            var white = Texture2D.whiteTexture;
            pixel = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                new Vector2(0.5f, 0.5f), white.width * ppu);

            shapes[(int)Shape.Dot] = dot;
            foreach (Shape shape in new[] { Shape.Sparkle, Shape.Heart, Shape.Puff })
                shapes[(int)shape] = Drawn(shape.ToString().ToLowerInvariant(), 16f) ?? dot;
            swoosh = Drawn("swoosh", SwooshLength);

            wave = HappyHerdGame.Make("Blast Wave", DrawnWave() ?? WaveSprite(), 4, transform).GetComponent<SpriteRenderer>();
            wave.color = Color.clear;
            hit = Flash("Hit Flash", 52);
            baby = Flash("Baby Flash", 53);
            glow = Flash("Super Glow", 54);
        }

        SpriteRenderer Flash(string name, int order)
        {
            var view = HappyHerdGame.Make(name, pixel, order, transform);
            view.localScale = Vector3.one * fieldSize;
            var renderer = view.GetComponent<SpriteRenderer>();
            renderer.color = Color.clear;
            return renderer;
        }

        /// <summary>
        /// A drawn effect from Resources/Effects, white so it can be tinted, centred, its longer side
        /// <paramref name="across"/> field pixels; null when there is none.
        /// </summary>
        public static Sprite Drawn(string name, float across)
        {
            var texture = Resources.Load<Texture2D>("Effects/" + name);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                Mathf.Max(texture.width, texture.height) / (across / HappyHerdGame.PixelsPerUnit));
        }

        /// <summary>The drawn Oink ring, sized like the painted one: its ring 100px from the centre.</summary>
        public static Sprite DrawnWave() => Drawn("oink-wave", 200f / WaveRing);

        /// <summary>Radial glow with a ring, 100px in radius; scaled to the wave's size.</summary>
        static Sprite WaveSprite()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var inner = new Color(1f, 0.94f, 0.47f, 0.6f);
            var middle = new Color(1f, 0.78f, 0.2f, 0.3f);
            var outer = new Color(1f, 0.59f, 0f, 0f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f - 2f);
                Color color = d < 0.5f ? Color.Lerp(inner, middle, d * 2f) : Color.Lerp(middle, outer, d * 2f - 1f);
                if (d > 0.97f) color = new Color(1f, 0.86f, 0.31f, d <= 1f ? 1f : 0f);
                texture.SetPixel(x, y, color);
            }
            texture.Apply();
            float unitsAcross = 200f / HappyHerdGame.PixelsPerUnit;
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / unitsAcross);
        }

        public void Burst(Vector2 at, Color color, int count, Shape shape = Shape.Dot)
        {
            var sprite = shapes[(int)shape];
            bool drawn = sprite != dot;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * Mathf.PI * 2f, speed = 55f + Random.value * 95f;
                var particle = Add(at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, 2f + Random.value * 3f, 1f, color);
                if (!drawn) continue;
                particle.view.sprite = sprite;
                particle.grow = shape == Shape.Puff ? PuffSize : ShapeSize;
                // Sparkles and puffs land at any angle; hearts stay upright, tipped a little.
                particle.view.transform.rotation = Quaternion.Euler(0, 0, shape == Shape.Heart ? Random.Range(-20f, 20f) : Random.Range(0f, 360f));
                Place(particle);
            }
        }

        public void Emit(Vector2 at, Vector2 velocity, float size, float life, Color color) =>
            Add(at, velocity, size, life, color);

        public void Slash(Vector2 at, float hitAngle)
        {
            if (swoosh != null)
            {
                // One drawn swoosh across her, along the swing.
                var drawn = Add(at, new Vector2(Mathf.Cos(hitAngle), Mathf.Sin(hitAngle)) * 40f, 1f, 1f, Color.white);
                drawn.slash = drawn.swoosh = true;
                drawn.angle = hitAngle;
                drawn.view.sprite = swoosh;
                Place(drawn);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                float angle = hitAngle - 0.5f + i * 0.5f, speed = 90f + Random.value * 60f;
                var particle = Add(at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, 18f + i * 6f, 1f, Color.white);
                particle.slash = true;
                particle.angle = angle;
                particle.view.sprite = pixel;
                Place(particle);
            }
        }

        public void Wave(Vector2 at, bool super = false)
        {
            waveCentre = at; waveRadius = 5f; waveAlpha = 1f;
            waveSpeed = super ? 520f : 275f;
            waveColor = super ? Painter.Hex("#FFD166") : Color.white;
        }

        /// <summary>A bright wash over the whole field, for the change into a super pig.</summary>
        public void Glow() { glowAlpha = 1f; shake = 0.6f; }
        public void Hit() { hitAlpha = 1f; shake = 1f; }
        public void Rattle() => shake = 0.8f;
        public void BabyTaken() { babyAlpha = 1f; shake = 0.7f; }

        public void Clear()
        {
            foreach (var particle in particles) Destroy(particle.view.gameObject);
            particles.Clear();
            waveAlpha = hitAlpha = babyAlpha = glowAlpha = shake = 0f;
            Tick(0f);
        }

        Particle Add(Vector2 position, Vector2 velocity, float size, float life, Color color)
        {
            var view = HappyHerdGame.Make("Particle", dot, ParticleOrder, transform).GetComponent<SpriteRenderer>();
            var particle = new Particle
                { view = view, position = position, velocity = velocity, size = size, life = life, color = color };
            particles.Add(particle);
            Place(particle);
            return particle;
        }

        void Place(Particle p)
        {
            var t = p.view.transform;
            t.position = HappyHerdGame.ToWorld(p.position, fieldSize);
            var color = p.color;
            color.a *= Mathf.Clamp01(p.life);
            p.view.color = color;
            if (p.swoosh)
            {
                // It flares a little as it fades.
                t.localScale = Vector3.one * (1.25f - 0.25f * p.life);
                t.rotation = Quaternion.Euler(0, 0, -p.angle * Mathf.Rad2Deg);
            }
            else if (p.slash)
            {
                t.localScale = new Vector3(p.size, 2.5f * p.life, 1f);
                t.rotation = Quaternion.Euler(0, 0, -p.angle * Mathf.Rad2Deg);
            }
            else t.localScale = Vector3.one * (p.size * p.grow * p.life / 8f);   // the dot sprite (and each drawn shape) is 8px in radius
        }

        public void Tick(float dt, bool rising = false)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.position += p.velocity * dt;
                p.velocity.y += (rising ? -15f : 60f) * dt;
                if (!rising) p.velocity.x *= 0.98f;
                p.life -= dt * (rising ? 0.7f : p.swoosh ? 1.8f : p.slash ? 2.5f : 1.4f);
                if (p.life <= 0f) { Destroy(p.view.gameObject); particles.RemoveAt(i); }
                else Place(p);
            }

            if (waveAlpha > 0f) { waveRadius += waveSpeed * dt; waveAlpha = Mathf.Max(0f, waveAlpha - 2f * dt); }
            wave.color = new Color(waveColor.r, waveColor.g, waveColor.b, waveAlpha);
            wave.transform.position = HappyHerdGame.ToWorld(waveCentre, fieldSize);
            wave.transform.localScale = Vector3.one * (waveRadius / 100f);

            hitAlpha = Mathf.Max(0f, hitAlpha - dt * 3.5f);
            babyAlpha = Mathf.Max(0f, babyAlpha - dt * 1.8f);
            glowAlpha = Mathf.Max(0f, glowAlpha - dt * 1.6f);
            shake = Mathf.Max(0f, shake - dt * 4f);
            hit.color = Painter.Hex("#DC1E1E", hitAlpha * 0.32f);
            baby.color = Painter.Hex("#F472B6", babyAlpha * 0.28f);
            glow.color = Painter.Hex("#FFF1B8", glowAlpha * 0.55f);
        }
    }
}
