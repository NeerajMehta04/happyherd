using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// A farmer has caught her: the field goes dim round the two of them, he walks to the barn with her in his arms,
    /// the doors shut behind them and the last light closes on the doors. In the Shed the light comes up again on her
    /// crate as its gate falls shut. HerdSim keeps the time (see Captivity.cs); this only shows it.
    /// </summary>
    public class CaptureView : MonoBehaviour
    {
        const int Res = 96;
        const float Height = 72f, Feet = 22f, Spot = 72f, Dim = 0.6f;
        /// <summary>How far into <see cref="HerdSim.ShutShare"/> the doors fall shut.</summary>
        public const float DoorsShutAt = 0.35f;
        /// <summary>From the dark to the whole Shed in sight.</summary>
        public const float WakeSeconds = 1.5f;
        static readonly Color Dark = new Color(0.11f, 0.07f, 0.055f);

        float shade, fieldSize, wake = -1f, step, carried, shut;
        Vector2 last;
        Texture2D texture;
        Color32[] pixels;
        SpriteRenderer overlay, body, shadow;
        Sprite[] steps;

        /// <summary>He lifts her up; the barn doors fall shut.</summary>
        public event Action<Vector2> PickedUp, DoorsShut;

        /// <summary>True when there are pictures of him with her in his arms.</summary>
        public bool Drawn => System.Array.TrueForAll(steps, s => s != null);

        public void Init(float size)
        {
            fieldSize = size;
            var between = CharacterArt.Load("farmer-carry-mid", Height, Feet);
            steps = new[] { CharacterArt.Load("farmer-carry-1", Height, Feet), between, CharacterArt.Load("farmer-carry-2", Height, Feet), between };
            shadow = HappyHerdGame.Make("Shadow", PlaceholderArt.Shadow(15f, 5f, HappyHerdGame.PixelsPerUnit), 32, transform).GetComponent<SpriteRenderer>();
            body = HappyHerdGame.Make("Farmer with her", steps[0], 33, transform).GetComponent<SpriteRenderer>();
            texture = new Texture2D(Res, Res, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[Res * Res];
            var sprite = Sprite.Create(texture, new Rect(0, 0, Res, Res), new Vector2(0f, 1f), Res / (size / HappyHerdGame.PixelsPerUnit));
            // Over the night and the grey wash too, so the dark is quite dark.
            overlay = HappyHerdGame.Make("Light", sprite, 52, transform).GetComponent<SpriteRenderer>();
            overlay.transform.position = HappyHerdGame.ToWorld(Vector2.zero, size);
            Clear();
        }

        public void Clear()
        {
            wake = -1f;
            carried = shut = 0f;
            body.enabled = shadow.enabled = overlay.enabled = false;
        }

        /// <summary>The field is as good as black outside the small light.</summary>
        public bool IsDark => overlay.enabled && shade > 0.75f;

        /// <summary>She is in the Shed now: the light comes up on her crate.</summary>
        public void Wake() => wake = 0f;

        /// <summary>One foot in front, legs together, the other foot, legs together: a foot is out as it lands (see CharacterArt.Gait).</summary>
        public static int StepFrame(float step) => Mathf.RoundToInt(step / (Mathf.PI / 2f)) % 4;

        static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        /// <summary>The light on the way to the barn: how far it reaches, and how dark it is beyond it.</summary>
        public static (float reach, float dark) Closing(float grab, float shut)
        {
            float held = Ease(0f, 1f, grab), closed = Ease(DoorsShutAt, 1f, shut);
            return (Mathf.Lerp(Mathf.Lerp(300f, Spot, held), 0f, closed), Mathf.Lerp(Dim * held, 1f, closed));
        }

        /// <summary>The light as she wakes, so many seconds after she was brought in: first only on her crate, then everywhere.</summary>
        public static (float reach, float dark) Waking(float seconds) =>
            (Mathf.Lerp(20f, 84f, Ease(0f, CrateView.LandSeconds, seconds)), 1f - Ease(0.75f, WakeSeconds, seconds));

        public void Sync(HerdSim sim, float dt)
        {
            float carry = sim.CarryShare, closing = sim.ShutShare;
            var at = sim.CarriedAt;
            if (sim.Captor != null)
            {
                wake = -1f;
                if (carry > 0f && carried <= 0f) { last = at; PickedUp?.Invoke(at); }
                if (closing >= DoorsShutAt && shut < DoorsShutAt) DoorsShut?.Invoke(at);
                var (reach, dark) = Closing(sim.GrabShare, closing);
                // On both of them, and at the end on the doors.
                Shine(at - new Vector2(0f, Mathf.Lerp(12f, 26f, closing)), reach, dark);
            }
            else if (wake >= 0f)
            {
                var (reach, dark) = Waking(wake);
                Shine(sim.CratePosition, reach, dark);
                wake = wake + dt >= WakeSeconds ? -1f : wake + dt;
            }
            else overlay.enabled = false;
            Carry(at, carry, closing, dt);
            carried = carry;
            shut = closing;
        }

        void Carry(Vector2 at, float carry, float closing, float dt)
        {
            float seen = 1f - Ease(0f, DoorsShutAt * 0.9f, closing);   // he goes in at the door
            body.enabled = shadow.enabled = Drawn && carry > 0f && seen > 0f;
            if (!body.enabled) return;
            var moved = at - last;
            last = at;
            if (dt > 0f) step = CharacterArt.Step(step, moved.magnitude, dt);
            if (Mathf.Abs(moved.x) > 0.05f) body.flipX = moved.x < 0f;   // the pictures face right
            body.sprite = steps[step <= 0f ? 1 : StepFrame(step)];
            var pose = CharacterArt.Gait(step, Time.time);
            float size = Mathf.Lerp(0.82f, 1f, seen);
            body.transform.position = HappyHerdGame.ToWorld(at - new Vector2(0f, pose.lift + 12f * (1f - seen)), fieldSize);
            body.transform.localScale = new Vector3(pose.scaleX * size, pose.scaleY * size, 1f);
            body.color = new Color(1f, 1f, 1f, seen);
            shadow.transform.position = HappyHerdGame.ToWorld(at + new Vector2(0f, Feet - 3f), fieldSize);
            shadow.color = new Color(1f, 1f, 1f, seen);
        }

        /// <summary>Dark all over the field but for a soft round light.</summary>
        void Shine(Vector2 at, float reach, float dark)
        {
            overlay.enabled = dark > 0.001f;
            shade = dark;
            if (!overlay.enabled) return;
            float cell = fieldSize / Res;
            for (int j = 0; j < Res; j++)
                for (int i = 0; i < Res; i++)
                {
                    float d = Vector2.Distance(new Vector2((i + 0.5f) * cell, fieldSize - (j + 0.5f) * cell), at);
                    float cover = reach < 1f ? 1f : Ease(reach * 0.65f, reach * 1.1f, d);
                    pixels[j * Res + i] = new Color(Dark.r, Dark.g, Dark.b, dark * cover);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
    }
}
