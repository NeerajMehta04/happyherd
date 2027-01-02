using UnityEngine;

namespace HappyHerd
{
    /// <summary>A body with weight: it takes a moment to reach its speed and to lose it, and so rounds its corners.</summary>
    public static class Glide
    {
        /// <param name="speed">How she moves now.</param>
        /// <param name="wish">How she is asked to move.</param>
        /// <param name="start">Seconds from standing to full speed (1), and half of what turning round takes.</param>
        /// <param name="stop">Seconds from full speed to standing.</param>
        public static Vector2 Toward(Vector2 speed, Vector2 wish, float dt, float start, float stop)
        {
            float seconds = wish.sqrMagnitude < 0.0001f || wish.sqrMagnitude < speed.sqrMagnitude * 0.8f ? stop : start;
            return seconds <= 0f ? wish : Vector2.MoveTowards(speed, wish, dt / seconds);
        }
    }
}
