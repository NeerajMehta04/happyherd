using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The words that float over the field with no box: they pop up over the sow (or a hunter), drift up and
    /// fade in about a second, so nothing in play is ever covered.
    /// </summary>
    public class PopWords
    {
        class Word
        {
            public Text label;
            public Lettering lettering;
            public Pop pop;
            public Vector2 last;
            public float age, life, lift;
            public bool Live => age < life;
        }

        const float Rise = 24f, OverHead = 48f, Step = 27f;

        readonly RectTransform field;
        readonly List<Word> words = new List<Word>();

        public PopWords(RectTransform field) => this.field = field;

        /// <summary>Where a point lies in the field's node, when the picture under it moves (the Sanctuary); else it is only scaled.</summary>
        public Func<Vector2, Vector2> place;

        /// <summary>How long a word stays: a number is gone in under a second, a few words a little later.</summary>
        public static float Life(Pop pop) => pop.kind == PopKind.Alarm ? 1.2f : 0.8f + 0.04f * pop.text.Length;

        /// <summary>Where a new word starts over one that began at <paramref name="lift"/> and has floated up for a share of its life.</summary>
        public static float Above(float lift, float share) => lift + Rise * share + Step;

        /// <summary>A word's size for a share of its life: whole, and gone at the end.</summary>
        public static float Leaving(float share) => Mathf.SmoothStep(0f, 1f, (1f - share) / 0.2f);

        public void Show(Pop pop)
        {
            // Two at once over the sow: the newer one starts above the older one.
            float lift = 0f;
            foreach (var other in words)
                if (other.Live && pop.OverSow && other.pop.OverSow) lift = Mathf.Max(lift, Above(other.lift, other.age / other.life));
            var word = words.Find(w => !w.Live) ?? Add();
            word.pop = pop;
            word.age = 0f;
            word.life = Life(pop);
            word.lift = Mathf.Min(lift, Step * 3f);
            word.last = pop.at ?? (pop.hunter != null ? pop.hunter.position : Vector2.zero);
            bool alarm = pop.kind == PopKind.Alarm;
            word.label.text = pop.text;
            word.label.fontSize = alarm ? 44 : pop.kind == PopKind.Plain ? 19 : 24;
            word.lettering.Dress(LookOf(pop.kind));
        }

        Word Add()
        {
            var word = new Word { label = UiKit.Word(field, 0, 0, 260, 50, "", 20, Look.Cream) };
            word.lettering = word.label.GetComponent<Lettering>();
            words.Add(word);
            return word;
        }

        static Look LookOf(PopKind kind) => kind switch
        {
            PopKind.Good => Look.Gold,
            PopKind.Bad => Look.Alarm,
            PopKind.Alarm => Look.Alarm,
            _ => Look.Cream,
        };

        public void Clear()
        {
            foreach (var word in words) { word.age = word.life; word.label.enabled = false; }
        }

        /// <summary>Out of sight while a menu is open; the next <see cref="Tick"/> carries on with them.</summary>
        public void Hide()
        {
            foreach (var word in words) word.label.enabled = false;
        }

        /// <param name="scale">Interface units per field pixel.</param>
        public void Tick(float dt, Vector2 sow, float scale)
        {
            foreach (var word in words)
            {
                word.label.enabled = word.Live;
                if (!word.Live) continue;
                float t = word.age / word.life;
                if (word.pop.OverSow) word.last = sow;
                else if (word.pop.hunter != null) word.last = word.pop.hunter.position;
                bool alarm = word.pop.kind == PopKind.Alarm;
                var at = place != null ? place(word.last) : word.last * scale;
                float up = OverHead * scale + word.lift + (alarm ? 14f : Rise * t);
                // No room above her at the top of the field: the word goes under her feet instead.
                at.y = at.y - up < 14f ? at.y + 40f * scale + word.lift + (alarm ? 0f : Rise * t) : at.y - up;
                float half = Mathf.Min(word.label.preferredWidth, 260f) / 2f + 6f;
                at.x = Mathf.Clamp(at.x, half, Mathf.Max(half, field.sizeDelta.x - half));
                float pop = word.age < 0.18f ? Mathf.Lerp(0.5f, 1.2f, word.age / 0.18f) : Mathf.Lerp(1.2f, 1f, (word.age - 0.18f) / 0.12f);
                if (alarm) pop *= 1f + 0.08f * Mathf.Sin(word.age * 22f);
                // It shrinks away: faded, its letters showed the layers of their edge and looked like a smudge.
                pop *= Leaving(t);
                word.label.color = Color.white;
                var rect = word.label.rectTransform;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.localScale = Vector3.one * pop;
                rect.anchoredPosition = new Vector2(at.x, -at.y);
                word.age += dt;
            }
        }
    }
}
