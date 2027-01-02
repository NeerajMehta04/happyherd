using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// How a pig's body moves from moment to moment, for anyone who stands on the one drawing (see <see cref="PigBody"/>):
    /// legs that swing, ears and a tail that follow on springs, a head that nods and looks about, eyes that blink, and the
    /// way down to the ground and up again, so that she never jumps from one picture to the next. Only numbers, no
    /// picture. Lengths are shares of her height, angles are in radians, and she faces left.
    /// </summary>
    public class PigMotion
    {
        /// <summary>How far a foot swings to each side and how high it is lifted, as a share of her height.</summary>
        public const float Stride = 0.06f, Lift = 0.055f;
        /// <summary>How far she sinks on her legs before she lies down.</summary>
        public const float Sunk = 0.1f;
        /// <summary>Seconds to sink down or to rise, to put her nose to the ground, and for a blink.</summary>
        public const float SinkSeconds = 0.3f, NoseSeconds = 0.16f, BlinkSeconds = 0.16f;

        readonly float own;      // everyone has a rhythm of her own
        float time, walk, step, nextBlink, blink = 1f, twitch, nextTwitch, wag, nod, kick, lastStep;
        float leftAt, leftGoes, rightAt, rightGoes, headAt, headGoes;
        float change, squash = 1f, squashGoes;
        PigPose? shown;
        bool knows;

        public PigMotion(float own = 0f)
        {
            this.own = own;
            nextBlink = 1.2f + Mathf.Repeat(own * 1.7f, 2.5f);
            nextTwitch = 2f + Mathf.Repeat(own * 2.3f, 5f);
        }

        /// <summary>The two pairs of legs: how far forward (left is below 0) and up each is.</summary>
        public Vector4 Legs { get; private set; }
        /// <summary>The left and the right ear, the tail, and how far her eyes are shut.</summary>
        public Vector4 Ears { get; private set; }
        /// <summary>How her head is turned, moved right and up, and how deep her breath is.</summary>
        public Vector4 Head { get; private set; }
        public float Low { get; private set; }
        /// <summary>The whole of her, squashed for a moment as she lies down, lands or gets up.</summary>
        public Vector2 Shape => new Vector2(1f / Mathf.Sqrt(squash), squash);
        /// <summary>The pose to draw now: it comes a moment after the one she is asked for, while she gets down to it.</summary>
        public PigPose? Shown => shown;

        /// <summary>She is glad: her tail wags for a while.</summary>
        public void Wag(float seconds = 1.2f) => wag = Mathf.Max(wag, seconds);
        /// <summary>A bite: her nose dips.</summary>
        public void Nod() => kick = 0.22f;
        /// <summary>She lands, or calls: her body gives and her ears fly.</summary>
        public void Bump(float how = 1f) { squashGoes -= 1.6f * how; leftGoes += 5f * how; rightGoes -= 5f * how; }

        /// <summary>She has turned round: her ears come after.</summary>
        public void Turned() { leftGoes += 3.2f; rightGoes += 3.2f; }

        /// <param name="moving">She walks.</param>
        /// <param name="phase">Her steps: one foot comes down at each whole pi.</param>
        /// <param name="pose">The drawn pose she should be in; none while she stands or walks.</param>
        /// <param name="nose">How far her nose should be on the ground, 0 to 1.</param>
        public void Update(float dt, bool moving, float phase, PigPose? pose = null, float nose = 0f)
        {
            if (dt <= 0f) return;
            dt = Mathf.Min(dt, 0.1f);
            time += dt;
            bool set = moving != walk > 0.5f;
            walk = Mathf.MoveTowards(walk, moving ? 1f : 0f, dt / 0.13f);
            if (moving) step = phase;                                                          // standing still her feet go back to their places
            if (set && moving == walk > 0.5f) { headGoes += moving ? -0.5f : 0.7f; leftGoes += moving ? 2.5f : -3f; rightGoes += moving ? 2.5f : -3f; }

            // Her legs: on the ground each foot goes back, in the air it comes forward again.
            float one = Mathf.Sin(step), up = Mathf.Cos(step);
            Legs = new Vector4(-one * Stride, Mathf.Max(0f, up) * Lift, one * Stride, Mathf.Max(0f, -up) * Lift) * walk;

            // A foot comes down: her ears and her head feel it.
            if (moving && Mathf.Floor(step / Mathf.PI) != Mathf.Floor(lastStep / Mathf.PI)) { leftGoes += 1.9f; rightGoes -= 1.9f; headGoes += 0.12f; }
            lastStep = step;

            // Standing, an ear twitches now and then.
            if ((nextTwitch -= dt) <= 0f) { nextTwitch = 3.5f + Mathf.Repeat(time * 1.37f + own, 5f); twitch = 0.3f; }
            float flick = twitch > 0f ? 0.3f * Mathf.Sin(twitch / 0.3f * Mathf.PI * 4f) : 0f;
            twitch = Mathf.Max(0f, twitch - dt);
            bool other = Mathf.Repeat(Mathf.Floor(time) + own, 2f) < 1f;
            Spring(ref leftAt, ref leftGoes, 0f, 130f, 8.5f, dt);
            Spring(ref rightAt, ref rightGoes, 0f, 130f, 8.5f, dt);
            Spring(ref headAt, ref headGoes, 0f, 90f, 10f, dt);

            // Her tail is never quite still, and busy when she is glad.
            wag = Mathf.Max(0f, wag - dt);
            float tail = wag > 0f ? 0.45f * Mathf.Sin(time * 17f) * Mathf.Clamp01(wag * 3f) : 0.12f * Mathf.Sin(time * 2.1f + own) + walk * 0.16f * Mathf.Sin(step * 2f);

            if ((nextBlink -= dt) <= 0f) { nextBlink = 2.2f + Mathf.Repeat(time * 0.91f + own * 3f, 3.4f); blink = 0f; }
            blink = Mathf.Min(1f, blink + dt / BlinkSeconds);

            Ears = new Vector4(Mathf.Clamp(leftAt + (other ? flick : 0f), -0.5f, 0.5f), Mathf.Clamp(rightAt - (other ? 0f : flick), -0.5f, 0.5f), tail, Mathf.Sin(blink * Mathf.PI));

            GetThere(dt, moving, pose);

            // Her nose goes down to smell, to eat and before she lies down; standing, she looks about a little.
            kick = Mathf.Max(0f, kick - dt);
            float want = Mathf.Max(nose, kick > 0f ? 0.8f : 0f, change > 0f && pose != null && shown == null ? 0.7f : 0f);
            nod = Mathf.MoveTowards(nod, want, dt / NoseSeconds);
            float about = (1f - walk) * (0.022f * Mathf.Sin(time * 0.8f + own) + 0.012f * Mathf.Sin(time * 1.9f + own * 2f));
            float deep = Mathf.SmoothStep(0f, 1f, nod);
            Head = new Vector4(Mathf.Clamp(headAt, -0.12f, 0.12f) + about + walk * 0.022f * Mathf.Sin(step) + deep * 0.13f,
                -0.03f * deep, walk * 0.007f * Mathf.Cos(step * 2f) - 0.035f * deep, 0.022f * Mathf.Sin(time * 2.4f + own) * (1f - walk));
        }

        /// <summary>Down to lie, roll or dig, and up again: first she sinks, then the picture changes, and it settles.</summary>
        void GetThere(float dt, bool moving, PigPose? pose)
        {
            if (!knows) { knows = true; shown = pose; }
            if (pose != shown)
            {
                float takes = shown == null ? pose == PigPose.Asleep || pose == PigPose.Rolling ? SinkSeconds : pose == PigPose.Digging ? NoseSeconds : 0f
                    : moving || pose == PigPose.Leaping || pose == PigPose.Swimming || shown == PigPose.Leaping || shown == PigPose.Swimming ? 0f : 0.12f;
                change += dt;
                if (shown != null) squash = Mathf.Max(0.86f, squash - dt * 1.2f);   // she gathers herself
                if (change >= takes)
                {
                    bool down = Lies(shown), rises = pose == null && down;
                    if (rises) { Low = Sunk; squash = 1.02f; }
                    else if (Lies(pose) && shown == null) { squash = 1.1f; squashGoes = -1.2f; }
                    else if (shown == PigPose.Leaping) Bump(1.3f);
                    shown = pose;
                    change = 0f;
                }
            }
            else change = 0f;
            bool sinks = shown == null && Lies(pose);
            Low = Mathf.MoveTowards(Low, sinks ? Sunk : 0f, Sunk * dt / (sinks ? SinkSeconds : moving ? 0.16f : SinkSeconds));
            Spring(ref squash, ref squashGoes, 1f, 260f, 17f, dt);
            squash = Mathf.Clamp(squash, 0.8f, 1.2f);
        }

        static bool Lies(PigPose? pose) => pose == PigPose.Asleep || pose == PigPose.Rolling;

        /// <summary>In small parts, so that a slow frame doesn't make it fly off.</summary>
        static void Spring(ref float at, ref float goes, float to, float stiff, float drag, float dt)
        {
            int parts = Mathf.CeilToInt(dt / 0.012f);
            for (int i = 0; i < parts; i++)
            {
                goes += ((to - at) * stiff - goes * drag) * (dt / parts);
                at += goes * (dt / parts);
            }
        }
    }
}
