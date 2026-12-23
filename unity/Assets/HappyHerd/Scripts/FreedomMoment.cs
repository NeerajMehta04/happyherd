using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The Freedom Moment, when a visitor's task frees a pig. The world stands still while it plays, in three parts:
    /// the deed (a spotlight on the visitor, who says what their deed will change), the release (the light moves to
    /// her crate, it opens and she steps out, her name and breed in big letters), and what it means (a storybook card:
    /// her story, her gift for the next life and how many are free). After the deed a tap, click or Space brings up the card,
    /// and the card stays until she is ready: only its X (or Escape) closes it, so a stray tap or Oink never does.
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
        /// <summary>Seconds the card has been up.</summary>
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
        int freedCount, total, newestIndex;
        readonly List<Color> herd = new();

        SpriteRenderer spotlight, dim;
        static Sprite spotSprite;
        RectTransform speech, banner, card;
        Text speechText, bannerText;
        CanvasGroup cardGroup;
        Image newest;
        float cardSide;   // the field's size on screen when the card was made

        const float SpotAlpha = 0.62f;

        public void Init(GameConfig gameConfig, Hud gameHud, Transform world)
        {
            config = gameConfig;
            hud = gameHud;
            spotlight = HappyHerdGame.Make("Spotlight", SpotSprite(), 51, world).GetComponent<SpriteRenderer>();
            spotlight.color = Color.clear;
            var texture = Texture2D.whiteTexture;
            var square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            // The dark sheet is wider than the field, so it is cut to it (by the game's field mask).
            spotlight.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            dim = HappyHerdGame.Make("Moment Dim", square, 51, world).GetComponent<SpriteRenderer>();
            dim.transform.localScale = Vector3.one * (config.fieldSize / HappyHerdGame.PixelsPerUnit);
            dim.color = Color.clear;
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
        /// <param name="herdColours">The coats of every freed pig, in the book's order, clear for those still waiting.</param>
        /// <param name="herdIndex">Her place in that row.</param>
        public void Begin(FreedPig freed, Quest quest, Vector2 visitorAt, Vector2 freedAt, int freedSoFar, IReadOnlyList<Color> herdColours, int herdIndex, string giftLine)
        {
            Stop();
            pig = freed;
            Quest = quest;
            VisitorAt = visitorAt;
            FreedAt = freedAt;
            freedCount = freedSoFar;
            total = herdColours.Count;
            herd.Clear();
            herd.AddRange(herdColours);
            gift = giftLine;
            newestIndex = herdIndex;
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
            if (dim != null) dim.color = Color.clear;
        }

        void Clean()
        {
            if (speech != null) Destroy(speech.gameObject);
            if (banner != null) Destroy(banner.gameObject);
            if (card != null) Destroy(card.gameObject);
            speech = banner = card = null;
        }

        public void Tick(float dt, bool skip)
        {
            if (!Active) return;
            if (skip && CanSkip) time = config.momentDeedSeconds + config.momentReleaseSeconds;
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
            if (next == Part.Release) { if (speech != null) Destroy(speech.gameObject); speech = null; BuildBanner(); }
            if (next == Part.Meaning) { if (banner != null) Destroy(banner.gameObject); banner = null; BuildCard(); }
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
                    Pop(banner, Mathf.Clamp01((through * config.momentReleaseSeconds - 0.35f) / 0.3f));
                    break;
                }
                case Part.Meaning:
                {
                    // The field dims and the storybook card comes up.
                    float t = Mathf.Clamp01(CardTime / 0.35f);
                    spotlight.color = new Color(1, 1, 1, SpotAlpha * (1f - t));
                    dim.color = new Color(0.08f, 0.05f, 0.03f, 0.55f * t);
                    // The card stays up, so the phone may be turned meanwhile: made again to fit, its X always in reach.
                    if (card != null && !Mathf.Approximately(cardSide, hud.Field.sizeDelta.x)) { Destroy(card.gameObject); BuildCard(); }
                    if (card != null)
                    {
                        cardGroup.alpha = t;
                        card.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, Mathf.SmoothStep(0f, 1f, t));
                        if (newest != null) newest.rectTransform.localScale = Vector3.one * (1f + 0.3f * Mathf.Abs(Mathf.Sin(time * 4f)));
                    }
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
            speechText = UiKit.Label(speech, 10, 4, 220, 48, line, 14, UiKit.Ink, TextAnchor.MiddleCenter, true);
            speech.localScale = Vector3.one * 0.6f;
        }

        void BuildBanner()
        {
            var breed = string.IsNullOrEmpty(Quest.breed) ? "" : $"\n<size=16>{Quest.breed}</size>";
            banner = Over("Name", FreedAt - new Vector2(0, 72f), 320, 70);
            bannerText = UiKit.Label(banner, 0, 0, 320, 70, pig.name.ToUpperInvariant() + breed, 34, Color.white, TextAnchor.MiddleCenter, true);
            var outline = bannerText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.23f, 0.14f, 0.11f, 0.95f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            banner.localScale = Vector3.one * 0.6f;
        }

        /// <summary>She has been in the Shed. Before that a pig is a new friend on the card, not one set free.</summary>
        public bool KnowsShed { get; set; } = true;

        public static string Heading(string name, bool knowsShed) => knowsShed ? $"{name} is free!" : $"{name} joins you!";

        void BuildCard()
        {
            float side = cardSide = hud.Field.sizeDelta.x;
            float w = Mathf.Min(400f, side - 32f), h = 194f;
            card = Over("Story Card", Vector2.one * (config.fieldSize / 2f), w, h);
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0f;
            UiKit.Box(card, 0, 0, w, h, UiKit.Panel);
            // A ribbon of her coat along the top.
            UiKit.Box(card, 14, 7, w - 28, 6, Quest.coat, UiKit.Shape.Fill);

            var portrait = PigCoats.Standing(pig.name, 51f, 14f);
            if (portrait != null)
            {
                var image = UiKit.Node("Portrait", card, 10, 22, 104, 120).gameObject.AddComponent<Image>();
                image.sprite = portrait;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            float x = 120f, tw = w - x - 14f;
            UiKit.Label(card, x, 20, tw - 40f, 30, Heading(pig.name, KnowsShed), 24, UiKit.Accent, TextAnchor.MiddleLeft, true);
            if (!string.IsNullOrEmpty(Quest.breed)) UiKit.Label(card, x, 50, tw, 18, Quest.breed, 13, UiKit.Dim, TextAnchor.MiddleLeft, true);
            UiKit.Label(card, x, 70, tw, 42, pig.story, 13, UiKit.Ink, TextAnchor.UpperLeft);
            if (!string.IsNullOrEmpty(gift))
                UiKit.Label(card, x, 114, tw, 30, gift, 13, Painter.Hex("#2F7D32"), TextAnchor.UpperLeft, true);

            // The herd: one bead per pig, in her coat once she is free; the newest beats.
            float bead = Mathf.Min(14f, (w - 28f - 110f) / Mathf.Max(1, total) - 3f);
            for (int i = 0; i < herd.Count; i++)
            {
                // Those still waiting are small faint dots, so a pale coat is never taken for one.
                bool free = herd[i].a > 0f;
                float size = free ? bead : bead * 0.45f, inset = (bead - size) / 2f;
                var dot = UiKit.Box(card, 14 + i * (bead + 3f) + inset, 160 + inset, size, size,
                    free ? herd[i] : new Color(0.48f, 0.35f, 0.28f, 0.45f), free ? UiKit.Shape.Pill : UiKit.Shape.Fill);
                if (i == newestIndex) newest = dot;
            }
            UiKit.Label(card, w - 118, 154, 106, 26, $"{freedCount} of {total} {(KnowsShed ? "free" : "friends")}", 14, UiKit.Ink, TextAnchor.MiddleRight, true);
            // Big enough for a thumb, on the card's corner.
            UiKit.Button(card, w - 38, -10, 48, 48, "\u00D7", UiKit.Accent, UiKit.OnAccent, Close, 30).name = "Close";
        }
    }
}
