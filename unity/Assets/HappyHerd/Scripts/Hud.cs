using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>The bars, quest card, buttons, messages and field labels from index.html.</summary>
    public class Hud : MonoBehaviour
    {
        RectTransform first, second, field;
        Text message, placeTitle, placeUnder, freedText, visitorName;
        Image messageBox, freedBox;
        Meter life, food, happy;
        Chip age, season, fed, taken, friends;
        PlaceBoard board;
        VisitorCard card;
        OinkButton oink;
        readonly Sprite[] seasonIcons = new Sprite[4];
        Action useBlast, openMenu;
        FieldTouch touch;
        /// <summary>Where the stick or a finger on the field sends her.</summary>
        public Steering Steering { get; } = new Steering();
        readonly List<Text> babyLabels = new();
        /// <summary>The field is quite dark as she is taken to the Shed: no small words hang in it.</summary>
        public bool Dark { get; set; }
        readonly List<Text> friendLabels = new();
        Text roadLabel;
        readonly Text[] orbLabels = new Text[3];
        float freedUntil, titleAge = TitleSeconds;
        readonly NewsQueue news = new NewsQueue();
        PopWords words;
        bool wide, thumbs;
        /// <summary>The panels were built for this much room under the field or beside it.</summary>
        float builtFor;
        float panelScale = 1f;
        const float TitleSeconds = 2.6f;
        Text cue;

        /// <summary>The whole window in interface units.</summary>
        public Vector2 Size { get; private set; }
        /// <summary>The field's area of the interface, for things laid over the field.</summary>
        public RectTransform Field => field;

        /// <summary>Hides the news and words while a Freedom Moment has the screen.</summary>
        public bool Hush { get; set; }
        /// <summary>A menu is open over the still game: big words on the field wait, so they don't run into the menu's own.</summary>
        public bool Quiet { get; set; }

        /// <summary>Seconds the arrival banner stays after the arrival moment.</summary>
        public const float CueLinger = 2.5f;

        /// <summary>Sound and difficulty are in the Settings menu, reached with the pause button.</summary>
        public void Init(Action useBlast, Action openMenu)
        {
            Size = new Vector2(540, 960);
            this.useBlast = useBlast;
            this.openMenu = openMenu;
            for (int i = 0; i < seasonIcons.Length; i++) seasonIcons[i] = PanelIcons.Load(PanelIcons.Seasons[i]);
            field = UiKit.Node("Field Area", transform, 0, 0, 480, 480);
            // Behind the panels: what is no button leads her.
            var window = UiKit.Node("Field Touch", transform, 0, 0, Size.x, Size.y);
            window.gameObject.AddComponent<Image>().color = Color.clear;
            touch = window.gameObject.AddComponent<FieldTouch>();
            touch.steering = Steering;
            touch.doubleTapped = useBlast;
            thumbs = true;
            BuildPanels(ScreenLayout.For(540, 960).second.size);
            BuildOverField();
        }

        /// <summary>
        /// The panels for this shape of screen. On a phone they are as wide as the field: where she is and her needs over
        /// it, the visitor's strip under it, then the stick and the round Oink under the thumbs. On a phone held sideways
        /// the stick and the Oink stand at the sides. The counts have no room beside the thumbs; the pause menu shows them.
        /// </summary>
        /// <param name="room">The size of the second panel, in the panels' own units.</param>
        void BuildPanels(Vector2 room)
        {
            if (first != null) UiKit.Drop(first.gameObject);
            if (second != null) UiKit.Drop(second.gameObject);
            friends = season = fed = taken = null;
            first = UiKit.Node("Needs", transform, 0, 0, 0, 0);
            second = UiKit.Node("Quest", transform, 0, 0, 0, 0);
            // Under the words laid over the field and the menus.
            second.SetAsFirstSibling();
            first.SetAsFirstSibling();
            touch.transform.SetAsFirstSibling();
            builtFor = room.y;
            Sprite heart = PanelIcons.Heart(), apple = PanelIcons.Apple(), daisy = PanelIcons.Load("happy"), glass = PanelIcons.Load("age"), tag = PanelIcons.Load("tag");
            if (wide && thumbs)
            {
                const float w = ScreenLayout.PanelWidth;
                board = new PlaceBoard(first, new Rect(0, 1, 146, 46), new Rect(0, 56, w, 36), new Rect(0, 94, w, 18), true);
                age = new Chip(first, 152, 3, 118, "Age", glass, 17);
                life = new Meter(first, 0, 118, w, "Life", heart, PanelIcons.HeartTint);
                food = new Meter(first, 0, 164, w, "Food", apple, Color.white);
                happy = new Meter(first, 0, 210, w, "Happy", daisy, Color.white);
                // Both thumbs at the same height, as low as they reach with ease.
                float top = 260f, across = Mathf.Min(230f, room.y - top - 8f), middle = Mathf.Max(top + across / 2f, room.y - across / 2f - 26f);
                Joystick.Make(first, new Rect(0, top, w, room.y - top), new Vector2(w / 2f, middle - top), across, Steering);

                PauseButton(218, 0, 52, 46);
                card = new VisitorCard(second, 0, 58, w, 168, true);
                oink = new OinkButton(second, new Vector2(w / 2f, middle), 186f, useBlast);
            }
            else if (wide)
            {
                const float w = ScreenLayout.PanelWidth;
                var title = PanelIcons.Load("logo");
                if (title != null) PanelIcons.Place(first, title, 0, -1, w - 124, 36, Color.white);
                board = new PlaceBoard(first, new Rect(0, 46, 146, 46), new Rect(0, 104, w, 36), new Rect(0, 144, w, 18), true);
                age = new Chip(first, 152, 48, 118, "Age", glass, 17);
                life = new Meter(first, 0, 178, w, "Life", heart, PanelIcons.HeartTint);
                food = new Meter(first, 0, 230, w, "Food", apple, Color.white);
                happy = new Meter(first, 0, 282, w, "Happy", daisy, Color.white);

                friends = new Chip(second, 0, 2, 206, "Friends", PanelIcons.Sow("happy"));
                PauseButton(218, 0, 52, 46);
                card = new VisitorCard(second, 0, 58, w, 168, true);
                oink = new OinkButton(second, 0, 244, w, 78, useBlast);
                season = new Chip(second, 0, 330, 86, "Spring", seasonIcons[0]);
                fed = new Chip(second, 92, 330, 86, "Fed", apple);
                taken = new Chip(second, 184, 330, 86, "Taken", tag);
            }
            else
            {
                board = new PlaceBoard(first, new Rect(0, 1, 142, 46), new Rect(156, 0, 166, 36), new Rect(145, 36, 188, 18), true);
                age = new Chip(first, 334, 3, 124, "Age", glass, 17);
                PauseButton(468, 1, 52, 46, first);
                const float w = 166f, step = 177f;
                life = new Meter(first, 0, 62, w, "Life", heart, PanelIcons.HeartTint);
                food = new Meter(first, step, 62, w, "Food", apple, Color.white);
                happy = new Meter(first, step * 2, 62, w, "Happy", daisy, Color.white);

                card = new VisitorCard(second, 0, 0, ScreenLayout.PhoneWidth, ScreenLayout.StripHeight, false);
                // Room for the thumbs: the home bar of a phone lies along the foot of it.
                float top = ScreenLayout.StripHeight + ScreenLayout.Gap, high = room.y - top;
                float across = Mathf.Min(204f, high - 8f), middle = Mathf.Max(across / 2f + 2f, high * 0.47f);
                Joystick.Make(second, new Rect(0, top, 316, high), new Vector2(133, middle), across, Steering);
                oink = new OinkButton(second, new Vector2(418, top + middle + 4f), 168f, useBlast);
            }
        }

        void PauseButton(float x, float y, float w, float h, Transform panel = null)
        {
            var face = UiKit.Button(panel != null ? panel : second, x, y, w, h, "", UiKit.Panel, UiKit.Ink, () => openMenu()).targetGraphic.transform;
            foreach (int side in new[] { -1, 1 })
                UiKit.Box(face, w / 2f + side * 7f - 4f, (h - UiKit.ButtonLip) / 2f - 10f, 8, 20, UiKit.Ink, UiKit.Shape.Fill);
        }

        void BuildOverField()
        {
            // The task, big, beside a visitor who has just arrived.
            cue = UiKit.Word(field, 0, 0, 300, 52, "", 25, Look.Cream, tilt: 2f);
            visitorName = UiKit.Label(field, 0, 0, 220, 20, "", 14, Color.white, TextAnchor.MiddleCenter, true);
            visitorName.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            for (int i = 0; i < orbLabels.Length; i++)
                orbLabels[i] = UiKit.Label(field, 0, 0, 30, 20, (i + 1).ToString(), 14, UiKit.Ink, TextAnchor.MiddleCenter, true);

            freedBox = UiKit.Box(field, 0, 0, 320, 84, Painter.Hex("#DDF0CE"));
            freedText = UiKit.Label(freedBox.transform, 10, 4, 300, 76, "", 14, UiKit.Ink, TextAnchor.MiddleCenter, true);
            words = new PopWords(field);
            placeTitle = UiKit.Word(field, 0, 0, 420, 60, "", 50, Look.Cream);
            placeUnder = UiKit.Word(placeTitle.transform, 0, 54, 420, 28, "", 20, Look.Gold, tilt: 0f);
            // The news sits outside the field, so nothing in play is ever under it.
            messageBox = UiKit.Box(transform, 0, 0, 400, 28, UiKit.Panel, UiKit.Shape.Pill);
            message = UiKit.Label(messageBox.transform, 10, 2, 380, 24, "", 15, UiKit.Ink, TextAnchor.MiddleCenter, true);
            UiKit.Shrink(message, 10);
        }

        public void Apply(ScreenLayout layout)
        {
            var room = layout.second.size / layout.panelScale;
            if (wide == layout.portrait || thumbs != layout.thumbs || (thumbs && Mathf.Abs(room.y - builtFor) > 1f))
            {
                wide = !layout.portrait;
                thumbs = layout.thumbs;
                BuildPanels(room);
            }
            panelScale = layout.panelScale;
            Place(first, layout.first, panelScale);
            Place(second, layout.second, panelScale);
            touch.GetComponent<RectTransform>().sizeDelta = layout.size;
            touch.field = layout.field;
            touch.grain = panelScale;
            touch.mouseDead = MouseDead * layout.field.width;
            Place(field, layout.field);
            Size = layout.size;
            float side = layout.field.width;
            fieldSide = side;
            newsAt = layout.news;
            // The small card of the Getaway: up in its empty sky, clear of the road.
            freedBox.rectTransform.anchoredPosition = new Vector2((side - 320) / 2f, -(side * 0.19f));
            placeTitle.rectTransform.anchoredPosition = new Vector2((side - 420) / 2f, -(side * 0.2f));
        }

        /// <summary>How far the mouse must be dragged to steer, as a share of the field's width; the game sets it.</summary>
        public float MouseDead { get; set; } = 0.025f;

        static void Place(RectTransform node, Rect rect, float scale = 1f)
        {
            node.anchoredPosition = new Vector2(rect.x, -rect.y);
            node.sizeDelta = rect.size / scale;
            node.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>News for the line outside the field; it waits its turn behind what is there.</summary>
        public void Say(string text, float seconds) => news.Say(text, seconds);

        /// <summary>A short word on the field, where it happened.</summary>
        public void Show(Pop pop)
        {
            if (!Hush) words.Show(pop);
        }

        /// <summary>The next place's name, big over the field for a moment as she arrives; the old place's news is over.</summary>
        public void ShowPlace(string text)
        {
            news.Clear();
            int comma = text.IndexOf(", ", StringComparison.Ordinal);
            placeTitle.text = comma < 0 ? text : text.Substring(0, comma);
            placeUnder.text = comma < 0 ? "" : text.Substring(comma + 2);
            titleAge = 0f;
        }

        float fieldSide;
        Rect newsAt;

        /// <summary>The news in its place: on a phone a slim pill as wide as its words, beside the pause button when it is held sideways, on a computer a card under the quest panel.</summary>
        void RefreshNews(float dt)
        {
            if (!Hush) news.Tick(dt);
            bool on = !Hush && news.Text.Length > 0;
            messageBox.gameObject.SetActive(on);
            if (!on) return;
            message.text = news.Text;
            var room = newsAt.size / panelScale;
            float width = wide ? room.x : Mathf.Min(room.x, PreferredWidth(news.Text) + 30f);
            messageBox.rectTransform.sizeDelta = new Vector2(width, room.y);
            message.rectTransform.sizeDelta = new Vector2(width - 20f, room.y - 4f);
            messageBox.rectTransform.anchoredPosition = new Vector2(newsAt.x + (room.x - width) / 2f * panelScale, -newsAt.y);
            // It drops into place, so the corner of the eye catches it.
            float t = Quiet ? 1f : Mathf.Clamp01(news.Shown / 0.22f);
            messageBox.rectTransform.localScale = new Vector3(1f, 0.4f + 0.6f * Mathf.Sin(t * Mathf.PI * 0.5f), 1f) * panelScale;
        }

        /// <summary>How wide a line is at full size, so the pill fits it.</summary>
        float PreferredWidth(string text)
        {
            var settings = message.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            return message.cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / message.pixelsPerUnit;
        }

        void RefreshTitle(float dt)
        {
            placeTitle.enabled = placeUnder.enabled = !Hush && !Quiet && titleAge < TitleSeconds;
            if (!placeTitle.enabled) return;
            // The letters drop in one by one, what is under them follows, and all of it fades together.
            float left = Mathf.Clamp01((TitleSeconds - titleAge) / 0.6f);
            placeTitle.GetComponent<Lettering>().Since = titleAge;
            placeTitle.color = new Color(1f, 1f, 1f, left);
            placeUnder.color = new Color(1f, 1f, 1f, left * Mathf.Clamp01((titleAge - 0.5f) / 0.2f));
            titleAge += dt;
        }

        public void ShowFreed(FreedPig pig, string perk)
        {
            freedText.text = $"{pig.name} is free!\n<size=12>{pig.story}</size>"
                + (perk.Length > 0 ? $"\n<size=12><color=#2F7D32>{perk}</color></size>" : "");
            freedUntil = Time.time + 4.5f;
        }

        public void ClearPopups()
        {
            freedUntil = 0f;
            titleAge = TitleSeconds;
            news.Clear();
            words.Clear();
        }

        /// <param name="sowAt">Where the words over the sow go, in field pixels.</param>
        /// <param name="dt">Seconds since the last frame; 0 while the game is paused, so no news is missed.</param>
        public void Refresh(HerdSim sim, int captive, float fieldSize, Vector2 sowAt, float dt)
        {
            RefreshNews(dt);
            RefreshTitle(dt);
            if (Hush) words.Clear();
            else if (Quiet) words.Hide();
            else words.Tick(dt, sowAt, field.sizeDelta.x / fieldSize);
            RefreshPanels(sim, captive, dt);

            var visitor = sim.Visitor;
            bool waiting = visitor != null && !visitor.leaving;

            // The task, big, beside a visitor who has just arrived.
            float since = waiting && visitor.Arrived ? visitor.intro + (visitor.intro >= sim.QuestIntroSeconds ? visitor.duration - visitor.timer : 0f) : -1f;
            cue.enabled = !Hush && sim.Captor == null && sim.Room == null && !Quiet && since >= 0f && since < sim.QuestIntroSeconds + CueLinger;
            if (cue.enabled)
            {
                cue.text = QuestCues.Verb(visitor.quest);
                float pop = since < 0.25f ? 0.7f + 0.3f * Mathf.Sin(since / 0.25f * Mathf.PI * 0.5f) + 0.12f * Mathf.Sin(since / 0.25f * Mathf.PI) : 1f;
                float fade = Mathf.Clamp01((sim.QuestIntroSeconds + CueLinger - since) / 0.4f);
                cue.rectTransform.localScale = Vector3.one * pop;
                cue.color = new Color(1f, 1f, 1f, fade);
                // Above their bubble, or under their feet when there is no room; kept inside the field.
                var at = visitor.position - new Vector2(0, QuestViews.LabelHeight(visitor.quest.id) + 76f);
                if (at.y < 28f) at.y = visitor.position.y + 62f;
                at.x = Mathf.Clamp(at.x, 150f * fieldSize / Mathf.Max(1f, field.sizeDelta.x), fieldSize - 150f * fieldSize / Mathf.Max(1f, field.sizeDelta.x));
                PlaceOverField(cue, at, fieldSize);
            }

            // Each taken baby's stage on the way to market, under its timer.
            while (babyLabels.Count < sim.TakenBabies.Count)
            {
                var label = UiKit.Label(field, 0, 0, 70, 14, "", 10, Color.white, TextAnchor.MiddleCenter, true);
                label.gameObject.AddComponent<Outline>().effectColor = new Color(0.23f, 0.14f, 0.11f, 0.9f);
                babyLabels.Add(label);
            }
            for (int i = 0; i < babyLabels.Count; i++)
            {
                // Their faces are under the road and the green shop's room, so their words wait too.
                babyLabels[i].enabled = !Dark && sim.Getaway == null && sim.Room == null && i < sim.TakenBabies.Count;
                if (!babyLabels[i].enabled) continue;
                babyLabels[i].text = HerdSim.BabyPhase(sim.TakenBabies[i].timer, sim.BabyDuration);
                PlaceOverField(babyLabels[i], new Vector2(56 + i * 42, 80), fieldSize);
            }

            // Where the way out leads.
            if (roadLabel == null)
            {
                roadLabel = UiKit.Label(field, 0, 0, 160, 20, "", 14, Color.white, TextAnchor.MiddleCenter, true);
                roadLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0.23f, 0.14f, 0.11f, 0.95f);
            }
            roadLabel.enabled = !Hush && sim.Room == null && !Quiet && sim.RoadOpen;
            if (roadLabel.enabled)
            {
                roadLabel.text = "To the " + sim.RoadLeadsTo;
                PlaceOverField(roadLabel, RoadOutView.LabelAt(sim), fieldSize);
            }

            // The freed pigs on the field, named so they are never mistaken for her.
            while (friendLabels.Count < sim.Friends.Count)
            {
                var label = UiKit.Label(field, 0, 0, 90, 16, "", 11, Color.white, TextAnchor.MiddleCenter, true);
                label.gameObject.AddComponent<Outline>().effectColor = new Color(0.23f, 0.14f, 0.11f, 0.95f);
                friendLabels.Add(label);
            }
            for (int i = 0; i < friendLabels.Count; i++)
            {
                friendLabels[i].enabled = !Hush && sim.Room == null && sim.Getaway == null && i < sim.Friends.Count;
                if (!friendLabels[i].enabled) continue;
                friendLabels[i].text = sim.Friends[i].name;
                PlaceOverField(friendLabels[i], sim.Friends[i].position + new Vector2(0, 30), fieldSize);
            }

            freedBox.gameObject.SetActive(!Hush && Time.time < freedUntil);

            visitorName.text = waiting && sim.Room == null ? visitor.quest.label : "";
            if (waiting) PlaceOverField(visitorName, visitor.position - new Vector2(0, QuestViews.LabelHeight(visitor.quest.id)), fieldSize);
            for (int i = 0; i < orbLabels.Length; i++)
            {
                orbLabels[i].enabled = i < sim.Orbs.Count && !sim.Orbs[i].collected;
                if (orbLabels[i].enabled) PlaceOverField(orbLabels[i], sim.Orbs[i].position, fieldSize);
            }
        }

        void RefreshPanels(HerdSim sim, int captive, float dt)
        {
            board.Set(sim, dt);
            age.Set(sim.Age > 0 ? HerdSim.AgeLabel(sim.Age) : "Year 0", 0f);
            life.Set(sim.Life / sim.MaxLife, WithMaximum(sim.Life, sim.MaxLife), Level(sim.Life / sim.MaxLife, "#5CC23C"), dt, sim.Starving || sim.Life / sim.MaxLife < Meter.Low);
            food.Set(sim.Hunger / 100f, Mathf.CeilToInt(sim.Hunger).ToString(), Level(sim.Hunger / 100f, "#FF9A2E"), dt, sim.VeryHungry);
            happy.Set(sim.Happy / sim.MaxHappy, WithMaximum(sim.Happy, sim.MaxHappy), Level(sim.Happy / sim.MaxHappy, "#FFC93A"), dt);

            if (friends != null)
            {
                var chips = new[] { friends, season, fed, taken };
                var counts = Counts(sim, captive);
                for (int i = 0; i < chips.Length; i++) chips[i].Set(counts[i].number, i == 1 ? 0f : dt, counts[i].what, counts[i].icon);
            }
            RefreshCard(sim, dt);
            RefreshOink(sim, dt);
        }

        /// <summary>The herd, the season, what she has eaten and the piglets taken: chips on a computer, in the pause menu on a phone.</summary>
        public (string what, string number, Sprite icon)[] Counts(HerdSim sim, int captive)
        {
            var (count, what) = Herd(captive, sim.Progress);
            herdIcon ??= PanelIcons.Sow("happy");
            fedIcon ??= PanelIcons.Apple();
            tagIcon ??= PanelIcons.Load("tag");
            return new[]
            {
                (what, count.ToString(), herdIcon), (HerdSim.SeasonName(sim.Season), "Day " + sim.Day, seasonIcons[(int)sim.Season]),
                ("Fed", sim.Fed.ToString(), fedIcon), ("Taken", sim.BabiesTaken.ToString(), tagIcon),
            };
        }

        Sprite herdIcon, fedIcon, tagIcon;

        /// <summary>A meter's own colour, amber when it runs low and red when it is nearly empty.</summary>
        static Color Level(float share, string full) => Painter.Hex(share > 0.55f ? full : share > Meter.Low ? "#FFB52E" : "#FF4B36");

        void RefreshCard(HerdSim sim, float dt)
        {
            if (sim.Getaway != null) { RefreshChaseCard(sim.Getaway, dt); return; }
            var visitor = sim.Visitor;
            if (sim.Captor != null)
            {
                card.Set("The farmer", "Caught!", "He is taking her to the barn.", "farmer", Painter.Hex("#FFD98A"), -1f, "", false, dt);
                return;
            }
            if (sim.CrateStage != CrateStage.None && (visitor == null || visitor.leaving))
            {
                // She can't walk or eat in there, so the card is about the crate until she is out of it.
                var straw = Painter.Hex("#FFD98A");
                if (sim.CrateStage == CrateStage.Nursing)
                    card.Set("The crate", "Locked in!", "Her piglet is nursing. Soon she can break out.", "piglet", straw,
                        sim.NursingLeft / sim.FarrowSeconds, Mathf.CeilToInt(sim.NursingLeft) + "s", false, dt);
                else card.Set("The crate", "Break out!", "Press Oink to break the crate open.", "sow-oink", straw, -1f, "", false, dt);
                return;
            }
            if (visitor == null || visitor.leaving)
            {
                if (!sim.RoadOpen || roadPlace != sim.PlaceIndex) { roadFor = 0f; roadPlace = sim.PlaceIndex; }
                var now = Now(sim, roadFor < RoadNews);
                if (now.road) roadFor += dt;
                card.Set(now.who, now.what, now.how, now.picture, now.back, -1f, "", false, dt);
                return;
            }
            var quest = visitor.quest;
            bool timed = quest.action != QuestAction.Alive;
            string task = QuestCues.Verb(quest) + (HerdSim.IsGame(quest.action) && sim.QuestGameCount > 1 ? $" {visitor.count}/{sim.QuestGameCount}" : "");
            card.Set(quest.label, task, quest.hint, QuestViews.Pictures.TryGetValue(quest.id, out var drawn) ? drawn.picture : "",
                Color.Lerp(quest.cardColor, Color.white, 0.35f), timed ? visitor.timer / Mathf.Max(0.01f, visitor.duration) : -1f,
                Mathf.CeilToInt(visitor.timer) + "s", visitor.timer <= sim.QuestWarnSeconds, dt);
        }

        /// <summary>Seconds the card tells that the way on is open, before it makes room for what matters now.</summary>
        const float RoadNews = 7f;
        float roadFor;
        int roadPlace = -1;

        /// <summary>
        /// What the card says while no visitor is here: the most pressing thing first. Food, then the Town's street (a
        /// butcher who is out, the green door, a counter about to run out), then the way on.
        /// </summary>
        /// <param name="roadIsNews">The way on has opened only just now.</param>
        public static (string who, string what, string how, string picture, Color back, bool road) Now(HerdSim sim, bool roadIsNews)
        {
            Color leaf = Painter.Hex("#BFE38A"), straw = Painter.Hex("#FFD98A"), blush = Painter.Hex("#FFB3A1");
            if (sim.VeryHungry)
                return ("Her food", "Find food!", sim.Starving ? "She is losing life. Eat something now!" : "She is very hungry.", "sow-scared", blush, false);
            Shop low = null;
            foreach (var shop in sim.Shops)
                if (shop.DoorOpen) return ("The green shop", "Come in!", "The door is open for her. She is safe inside.", "green-owner", leaf, false);
            foreach (var shop in sim.Shops)
            {
                if (shop.settings.plant) continue;
                if (shop.butcher != null && shop.butcher.state != HunterState.Fleeing && shop.butcher.state != HunterState.Done)
                    return ("The butcher", sim.Hidden ? "Stay hidden!" : "Hide in a hedge!", sim.Hidden ? "He goes back in when he can't find her." : "Or Oink to send him back in.", "butcher", blush, false);
                if (shop.state == ShopState.SoldOut && shop.butcher == null) low = shop;
                else if (shop.state == ShopState.Open && shop.parcels == 1 && low == null) low = shop;
            }
            var listener = sim.BlastCooldown <= 0f ? sim.Listener : null;
            if (listener != null)
                return (listener.shop.settings.name, "Oink at them!", "They may change their mind and buy plants.", "shopper-" + (listener.look % 4 + 1), leaf, false);
            if (low != null)
                return (low.settings.name, low.state == ShopState.SoldOut ? "Sold out!" : "1 parcel left!",
                    low.state == ShopState.SoldOut ? "Its butcher is coming out to look for a pig." : "When it is sold, the butcher comes out.", "town-shop-" + low.settings.key, straw, false);
            int waiting = sim.StillWaitingHere;
            if (sim.RoadOpen && (roadIsNews || waiting == 0))
                return ("The way out", sim.Place.getaway ? "The truck is here!" : "The road is open!",
                    waiting > 0 ? $"Leave for the {sim.RoadLeadsTo}, or stay and help more friends." : $"Everyone here is free. On to the {sim.RoadLeadsTo}!",
                    sim.Place.getaway ? "farm-truck" : "sow-happy", leaf, true);
            if (sim.BarnOpen) return ("The barn", "The door is open!", "The pigs in there need help.", "farm-barn-open", straw, false);
            return ("No visitor yet", "All quiet", sim.Shops.Count > 0 ? "Watch the dots over the shops: each is a parcel still to sell."
                : sim.RoadOpen ? (waiting == 1 ? "1 friend here still waits for help." : $"{waiting} friends here still wait for help.")
                : "Eat, and stay safe. Someone may come to see you.", "sow-calm", leaf, false);
        }

        /// <summary>On the road the card is about the chase: the filmmaker's shot, or the farmer behind.</summary>
        void RefreshChaseCard(Getaway chase, float dt)
        {
            var filmer = chase.Filmer;
            if (filmer != null && !chase.FilmerDone)
                card.Set(filmer.label, $"{QuestCues.Verb(filmer)} {chase.Filmed}/{chase.FilmBales}",
                    chase.Filming ? "The camera is on. Push the hay off now!" : $"The filmmaker is on the way. Keep {chase.FilmBales} bales for the camera!",
                    QuestViews.Pictures[filmer.id].picture, Color.Lerp(filmer.cardColor, Color.white, 0.35f),
                    chase.Filming ? chase.FilmLeft : -1f, chase.FilmSecondsLeft + "s", chase.FilmSecondsLeft <= 5, dt);
            else
                card.Set("The farmer", chase.Bales > 0 ? "Shake him off!" : "Hold on tight!",
                    chase.Bales > 0 ? "Push the hay off when he comes close." : "The hay is all gone, but it isn't far now.",
                    "farmer", Painter.Hex("#FFD98A"), -1f, "", false, dt);
        }

        /// <summary>On the road the Oink pushes hay off the truck, so the button shows that, with its own quick recharge.</summary>
        void RefreshPush(Getaway chase, float dt)
        {
            baleIcon ??= PanelIcons.Portrait("getaway-bale");
            string left = chase.Bales == 0 ? "No hay left" : chase.Bales == 1 ? "1 bale left" : $"{chase.Bales} bales left";
            oink.Set("Push!", left, chase.Bales == 0 ? 0f : chase.Charge, chase.Filming ? UiKit.Golden : UiKit.Go, chase.CanPush, dt, baleIcon);
            UiKit.Feel(oink.button).Swell = chase.CanPush && (chase.Filming || chase.Danger) ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 1f;
        }

        Sprite baleIcon;

        static readonly Color SuperGold = Painter.Hex("#FFC21F");

        void RefreshOink(HerdSim sim, float dt)
        {
            if (sim.Getaway != null) { RefreshPush(sim.Getaway, dt); return; }
            bool ready = sim.BlastCooldown <= 0f;
            string says = "Oink!", below = !ready ? $"{sim.BlastCooldown:0.0}s" : !thumbs ? "Space" : "Ready!";
            float charge = 1f - sim.BlastCooldown / sim.BlastRecharge;
            var shade = UiKit.Go;
            if (sim.CrateStage == CrateStage.Nursing)
            {
                // The Oink Blast is locked until the piglet is weaned.
                (says, below, charge, shade, ready) = ("Locked", $"{Mathf.CeilToInt(sim.NursingLeft)}s", 1f - sim.NursingLeft / sim.FarrowSeconds, Painter.Hex("#E9B872"), false);
            }
            else if (sim.IsSuper)
            {
                // The super Oink: gold, and it empties as its time runs out.
                (says, below, charge, shade) = ("Super Oink!", $"{Mathf.CeilToInt(sim.SuperLeft)}s", sim.SuperLeft / sim.SuperSeconds, SuperGold);
            }
            else if (ready && sim.CrateStage == CrateStage.Weaned) below = "Break out!";
            if (sim.Room != null) (below, ready) = ("Safe inside", false);
            // The ring game: her Oinks need no recharge, and the button lights up with the ring.
            bool golden = sim.CueAsks && sim.CueGold;
            if (sim.CueAsks) (says, below, charge, shade, ready) = ("Oink!", golden ? "Now!" : "Wait for gold", golden ? 1f : sim.CueClosed, golden ? UiKit.Golden : Painter.Hex("#FFC98A"), true);
            oink.Set(says, below, charge, shade, ready, dt);
            // An Oink task and she is close enough: the button calls for a press.
            var visitor = sim.Visitor;
            bool callOink = visitor != null && !visitor.leaving && visitor.quest.action == QuestAction.Blast && sim.InReach && ready || ready && sim.Listener != null;
            UiKit.Feel(oink.button).Swell = golden ? 1.1f : callOink ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 1f;
        }

        /// <summary>The count of the herd: friends at first, and the pigs in captivity once she has seen the Shed.</summary>
        public static (int count, string what) Herd(int captive, Progress progress) =>
            captive <= 0 ? (progress.freedPigs.Count, "All free!")
            : progress.KnowsShed ? (captive, "In captivity")
            : (progress.freedPigs.Count, "Friends");

        static string WithMaximum(float value, float max) =>
            max < 100f ? $"{Mathf.RoundToInt(value)}/{Mathf.RoundToInt(max)}" : Mathf.RoundToInt(value).ToString();

        /// <summary>A point on the field (px, y down) in the field area's own units.</summary>
        public Vector2 FieldToUi(Vector2 position, float fieldSize) => position * (field.sizeDelta.x / fieldSize);

        void PlaceOverField(Text label, Vector2 position, float fieldSize)
        {
            var rect = label.rectTransform;
            var at = position * (field.sizeDelta.x / fieldSize);
            rect.anchoredPosition = new Vector2(at.x - rect.sizeDelta.x / 2f, -(at.y - rect.sizeDelta.y / 2f));
        }
    }
}
