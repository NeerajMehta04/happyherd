using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The Freedom Moment, when a visitor's task frees a pig. The world stands still while it plays, in three parts:
    /// the deed (a spotlight on the visitor, who says what their deed will change), the release (the light moves to
    /// her crate, it opens and she steps out), and what it means (the <see cref="Rescue"/> over the whole window: she
    /// leaps into the sunlight, her name drops in, her friends hop, then her story, her gift and how many are free).
    /// A tap, click or Space goes on to the next step, and it stays until she is ready: only its "Hooray!" button (or
    /// Escape) closes it, so a stray tap or Oink never does.
    /// </summary>
    public class FreedomMoment : MonoBehaviour
    {
        public enum Part { None, Deed, Release, Meaning }

        /// <summary>Which part is playing so many seconds in, and how far through it (0 to 1).</summary>
        public static (Part part, float through) PartAt(float seconds, float deed, float release)
        {
            if (seconds < 0f) return (Part.None, 0f);
            if (seconds < deed) return (Part.Deed, seconds / Mathf.Max(0.01f, deed));
            seconds -= deed;
            if (seconds < release) return (Part.Release, seconds / Mathf.Max(0.01f, release));
            return (Part.Meaning, 1f);   // the card, for as long as she likes
        }

        /// <summary>A part has begun (the game adds its sounds and sparkles).</summary>
        public event Action<Part> PartStarted;
        /// <summary>The moment is over and play goes on.</summary>
        public event Action Ended;

        public bool Active => part != Part.None;
        /// <summary>The deed always plays; during the release a tap brings up the card.</summary>
        public bool CanSkip => part == Part.Release;
        /// <summary>Seconds the rescue has been up.</summary>
        float CardTime => time - config.momentDeedSeconds - config.momentReleaseSeconds;
        public Part Current => part;
        public Quest Quest { get; private set; }
        public Vector2 VisitorAt { get; private set; }
        public Vector2 FreedAt { get; private set; }

        GameConfig config;
        Hud hud;
        float time;
        Part part;
        FreedPig pig;
        string gift;
        int freedCount, total;
        readonly List<string> herd = new();

        SpriteRenderer spotlight;
        static Sprite spotSprite;
        RectTransform speech;
        Rescue rescue;

        const float SpotAlpha = 0.62f;

        public void Init(GameConfig gameConfig, Hud gameHud, Transform world)
        {
            config = gameConfig;
            hud = gameHud;
            spotlight = HappyHerdGame.Make("Spotlight", SpotSprite(), 51, world).GetComponent<SpriteRenderer>();
            spotlight.color = Color.clear;
            // The dark sheet is wider than the field, so it is cut to it (by the game's field mask).
            spotlight.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        /// <summary>A dark sheet three fields wide with a soft round hole in its middle.</summary>
        Sprite SpotSprite()
        {
            if (spotSprite != null) return spotSprite;
            const int side = 512;
            float hole = side / 18f, edge = side / 9.5f;
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(side / 2f, side / 2f));
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hole, edge, d));
                    pixels[y * side + x] = new Color32(20, 12, 8, (byte)(a * 255f));
                }
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            float worldSide = config.fieldSize * 3f / HappyHerdGame.PixelsPerUnit;
            return spotSprite = Sprite.Create(tex, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f), side / worldSide);
        }

        /// <param name="visitorAt">Where the visitor stands.</param>
        /// <param name="freedAt">Where she steps out: her crate's gate, or beside the visitor.</param>
        /// <param name="friends">The pigs freed before her, the newest first: they come to cheer.</param>
        public void Begin(FreedPig freed, Quest quest, Vector2 visitorAt, Vector2 freedAt, int freedSoFar, int pigs, IReadOnlyList<string> friends, string giftLine)
        {
            Stop();
            pig = freed;
            Quest = quest;
            VisitorAt = visitorAt;
            FreedAt = freedAt;
            freedCount = freedSoFar;
            total = pigs;
            herd.Clear();
            herd.AddRange(friends);
            gift = giftLine;
            time = 0f;
            Enter(Part.Deed);
        }

        /// <summary>Ends it at once, with no "Ended" (a new life began).</summary>
        public void Stop()
        {
            part = Part.None;
            time = 0f;
            Clean();
            if (spotlight != null) spotlight.color = Color.clear;
        }

        void Clean()
        {
            if (speech != null) Destroy(speech.gameObject);
            speech = null;
            rescue?.Remove();
            rescue = null;
        }

        public void Tick(float dt, bool skip)
        {
            if (!Active) return;
            if (skip && CanSkip) time = config.momentDeedSeconds + config.momentReleaseSeconds;
            // A tap while she leaps and her name drops in: everything is in its place at once. It never closes it.
            else if (skip && part == Part.Meaning && CardTime < Rescue.Settled) time += Rescue.Settled - CardTime;
            else time += dt;
            var (now, through) = PartAt(time, config.momentDeedSeconds, config.momentReleaseSeconds);
            if (now != part) Enter(now);
            Animate(through);
        }

        /// <summary>Closes the card (its X, or Escape) and play goes on. Nothing happens before the card is up.</summary>
        public void Close()
        {
            if (part != Part.Meaning) return;
            Stop();
            Ended?.Invoke();
        }

        void Enter(Part next)
        {
            part = next;
            if (next == Part.Deed) BuildSpeech();
            if (next == Part.Release) { if (speech != null) Destroy(speech.gameObject); speech = null; }
            if (next == Part.Meaning) BuildRescue();
            PartStarted?.Invoke(next);
        }

        void Animate(float through)
        {
            float fade = Mathf.Clamp01(time / 0.3f);
            float fs = config.fieldSize;
            switch (part)
            {
                case Part.Deed:
                {
                    // The light closes in on the visitor.
                    float close = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / 0.4f));
                    spotlight.transform.position = HappyHerdGame.ToWorld(VisitorAt - new Vector2(0, 22f), fs);
                    spotlight.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, close);
                    spotlight.color = new Color(1, 1, 1, SpotAlpha * fade);
                    Pop(speech, Mathf.Clamp01(time / 0.25f));
                    break;
                }
                case Part.Release:
                {
                    // The light moves to her crate.
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(through * config.momentReleaseSeconds / 0.5f));
                    spotlight.transform.position = HappyHerdGame.ToWorld(Vector2.Lerp(VisitorAt - new Vector2(0, 22f), FreedAt - new Vector2(0, 14f), t), fs);
                    spotlight.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.2f, t);
                    spotlight.color = new Color(1, 1, 1, SpotAlpha);
                    break;
                }
                case Part.Meaning:
                {
                    spotlight.color = new Color(1, 1, 1, SpotAlpha * (1f - Mathf.Clamp01(CardTime / 0.35f)));
                    // It stays up, so the phone may be turned meanwhile: made again to fit, its button always in reach.
                    if (rescue != null && (rescue.Size - hud.Size).sqrMagnitude > 1f) BuildRescue();
                    rescue?.Tick(CardTime);
                    break;
                }
            }
        }

        static void Pop(RectTransform node, float t)
        {
            if (node == null) return;
            float s = t >= 1f ? 1f : 0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 0.5f) + 0.12f * Mathf.Sin(t * Mathf.PI);
            node.localScale = Vector3.one * s;
        }

        /// <summary>A node over the field, centred on a field point, kept inside the field.</summary>
        RectTransform Over(string name, Vector2 fieldPoint, float w, float h)
        {
            var field = hud.Field;
            var at = hud.FieldToUi(fieldPoint, config.fieldSize);
            float side = field.sizeDelta.x;
            float x = Mathf.Clamp(at.x - w / 2f, 6f, side - w - 6f), y = Mathf.Clamp(at.y - h / 2f, 6f, side - h - 6f);
            var node = UiKit.Node(name, field, x, y, w, h);
            node.pivot = new Vector2(0.5f, 0.5f);
            node.anchoredPosition += new Vector2(w / 2f, -h / 2f);
            return node;
        }

        void BuildSpeech()
        {
            string line = string.IsNullOrEmpty(Quest.thanks) ? "Thank you!" : Quest.thanks;
            speech = Over("Thanks", VisitorAt - new Vector2(0, QuestViews.LabelHeight(Quest.id) + 28f), 240, 56);
            UiKit.Box(speech, 0, 0, 240, 56, Color.white);
            UiKit.Label(speech, 10, 4, 220, 48, line, 14, UiKit.Ink, TextAnchor.MiddleCenter, true);
            speech.localScale = Vector3.one * 0.6f;
        }

        /// <summary>She has been in the Shed. Before that a pig is a new friend in her rescue, not one set free.</summary>
        public bool KnowsShed { get; set; } = true;

        public static string Heading(string name, bool knowsShed) => knowsShed ? $"{name} is free!" : $"{name} joins you!";

        void BuildRescue()
        {
            rescue?.Remove();
            rescue = new Rescue(hud.transform, hud.Size, pig, Quest, gift, KnowsShed, herd, freedCount, total, Close);
        }
    }
}
