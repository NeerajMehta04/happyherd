using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// A chunky meter: a big icon over the end of a dark track with a glossy colour in it. What she gains makes the
    /// icon jump; what she loses stays pale for a moment, so a loss is seen; nearly empty, the icon throbs, and in danger
    /// the whole track glows red, so that an empty one is the loudest of all.
    /// </summary>
    public class Meter
    {
        public const float Height = 44f, Low = 0.3f;
        const float BarLeft = 20f, BarHeight = 28f, Inset = 4f, Least = 14f;

        readonly RectTransform icon, fill, ghost;
        readonly Image colour, alarm;
        readonly Text value;
        readonly float room;
        float last = -1f, trail, jump, time;

        public Meter(Transform parent, float x, float y, float w, string name, Sprite picture, Color tint)
        {
            var root = UiKit.Node(name, parent, x, y, w, Height);
            var track = UiKit.Sheet("Track", root, BarLeft, (Height - BarHeight) / 2f, w - BarLeft, BarHeight, UiKit.Track).transform;
            room = w - BarLeft - Inset * 2f;
            alarm = UiKit.Sheet("Alarm", track, 2f, 2f, w - BarLeft - 4f, BarHeight - 4f, UiKit.Fluid);
            alarm.enabled = false;
            var pale = UiKit.Sheet("Loss", track, Inset, Inset, room, BarHeight - Inset * 2f, UiKit.Fluid);
            pale.color = Painter.Hex("#FFE9D6");
            ghost = pale.rectTransform;
            colour = UiKit.Sheet("Fill", track, Inset, Inset, room, BarHeight - Inset * 2f, UiKit.Fluid);
            fill = colour.rectTransform;
            UiKit.Word(track, 31, 0, w - BarLeft - 79, BarHeight, name, 15, Look.Cream, TextAnchor.MiddleLeft, 0f);
            value = UiKit.Word(track, w - BarLeft - 70, 0, 60, BarHeight, "", 17, Look.Cream, TextAnchor.MiddleRight, 0f);
            if (picture != null) icon = UiKit.Centre(PanelIcons.Place(root, picture, 0, 0, Height, tint).rectTransform);
        }

        /// <param name="danger">This one needs her care now.</param>
        public void Set(float fraction, string words, Color shade, float dt, bool danger = false)
        {
            fraction = Mathf.Clamp01(fraction);
            if (last < 0f) last = trail = fraction;
            if (fraction > last + 0.02f) jump = 1f;
            last = fraction;
            trail = Mathf.Max(fraction, trail - dt * 0.35f);
            jump = Mathf.Max(0f, jump - dt * 2.6f);
            time += dt;
            Fill(fill, fraction);
            Fill(ghost, trail);
            colour.color = shade;
            value.text = words;
            alarm.enabled = danger;
            if (danger) alarm.color = Glow(time);
            if (icon == null) return;
            float throb = danger ? 0.2f * Mathf.Abs(Mathf.Sin(time * 5f)) : fraction < Low ? 0.13f * Mathf.Abs(Mathf.Sin(time * 5f)) : 0f;
            icon.localScale = Vector3.one * (1f + throb + 0.3f * Mathf.Sin(jump * Mathf.PI));
        }

        /// <summary>The red of a track in danger: it swells and ebbs, but never goes out.</summary>
        public static Color Glow(float time) => Color.Lerp(Painter.Hex("#A3201A"), Painter.Hex("#FF4B36"), 0.5f + 0.5f * Mathf.Sin(time * 7f));

        void Fill(RectTransform bar, float fraction)
        {
            bar.gameObject.SetActive(fraction > 0.005f);
            bar.sizeDelta = new Vector2(Mathf.Max(Least, room * fraction), bar.sizeDelta.y);
        }
    }

    /// <summary>A counter: an icon over the end of a brown plate with a number and what it counts. It jumps when the number changes.</summary>
    public class Chip
    {
        public const float Height = 42f;
        readonly RectTransform root;
        readonly Image icon;
        readonly Text name, value;
        readonly float room;
        readonly int size;
        float jump;

        public Chip(Transform parent, float x, float y, float w, string title, Sprite picture, int size = 19, Color? tint = null)
        {
            this.size = size;
            root = UiKit.Centre(UiKit.Node(title, parent, x, y, w, Height));
            UiKit.Sheet("Plate", root, 10, 1, w - 10, Height - 2, UiKit.Plate);
            if (picture != null) icon = PanelIcons.Place(root, picture, 0, 2, 38, tint ?? Color.white);
            room = w - 44f;
            name = UiKit.Label(root, 40, 4, room, 15, title, 11, Painter.Hex("#FFE3B8"), TextAnchor.MiddleCenter, true);
            UiKit.Shrink(name, 7);
            value = UiKit.Word(root, 40, 15, room, 23, "", size, Look.Cream, tilt: 0f);
        }

        public void Set(string number, float dt, string title = null, Sprite picture = null)
        {
            if (title != null) name.text = title;
            if (picture != null && icon != null) icon.sprite = picture;
            if (value.text != number)
            {
                if (value.text.Length > 0) jump = 1f;
                UiKit.Refit(value, number, size);
            }
            jump = Mathf.Max(0f, jump - dt * 2.6f);
            root.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(jump * Mathf.PI));
        }
    }

    /// <summary>
    /// Where she is, on a wooden board, and the way on: a place for each friend who opens the road. A freed one looks
    /// out of hers in her own coat; the others are faint.
    /// </summary>
    public class PlaceBoard
    {
        const float Slot = 36f, Step = 40f;
        readonly Text name, caption;
        readonly RectTransform row;
        readonly bool middle;
        readonly List<RectTransform> heads = new();
        int shown = int.MinValue, free = -1;
        float jump;

        public PlaceBoard(Transform parent, Rect board, Rect slots, Rect words, bool centred)
        {
            middle = centred;
            name = UiKit.Sign(parent, board.x, board.y, board.width, board.height, "", 27, 1.2f);
            row = UiKit.Node("Friends", parent, slots.x, slots.y, slots.width, slots.height);
            caption = UiKit.Label(parent, words.x, words.y, words.width, words.height, "", 13, UiKit.Dim, centred ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
            UiKit.Shrink(caption, 8);
        }

        public void Set(HerdSim sim, float dt)
        {
            string where = sim.WhereLine;
            int dot = where.IndexOf(" · ", StringComparison.Ordinal);
            if (name.text != sim.Place.name) UiKit.Refit(name, sim.Place.name, 27);
            string next = dot < 0 ? where : where.Substring(dot + 3);
            caption.text = char.ToUpperInvariant(next[0]) + next.Substring(1);
            bool open = sim.PigsToGo == 0;
            caption.color = open ? Painter.Hex("#2F7D32") : UiKit.Dim;

            int key = (sim.PlaceIndex * 1000 + sim.Progress.freedPigs.Count) * (open ? -1 : 1);
            if (key != shown)
            {
                shown = key;
                var friends = sim.GateFriends(out int needed);
                // A road opened long ago stays open, whoever opened it.
                if (open && friends.Count > 0) needed = friends.Count;
                if (free >= 0 && friends.Count > free) jump = 1f;
                free = friends.Count;
                Build(friends, needed);
            }
            jump = Mathf.Max(0f, jump - dt * 1.4f);
            for (int i = 0; i < heads.Count; i++)
                heads[i].localScale = Vector3.one * (i == heads.Count - 1 ? 1f + 0.4f * Mathf.Sin(jump * Mathf.PI) : 1f);
        }

        void Build(IReadOnlyList<string> friends, int needed)
        {
            for (int i = row.childCount - 1; i >= 0; i--) UiKit.Drop(row.GetChild(i).gameObject);
            heads.Clear();
            float left = middle ? (row.sizeDelta.x - needed * Step + Step - Slot) / 2f : 0f;
            for (int i = 0; i < needed; i++)
            {
                bool here = i < friends.Count;
                var slot = UiKit.Sheet("Slot", row, left + i * Step, 0, Slot, Slot, here ? UiKit.Warm : UiKit.Track).transform;
                if (here) slot.GetComponent<Image>().color = Painter.Hex("#FFD45A");
                var head = PanelIcons.PigHead(here ? friends[i] : null);
                if (head == null) continue;
                // She looks out of the slot over its lower edge, ears over the top.
                float w = here ? 31f : 26f, h = w * head.rect.height / head.rect.width;
                float foot = here ? Slot - UiKit.ButtonLip - 2.5f : Slot - 4f;
                var face = PanelIcons.Place(slot, head, (Slot - w) / 2f, foot - h, w, h, here ? Color.white : new Color(1f, 0.93f, 0.85f, 0.3f));
                if (here) heads.Add(UiKit.Pivot(face.rectTransform, 0.5f, 0f));
            }
        }
    }

    /// <summary>Who has come, as a portrait that stands out over the card, what they ask of her, and the time they still wait.</summary>
    public class VisitorCard
    {
        readonly Image tile, bust;
        readonly Rect tileAt;
        readonly Text name, task, hint, seconds;
        readonly RectTransform clock, clockFill;
        readonly Image clockColour;
        readonly float hintHeight, clockTop;
        string picture;
        float pop = 1f, time;
        /// <summary>The strip's room for the task.</summary>
        public const float TaskAcross = 290f;

        /// <param name="wide">Beside the field there is less room across, so the hint goes under the portrait. Otherwise it is a slim strip under the field, with who it is at its right end.</param>
        public VisitorCard(Transform parent, float x, float y, float w, float h, bool wide)
        {
            var root = UiKit.Node("Card", parent, x, y, w, h);
            UiKit.Sheet("Paper", root, 0, 0, w, h, UiKit.Tray);
            tileAt = wide ? new Rect(9, 9, 84, 88) : new Rect(9, 9, 74, h - 24);
            tile = UiKit.Sheet("Tile", root, tileAt.x, tileAt.y, tileAt.width, tileAt.height, UiKit.Warm);
            bust = UiKit.Node("Portrait", root, 0, 0, 10, 10).gameObject.AddComponent<Image>();
            bust.raycastTarget = false;
            float left = tileAt.xMax + 9f, across = w - left - 12f;
            name = UiKit.Label(root, wide ? left : left + TaskAcross, 8, wide ? across : across - TaskAcross, wide ? 16 : 24, "", wide ? 12 : 13, UiKit.Dim, wide ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true);
            UiKit.Shrink(name, 8);
            task = UiKit.Word(root, left, wide ? 23 : 5, wide ? across : TaskAcross, wide ? 72 : 30, "", 22, Look.Gold, wide ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, 0f);
            float hintLeft = wide ? 14f : left, hintAcross = wide ? w - 28f : across, hintTop = wide ? 101f : 35f;
            clockTop = h - (wide ? 32f : 34f);
            hintHeight = clockTop - hintTop - 2f;
            hint = UiKit.Label(root, hintLeft, hintTop, hintAcross, hintHeight, "", 13, UiKit.Ink, TextAnchor.UpperLeft);
            UiKit.Shrink(hint, 9);
            clock = UiKit.Sheet("Clock", root, hintLeft, clockTop, hintAcross, 21, UiKit.Track).rectTransform;
            clockColour = UiKit.Sheet("Left", clock, 4, 4, hintAcross - 8, 13, UiKit.Fluid);
            clockFill = clockColour.rectTransform;
            seconds = UiKit.Word(clock, hintAcross - 58, -1, 50, 21, "", 16, Look.Cream, TextAnchor.MiddleRight, 0f);
        }

        /// <param name="left">The share of their time still left; below 0 there is no clock.</param>
        public void Set(string who, string what, string how, string shows, Color back, float left, string count, bool hurry, float dt)
        {
            name.text = who;
            if (task.text != what) UiKit.Refit(task, what, 22);
            hint.text = how;
            bool timed = left >= 0f;
            hint.rectTransform.sizeDelta = new Vector2(hint.rectTransform.sizeDelta.x, timed ? hintHeight : hintHeight + 22f);
            tile.color = back;
            if (shows != picture)
            {
                picture = shows;
                pop = 0f;
                Show(shows);
            }
            pop = Mathf.Min(1f, pop + dt / 0.35f);
            time += dt;
            bust.rectTransform.localScale = Vector3.one * (0.6f + 0.4f * ButtonFeel.Back(pop));
            clock.gameObject.SetActive(timed);
            if (!timed) return;
            clockFill.sizeDelta = new Vector2(Mathf.Max(11f, (clock.sizeDelta.x - 8f) * Mathf.Clamp01(left)), clockFill.sizeDelta.y);
            clockColour.color = Painter.Hex(hurry ? "#FF4B36" : left > 0.55f ? "#7ACB3C" : "#FFB52E");
            seconds.text = count;
            seconds.rectTransform.localScale = Vector3.one * (hurry ? 1f + 0.1f * Mathf.Abs(Mathf.Sin(time * 6f)) : 1f);
        }

        /// <summary>The picture stands on the tile's lower edge and may look out over its top.</summary>
        void Show(string shows)
        {
            var sprite = PanelIcons.Portrait(shows);
            bust.enabled = sprite != null;
            if (sprite == null) return;
            bust.sprite = sprite;
            float scale = Mathf.Min((tileAt.width + 8f) / sprite.rect.width, (tileAt.height + 8f) / sprite.rect.height);
            var size = sprite.rect.size * scale;
            var at = bust.rectTransform;
            at.pivot = new Vector2(0.5f, 0f);
            at.sizeDelta = size;
            at.anchoredPosition = new Vector2(tileAt.center.x, -(tileAt.yMax - UiKit.ButtonLip - 2.5f));
        }
    }

    /// <summary>
    /// The Oink: one big button that is its own meter. It fills with colour as it recharges, and when it is full she
    /// calls out of it.
    /// </summary>
    public class OinkButton
    {
        public readonly Button button;
        readonly Image fluid;
        readonly RectTransform window, head;
        readonly Image face;
        readonly Text word, under;
        readonly Sprite calling, resting;
        readonly float width;
        readonly bool round;
        /// <summary>Which of its words has room for how big a letter.</summary>
        readonly int size = 34;
        bool full = true;
        float jump;

        /// <summary>The wide one of a computer's screen.</summary>
        public OinkButton(Transform parent, float x, float y, float w, float h, Action press)
        {
            width = w;
            var root = UiKit.Node("Oink", parent, x, y, w, h);
            var back = UiKit.Sheet("Face", root, 0, 0, w, h, UiKit.Warm);
            back.raycastTarget = true;
            back.color = Painter.Hex("#B98E6C");
            UiKit.Centre(back.rectTransform);
            button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => press());
            ButtonFeel.On(root.gameObject, back.rectTransform);
            window = UiKit.Node("Charge", back.transform, 0, 0, w, h);
            window.gameObject.AddComponent<RectMask2D>();
            fluid = UiKit.Sheet("Fluid", window, 0, 0, w, h, UiKit.Warm);
            calling = PanelIcons.Sow("oink");
            resting = PanelIcons.Sow("calm");
            if (calling != null)
            {
                face = PanelIcons.Place(back.transform, calling, 6, -15, 90, Color.white);
                head = UiKit.Centre(face.rectTransform);
            }
            word = UiKit.Word(back.transform, 94, 8, w - 102, 40, "Oink!", size, Look.Cream);
            under = UiKit.Word(back.transform, 94, 49, w - 102, 18, "", 14, Look.Cream, tilt: 0f);
        }

        /// <summary>The round one under the right thumb: it fills from below, and calls the moment it is touched.</summary>
        /// <param name="across">How wide it is; its lower edge and her ears reach past that.</param>
        public OinkButton(Transform parent, Vector2 middle, float across, Action press)
        {
            round = true;
            size = Mathf.RoundToInt(across * 0.235f);
            float tall = across * UiKit.DiscTall, edge = across * UiKit.DiscInset;
            var root = UiKit.Node("Oink", parent, middle.x - across / 2f, middle.y - across / 2f, across, tall);
            var back = UiKit.Node("Face", root, 0, 0, across, tall).gameObject.AddComponent<Image>();
            back.sprite = UiKit.Disc;
            back.color = Painter.Hex("#B98E6C");
            UiKit.Centre(back.rectTransform);
            button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            root.gameObject.AddComponent<AtOnce>().press = press;
            ButtonFeel.On(root.gameObject, back.rectTransform);
            fluid = UiKit.Node("Fluid", back.transform, edge, edge, across - edge * 2f, across - edge * 2f).gameObject.AddComponent<Image>();
            fluid.sprite = UiKit.DiscFill;
            fluid.type = Image.Type.Filled;
            fluid.fillMethod = Image.FillMethod.Vertical;
            fluid.fillOrigin = (int)Image.OriginVertical.Bottom;
            fluid.raycastTarget = false;
            calling = PanelIcons.Sow("oink");
            resting = PanelIcons.Sow("calm");
            if (calling != null)
            {
                float side = across * 0.66f;
                face = PanelIcons.Place(back.transform, calling, (across - side) / 2f + 2f, -across * 0.13f, side, Color.white);
                head = UiKit.Centre(face.rectTransform);
            }
            word = UiKit.Word(back.transform, across * 0.06f, across * 0.5f, across * 0.88f, across * 0.26f, "Oink!", size, Look.Cream, tilt: 2f);
            under = UiKit.Word(back.transform, across * 0.17f, across * 0.755f, across * 0.66f, across * 0.12f, "", Mathf.RoundToInt(across * 0.09f), Look.Cream, tilt: 0f);
        }

        /// <summary>Presses as the finger comes down, not as it leaves: a hunter is close.</summary>
        class AtOnce : MonoBehaviour, IPointerDownHandler
        {
            public Action press;
            public void OnPointerDown(PointerEventData _)
            {
                if (GetComponent<Button>().interactable) press();
            }
        }

        /// <param name="shows">A picture in her place, for when the button does something else.</param>
        public void Set(string says, string below, float charge, Color shade, bool ready, float dt, Sprite shows = null)
        {
            if (word.text != says) UiKit.Refit(word, says, size);
            if (under.text != below) UiKit.Refit(under, below, round ? Mathf.RoundToInt(size * 0.4f) : 14);
            if (round) fluid.fillAmount = Mathf.Clamp01(charge);
            else window.sizeDelta = new Vector2(width * Mathf.Clamp01(charge), window.sizeDelta.y);
            fluid.color = shade;
            button.interactable = ready;
            if (ready && !full) jump = 1f;
            full = ready;
            jump = Mathf.Max(0f, jump - dt * 2.2f);
            if (head == null) return;
            var now = shows != null ? shows : ready || resting == null ? calling : resting;
            if (face.sprite != now) face.sprite = now;
            face.color = ready ? Color.white : new Color(0.86f, 0.78f, 0.76f);
            head.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(jump * Mathf.PI));
        }
    }
}
