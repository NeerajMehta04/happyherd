using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>How a floating word looks: a reward, a hurt, a plain word, or the "!" over someone who has seen her.</summary>
    public enum PopKind { Good, Bad, Plain, Alarm }

    /// <summary>A word that floats up where something happened: over the sow, or over a hunter or a spot.</summary>
    public struct Pop
    {
        public string text;
        public PopKind kind;
        /// <summary>Who it hangs over; null for the sow or a spot.</summary>
        public Hunter hunter;
        /// <summary>The spot it hangs over, when it is neither the sow nor a hunter.</summary>
        public Vector2? at;
        public bool OverSow => hunter == null && at == null;
    }

    /// <summary>
    /// What the game tells the player, in three ways: news and tips in the line outside the field
    /// (<see cref="Message"/>), and short words and alarms on the field where they happen (<see cref="Popped"/>).
    /// Nothing with a box is ever laid over the field during play.
    /// </summary>
    public partial class HerdSim
    {
        /// <summary>News for the line outside the field, and how many seconds to show it.</summary>
        public event Action<string, float> Message;
        /// <summary>A short word on the field itself.</summary>
        public event Action<Pop> Popped;

        /// <summary>A short word that floats up over the sow.</summary>
        void Shout(string text, PopKind kind = PopKind.Plain) => Popped?.Invoke(new Pop { text = text, kind = kind });

        /// <summary>A big "!" over a hunter who has seen her.</summary>
        void Alarm(Hunter hunter) => Popped?.Invoke(new Pop { text = "!", kind = PopKind.Alarm, hunter = hunter });
        void Alarm(Vector2 at) => Popped?.Invoke(new Pop { text = "!", kind = PopKind.Alarm, at = at });

        /// <summary>
        /// Advice that is only news the first few times (<c>tipTimes</c>, counted over all her lives).
        /// After that only <paramref name="after"/> is said, or nothing.
        /// </summary>
        void Tip(string key, string text, float seconds, string after = null)
        {
            if (Progress.tips.FindAll(t => t == key).Count < config.tipTimes)
            {
                Progress.tips.Add(key);
                Message?.Invoke(text, seconds);
            }
            else if (after != null) Message?.Invoke(after, seconds);
        }
    }

    /// <summary>
    /// The line of news: one at a time, the next waiting until this one has been up long enough to read,
    /// so an important message is never wiped out by the one after it.
    /// </summary>
    public class NewsQueue
    {
        /// <summary>More than this many waiting is old news: the oldest is dropped.</summary>
        const int MostWaiting = 6;

        readonly List<(string text, float seconds)> waiting = new List<(string, float)>();
        float seconds;

        /// <summary>What to show now; empty when there is no news.</summary>
        public string Text { get; private set; } = "";
        /// <summary>Seconds it has been up.</summary>
        public float Shown { get; private set; }

        /// <summary>Long enough to read a line once.</summary>
        public static float ReadSeconds(string text) => 1.2f + 0.035f * text.Length;

        public void Say(string text, float howLong)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (text == Text) { seconds = Mathf.Max(seconds, Shown + howLong); return; }
            if (waiting.Exists(w => w.text == text)) return;
            waiting.Add((text, howLong));
            if (Text.Length == 0) Next();
            else if (waiting.Count > MostWaiting) waiting.RemoveAt(0);
        }

        public void Tick(float dt)
        {
            if (Text.Length == 0) return;
            Shown += dt;
            if (Shown >= seconds || (waiting.Count > 0 && Shown >= ReadSeconds(Text))) Next();
        }

        void Next()
        {
            Shown = 0f;
            Text = "";
            if (waiting.Count == 0) return;
            (Text, seconds) = waiting[0];
            seconds = Mathf.Max(seconds, ReadSeconds(Text));
            waiting.RemoveAt(0);
        }

        public void Clear()
        {
            waiting.Clear();
            Text = "";
            Shown = 0f;
        }
    }
}
