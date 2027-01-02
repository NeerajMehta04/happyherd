using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The biggest moment in the game, over the whole window: the freed pig leaps out into the sunlight and lands with
    /// a squash, straw flies up, her name drops in letter by letter, her friends hop for joy, and then her breed, her
    /// story, her gift and one more bead for the herd. Everything is worked out from the seconds since it began.
    /// </summary>
    public class Rescue
    {
        /// <summary>When she lands, and when the last thing (the button) is in its place.</summary>
        public const float Land = 0.62f, Settled = 2.7f;
        const float NameAt = Land + 0.04f, FreeAt = 1.15f, FriendsAt = 1.0f, SignAt = 1.45f, CardAt = 1.6f, BeadsAt = 2.05f, ButtonAt = 2.25f;

        class Flying { public RectTransform node; public Vector2 start, speed; public float fall, turn, spin, size; }
        class Twinkle { public RectTransform node; public float phase, size; }

        readonly RectTransform root, rays, pig, sign, card, tray;
        readonly CanvasGroup group;
        readonly Lettering name, joined;
        readonly RectTransform joinedNode;
        readonly PigPicture pigPicture;
        readonly List<PigPicture> cheerers = new List<PigPicture>();
        readonly List<float> hopped = new List<float>();
        readonly Sprite leaping, landed;
        readonly List<RectTransform> friends = new List<RectTransform>(), shades = new List<RectTransform>(), beads = new List<RectTransform>();
        readonly List<Flying> straws = new List<Flying>();
        readonly List<Twinkle> twinkles = new List<Twinkle>();
        readonly RectTransform button;
        readonly ButtonFeel feel;
        readonly Vector2 pigFoot, cardHome, sun;
        readonly float height;
        readonly int freed;

        public Vector2 Size { get; }
        /// <summary>Its one button.</summary>
        public Button Done { get; }

        /// <param name="herd">The friends who come to cheer (freed pigs); the sow herself always does.</param>
        public Rescue(Transform parent, Vector2 size, FreedPig pig, Quest quest, string gift, bool knowsShed, IReadOnlyList<string> herd, int freed, int total, Action close)
        {
            Size = size;
            this.freed = freed;
            float w = size.x, h = height = size.y;
            bool tall = h > w;

            // The words keep to a column: under her on a phone, beside her on a wide window.
            float column = tall ? w / 2f : w * 0.70f, wide = Mathf.Min(470f, w - 30f);
            float buttonTop, beadsTop, cardTop, signTop, nameTop, pigHeight;
            const float cardHeight = 118f, nameHeight = 120f, joinedHeight = 78f;
            if (tall)
            {
                buttonTop = h - 24f - 62f;
                beadsTop = buttonTop - 38f;
                cardTop = beadsTop - cardHeight - 12f;
                signTop = cardTop - 44f;
                float ground = signTop - 12f;
                pigHeight = Mathf.Min(370f, (ground - 200f) * 0.62f);
                pigFoot = new Vector2(w / 2f, ground);
                nameTop = Mathf.Max(14f, (ground - pigHeight - nameHeight - joinedHeight) * 0.46f);
            }
            else
            {
                float block = nameHeight + joinedHeight + 26f + 50f + cardHeight + 12f + 38f + 62f;
                nameTop = Mathf.Max(10f, (h - block) / 2f);
                signTop = nameTop + nameHeight + joinedHeight + 26f;
                cardTop = signTop + 44f;
                beadsTop = cardTop + cardHeight + 12f;
                buttonTop = beadsTop + 38f;
                pigHeight = Mathf.Min(430f, h * 0.58f);
                pigFoot = new Vector2(w * 0.255f, h * 0.80f);
            }
            sun = pigFoot - new Vector2(0f, pigHeight * 0.52f);

            root = UiKit.Node("Rescue", parent, 0, 0, w, h);
            group = root.gameObject.AddComponent<CanvasGroup>();
            var back = root.gameObject.AddComponent<Image>();
            back.color = Painter.Hex("#F6A23C");   // takes every press, so none falls through to the game
            rays = MeshPicture.Rays("Rays", root, 14, size.magnitude, Painter.Hex("#FFF09A"), Painter.Hex("#F69634"), Painter.Hex("#FFE070"), Painter.Hex("#EC8229")).rectTransform;
            rays.anchoredPosition = new Vector2(sun.x, -sun.y);
            Picture(root, "Glow", UiKit.Glow, sun.x - pigHeight * 0.75f, sun.y - pigHeight * 0.75f, pigHeight * 1.5f, pigHeight * 1.5f).color = new Color(1f, 1f, 0.92f, 0.95f);

            // The hill they stand on, with an ink line along its brow.
            float brow = pigFoot.y - pigHeight * 0.17f, round = Mathf.Max(w * 1.15f, 700f);
            float Top(float x) => brow + round * 0.42f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - (x - w / 2f) * (x - w / 2f) / (round * round))));
            MeshPicture.Hill("Hill", root, Resources.Load<Texture2D>("Places/farm-floor"), w, h, Top, 480f);
            var line = new List<Vector2>();
            for (float x = -10f; x <= w + 20f; x += 12f) line.Add(new Vector2(x, Top(x)));
            MeshPicture.Band("Brow", root, line, 7f, Ink);

            // Her friends behind her on both sides, the sow the nearest.
            var cheering = new List<Sprite> { CharacterArt.Load("sow-happy", 51f, 14f) };
            foreach (var friend in herd) if (cheering.Count < 4) cheering.Add(PigCoats.Standing(friend, 51f, 14f));
            for (int i = cheering.Count - 1; i >= 0; i--)
            {
                if (cheering[i] == null) continue;
                float tallness = pigHeight * (i < 2 ? 0.36f : 0.30f), off = pigHeight * (i < 2 ? 0.60f : 0.70f) * (i % 2 == 0 ? -1f : 1f);
                float x = Mathf.Clamp(pigFoot.x + off, tallness * 0.45f, (tall ? w : column - wide / 2f) - tallness * 0.45f), foot = Top(x) + pigHeight * (i < 2 ? 0.20f : 0.01f);
                shades.Add(UiKit.Centre(Picture(root, "Shade", UiKit.Shadow, x - tallness * 0.42f, foot - tallness * 0.10f, tallness * 0.84f, tallness * 0.20f).rectTransform));
                var friend = PigPicture.Make(root, "Friend", cheering[i], x - tallness / 2f, foot - tallness, tallness, tallness, i * 1.7f);
                cheerers.Add(friend);
                hopped.Add(0f);
                friends.Add(UiKit.Pivot(friend.rectTransform, 0.5f, 0.02f));
            }

            var seeds = new System.Random(5);
            float Next(float a, float b) => a + (b - a) * (float)seeds.NextDouble();
            var colours = new[] { Painter.Hex("#F4D06A"), Painter.Hex("#FFFAE1"), Painter.Hex("#F05A6E"), Painter.Hex("#8CC63F"), Painter.Hex("#F4D06A") };

            Picture(root, "Shade", UiKit.Shadow, pigFoot.x - pigHeight * 0.36f, pigFoot.y - pigHeight * 0.075f, pigHeight * 0.72f, pigHeight * 0.14f);
            leaping = PigCoats.Standing(pig.name, 51f, 14f);
            landed = PigCoats.Laughing(pig.name) ?? leaping;
            pigPicture = PigPicture.Make(root, pig.name, leaping, pigFoot.x - pigHeight / 2f, pigFoot.y - pigHeight, pigHeight, pigHeight);
            this.pig = UiKit.Pivot(pigPicture.rectTransform, 0.5f, 0.015f);

            for (int i = 0; i < 46; i++)
            {
                var straw = UiKit.Sheet("Straw", root, 0, 0, Next(13f, 22f), 5.4f, UiKit.Straw);
                straw.color = colours[i % colours.Length];
                float angle = Next(0.06f, 0.94f) * Mathf.PI, speed = Next(260f, 900f);
                straws.Add(new Flying
                {
                    node = UiKit.Centre(straw.rectTransform), start = pigFoot - new Vector2(Next(-40f, 40f), pigHeight * 0.15f),
                    speed = new Vector2(Mathf.Cos(angle) * speed * 0.6f, -Mathf.Sin(angle) * speed), fall = Next(300f, 560f), turn = Next(0f, 360f), spin = Next(-420f, 420f),
                });
            }
            var sparkle = PanelIcons.FromTexture(Resources.Load<Texture2D>("Effects/sparkle"));
            for (int i = 0; i < 14 && sparkle != null; i++)
            {
                bool heart = i % 4 == 0;
                float angle = i / 14f * Mathf.PI * 2f + Next(-0.2f, 0.2f), far = pigHeight * Next(0.56f, 0.80f), side = Next(26f, 46f);
                var image = Picture(root, "Twinkle", heart ? PanelIcons.Heart() : sparkle, sun.x + Mathf.Cos(angle) * far - side / 2f, sun.y + Mathf.Sin(angle) * far * 0.9f - side / 2f, side, side);
                if (heart) image.color = Painter.Hex("#F05A6E");
                twinkles.Add(new Twinkle { node = UiKit.Centre(image.rectTransform), phase = Next(0f, 1f) });
            }

            // Her name, and what has become of her.
            string heading = FreedomMoment.Heading(pig.name, knowsShed);
            name = UiKit.Word(root, column - wide / 2f, nameTop, wide, nameHeight, pig.name, 122, Look.Blush, tilt: 5f).GetComponent<Lettering>();
            var under = UiKit.Word(root, column - wide / 2f, nameTop + nameHeight - 6f, wide, joinedHeight, heading.Substring(pig.name.Length + 1), 76, Look.Gold);
            joined = under.GetComponent<Lettering>();
            joinedNode = UiKit.Centre(under.rectTransform);

            card = UiKit.Node("Story", root, column - wide / 2f, cardTop, wide, cardHeight);
            cardHome = card.anchoredPosition;
            UiKit.Sheet("Card", card, 0, 0, wide, cardHeight, UiKit.Tray);
            bool given = !string.IsNullOrEmpty(gift);
            var story = UiKit.Label(card, 22, 14, wide - 44, given ? 56 : 84, pig.story, 19, UiKit.Ink, TextAnchor.MiddleCenter);
            Fit(story, 13);
            if (given) Fit(UiKit.Label(card, 16, 72, wide - 32, 28, gift, 17, Painter.Hex("#2F7D32"), TextAnchor.MiddleCenter, true), 11);
            if (!string.IsNullOrEmpty(quest.breed))
            {
                float signWidth = Mathf.Clamp(quest.breed.Length * 14f + 44f, 150f, 330f);
                sign = UiKit.Sign(root, column - signWidth / 2f, signTop, signWidth, 48, quest.breed, 28, -2f).transform.parent as RectTransform;
                UiKit.Pivot(sign, 0.5f, 1f);
            }

            // The herd: one bead for each pig; hers drops in last.
            tray = UiKit.Node("Herd", root, column - wide / 2f, beadsTop, wide, 26f);
            float each = Mathf.Min(18f, (wide - 104f) / Mathf.Max(1, total));
            for (int i = 0; i < total; i++)
            {
                UiKit.Sheet("Hole", tray, i * each, 5, each - 2f, each - 2f, BeadSprite()).color = Painter.Hex("#D9C6A6");
                if (i >= freed) continue;
                var bead = UiKit.Sheet("Bead", tray, i * each, 5, each - 2f, each - 2f, BeadSprite());
                bead.color = Painter.Hex("#FFCE54");
                beads.Add(UiKit.Centre(bead.rectTransform));
            }
            UiKit.Word(tray, wide - 98f, 0, 98, 26, $"{freed} of {total}", 23, Look.Cream, TextAnchor.MiddleRight, 0f);

            Done = UiKit.Button(root, column - 115f, buttonTop, 230, 62, "Hooray!", UiKit.Go, UiKit.OnAccent, close, 36);
            Done.name = "Close";
            button = (RectTransform)Done.transform;
            feel = UiKit.Feel(Done);
            Tick(0f);
        }

        static Texture2D ink;
        static Texture2D Ink => ink != null ? ink : ink = MeshPicture.Profile(_ => Painter.Hex("#4A2A20"));

        static Sprite beadPicture;
        static Sprite BeadSprite()
        {
            if (beadPicture != null) return beadPicture;
            var p = new Painter(new Rect(0, 0, 20, 20));
            p.Circle(10, 10, 10, Painter.Hex("#4A2A20"));
            p.Circle(10, 10, 7.4f, Color.white);
            return beadPicture = p.ToSprite(1f);
        }

        /// <summary>Smaller words when there are more of them than fit.</summary>
        static void Fit(Text text, int least)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = least;
            text.resizeTextMaxSize = text.fontSize;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = UiKit.Node(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != UiKit.Shadow;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>How she is stretched (1 is her shape) and how high off the ground, so many seconds in; the height is a share of her own.</summary>
        public static (float wide, float tall, float up) Leap(float t)
        {
            if (t < 0.12f) return (1f + t, 1f - t * 1.6f, 0f);   // she crouches
            if (t < Land)
            {
                float u = (t - 0.12f) / (Land - 0.12f), v = Mathf.Abs(Mathf.Cos(u * Mathf.PI));
                return (1f - 0.10f * v, 1f + 0.12f * v, 0.55f * Mathf.Sin(u * Mathf.PI));
            }
            float since = t - Land, spring = Mathf.Exp(-6f * since) * Mathf.Cos(15f * since);
            if (t < 1.75f) return (1f + 0.20f * spring, 1f - 0.20f * spring, 0f);
            // Then little hops for joy.
            float hop = Mathf.Abs(Mathf.Sin((t - 1.75f) / 0.85f * Mathf.PI)), squash = Mathf.Max(0f, 1f - hop * 3f) * 0.05f * Mathf.Clamp01((t - 1.75f) * 4f);
            return (1f + squash, 1f - squash, 0.055f * hop);
        }

        public void Tick(float t)
        {
            group.alpha = Mathf.Clamp01(t / 0.16f);
            rays.localRotation = Quaternion.Euler(0f, 0f, -t * 5f);

            float tallness = pig.sizeDelta.y;
            var (wide, high, up) = Leap(t);
            // She runs through the air, and laughs once she has landed (that drawing has no bones).
            pigPicture.Show(t < Land ? leaping : landed, t < Land || landed == leaping);
            pigPicture.Walking = t > 0.12f && t < Land;
            pigPicture.Phase = t * 20f;
            float grown = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(t / Land));   // she comes towards us as she leaps
            pig.localScale = new Vector3(wide * grown, high * grown, 1f);
            pig.anchoredPosition = new Vector2(pigFoot.x, -(pigFoot.y - up * tallness));
            pig.localRotation = Quaternion.Euler(0f, 0f, t < Land ? 0f : 3f * Mathf.Sin((t - Land) * 2.6f) * Mathf.Clamp01(t - Land));

            for (int i = 0; i < friends.Count; i++)
            {
                float since = t - FriendsAt - (friends.Count - 1 - i) * 0.12f;
                float jump = since > 0f ? Mathf.Abs(Mathf.Sin(since * (4.6f + i * 0.35f))) : 0f, pop = since > 0f ? ButtonFeel.Back(since / 0.3f) : 0f;
                float squash = 0.08f * Mathf.Max(0f, 1f - jump * 3f);
                // Each time one comes down her ears fly, and her tail doesn't stop wagging.
                float hops = since > 0f ? Mathf.Floor(since * (4.6f + i * 0.35f) / Mathf.PI) : 0f;
                if (since > 0f) cheerers[i].Motion.Wag(0.5f);
                if (hops > hopped[i]) cheerers[i].Motion.Bump(0.8f);
                hopped[i] = hops;
                shades[i].localScale = Vector3.one * (pop * (1f - 0.25f * jump));
                friends[i].localScale = new Vector3(pop * (1f + squash), pop * (1f - squash), 1f);
                friends[i].localPosition = new Vector3(friends[i].localPosition.x, FriendFoot(i) + jump * tallness * 0.075f, 0f);
            }

            float flown = t - Land;
            foreach (var straw in straws)
            {
                float x = straw.start.x + straw.speed.x * flown, y = straw.start.y + straw.speed.y * flown + straw.fall * flown * flown;
                bool seen = flown > 0f && y < height + 30f;
                if (straw.node.gameObject.activeSelf != seen) straw.node.gameObject.SetActive(seen);
                if (!seen) continue;
                straw.node.anchoredPosition = new Vector2(x, -y);
                straw.node.localRotation = Quaternion.Euler(0f, 0f, straw.turn + straw.spin * flown);
            }
            foreach (var twinkle in twinkles)
                twinkle.node.localScale = Vector3.one * (Mathf.Clamp01(flown * 2f) * Mathf.Max(0f, Mathf.Sin((t * 0.62f + twinkle.phase) % 1f * Mathf.PI * 2f)));

            name.Since = Mathf.Max(0f, t - NameAt);
            joinedNode.localScale = Vector3.one * Grow(t - FreeAt);
            if (sign != null)
            {
                float since = t - SignAt;
                sign.localScale = Vector3.one * Grow(since);
                sign.localRotation = Quaternion.Euler(0f, 0f, -2f + (since > 0f ? 22f * Mathf.Exp(-3.4f * since) * Mathf.Cos(8f * since) : 0f));
            }
            card.anchoredPosition = cardHome - new Vector2(0f, (1f - (t > CardAt ? ButtonFeel.Back((t - CardAt) / 0.32f, 1.4f) : 0f)) * (height + cardHome.y + 40f));
            for (int i = 0; i < beads.Count; i++)
            {
                // Those before her run in quickly; hers comes last, bigger, and keeps beating.
                bool hers = i == freed - 1;
                float since = t - BeadsAt - (hers ? 0.35f : i * 0.3f / Mathf.Max(1, freed));
                float size = since <= 0f ? 0f : hers ? ButtonFeel.Back(since / 0.3f, 4f) * (1.12f + 0.12f * Mathf.Sin(t * 5f)) : 1f;
                beads[i].localScale = Vector3.one * size;
            }
            tray.gameObject.SetActive(t > CardAt + 0.2f);
            button.gameObject.SetActive(t > ButtonAt);
            feel.Swell = t <= ButtonAt ? 0f : ButtonFeel.Back((t - ButtonAt) / 0.28f) * (1f + 0.03f * Mathf.Sin(Mathf.Max(0f, t - Settled) * 5f));
        }

        static float Grow(float since) => since <= 0f ? 0f : ButtonFeel.Back(since / 0.28f);

        readonly List<float> feet = new List<float>();
        float FriendFoot(int i)
        {
            while (feet.Count <= i) feet.Add(friends[feet.Count].localPosition.y);
            return feet[i];
        }

        public void Remove()
        {
            if (root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(root.gameObject);
            else UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
}
