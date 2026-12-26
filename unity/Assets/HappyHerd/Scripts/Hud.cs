using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>The bars, quest card, buttons, messages and field labels from index.html.</summary>
    public class Hud : MonoBehaviour
    {
        RectTransform first, second, field, card;
        Text age, lifeValue, happyValue, farm, lives, cardName, cardHint, cardTime, blastHint;
        Text fed, days, mood, taken, message, placeTitle, placeUnder, freedText, visitorName;
        Image ageBar, lifeBar, hungerBar, happyBar, blastBar, cardStripe, messageBox, freedBox;
        Button blast;
        Text seasonLabel;
        readonly List<Text> babyLabels = new();
        readonly List<Text> friendLabels = new();
        Text roadLabel;
        readonly Text[] orbLabels = new Text[3];
        float freedUntil, titleAge = TitleSeconds;
        readonly NewsQueue news = new NewsQueue();
        PopWords words;
        bool wide;
        const float TitleSeconds = 2.6f;
        Text place;
        Text cue;
        int lastCaptive = -1;
        float captivePunch;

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
            field = UiKit.Node("Field Area", transform, 0, 0, 480, 480);
            BuildNeeds();
            BuildQuest(useBlast, openMenu);
            BuildOverField();
        }

        void BuildNeeds()
        {
            const float w = ScreenLayout.PanelWidth;
            first = UiKit.Node("Needs", transform, 0, 0, w, ScreenLayout.NeedsHeight);
            // The drawn logo; without it, the title in words.
            var logo = PanelIcons.Load("logo");
            if (logo != null) PanelIcons.Place(first, logo, 0, -1, w - 124, 36, Color.white);
            else UiKit.Label(first, 0, 0, w, 32, "<color=#C2410C>Happy</color>Herd", 26, UiKit.Ink, bold: true);
            UiKit.Box(first, 0, 36, w, 160, UiKit.Panel);

            ageBar = NeedRow(41, "Age", "#2BA77A", out age, PanelIcons.Load("age"));
            place = UiKit.Label(first, 14, 76, w - 28, 16, "", 11, UiKit.Dim, bold: true);   // where she is on the road
            lifeBar = NeedRow(93, "Life", "#3F9B4B", out lifeValue, PanelIcons.Heart(), PanelIcons.HeartTint);
            hungerBar = NeedRow(127, "Hunger", "#F08A24", out _, PanelIcons.Apple());
            happyBar = NeedRow(161, "Happy", "#F2B632", out happyValue, PanelIcons.Load("happy"));
        }

        /// <summary>A name and value above a bar, with its icon before the name when there is one.</summary>
        Image NeedRow(float y, string name, string color, out Text value, Sprite icon = null, Color? tint = null)
        {
            const float w = ScreenLayout.PanelWidth;
            if (icon != null) PanelIcons.Place(first, icon, 12, y, 18, tint ?? Color.white);
            UiKit.Label(first, icon != null ? 34 : 14, y, 100, 18, name, 13, UiKit.Ink, bold: true);
            value = UiKit.Label(first, w - 114, y, 100, 18, "", 13, UiKit.Ink, TextAnchor.MiddleRight, true);
            return UiKit.Bar(first, 12, y + 20, w - 24, 14, Painter.Hex(color));
        }

        void BuildQuest(Action useBlast, Action openMenu)
        {
            const float w = ScreenLayout.PanelWidth;
            second = UiKit.Node("Quest", transform, 0, 0, w, ScreenLayout.PanelHeight);
            farm = UiKit.Label(second, 0, 0, w, 20, "", 14, UiKit.Accent, bold: true);
            lives = UiKit.Label(second, 0, 0, w, 20, "", 13, UiKit.Dim, TextAnchor.MiddleRight);

            card = UiKit.Node("Card", second, 0, 24, w, 96);
            UiKit.Box(card, 0, 0, w, 96, UiKit.Panel);
            cardStripe = UiKit.Box(card, 14, 5, w - 28, 5, UiKit.Accent, UiKit.Shape.Fill);
            cardName = UiKit.Label(card, 12, 13, 200, 20, "", 13, UiKit.Ink, bold: true);
            cardTime = UiKit.Label(card, 198, 13, 60, 20, "", 13, UiKit.Accent, TextAnchor.MiddleRight, true);
            cardHint = UiKit.Label(card, 12, 34, w - 24, 58, "", 14, UiKit.Ink, TextAnchor.UpperLeft);

            UiKit.Box(second, 0, 126, w, 48, UiKit.Panel);
            blastHint = UiKit.Label(second, 12, 131, 140, 20, "", 11, UiKit.Dim, bold: true);
            blastBar = UiKit.Bar(second, 12, 153, 138, 14, Painter.Hex("#8B5CF6"));
            blast = UiKit.Button(second, 156, 132, 66, 36, "Oink!", UiKit.Go, UiKit.OnAccent, useBlast, 16);
            UiKit.Button(second, 226, 132, 36, 36, "II", UiKit.Panel, UiKit.Ink, openMenu, 14);

            fed = Stat(0, "Fed", PanelIcons.Apple());
            for (int i = 0; i < seasonIcons.Length; i++) seasonIcons[i] = PanelIcons.Load(PanelIcons.Seasons[i]);
            days = Stat(1, "Spring", seasonIcons[0]);
            seasonLabel = statLabel;
            seasonIcon = statIcon;
            mood = Stat(2, "Mood", PanelIcons.Load("happy"));
            taken = Stat(3, "Taken", PanelIcons.Load("tag"));
        }

        static readonly Color[] SeasonColours =
        {
            Painter.Hex("#D9608F"), Painter.Hex("#C98A00"), Painter.Hex("#C2410C"), Painter.Hex("#3B7DB8"),
        };

        Text statLabel;
        Image statIcon, seasonIcon;
        readonly Sprite[] seasonIcons = new Sprite[4];

        /// <summary>A tile with a number over its name; its icon sits before the number when there is one.</summary>
        Text Stat(int column, string name, Sprite icon = null)
        {
            float width = (ScreenLayout.PanelWidth - 18) / 4f, x = column * (width + 6);
            UiKit.Box(second, x, 182, width, 50, UiKit.Panel);
            statLabel = UiKit.Label(second, x, 212, width, 16, name, 12, UiKit.Dim, TextAnchor.MiddleCenter, true);
            statIcon = icon != null ? PanelIcons.Place(second, icon, x + 5, 189, 20, Color.white) : null;
            float shift = icon != null ? 18 : 0;
            return UiKit.Label(second, x + shift, 186, width - shift, 26, "0", 20, UiKit.Accent, TextAnchor.MiddleCenter, true);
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
            message.resizeTextForBestFit = true;
            message.resizeTextMinSize = 10;
            message.resizeTextMaxSize = 15;
            message.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public void Apply(ScreenLayout layout)
        {
            Place(first, layout.first);
            Place(second, layout.second);
            Place(field, layout.field);
            Size = layout.size;
            float side = layout.field.width;
            fieldSide = side;
            newsAt = layout.news;
            wide = !layout.portrait;
            // The small card of the Getaway: up in its empty sky, clear of the road.
            freedBox.rectTransform.anchoredPosition = new Vector2((side - 320) / 2f, -(side * 0.19f));
            placeTitle.rectTransform.anchoredPosition = new Vector2((side - 420) / 2f, -(side * 0.2f));
        }

        static void Place(RectTransform node, Rect rect)
        {
            node.anchoredPosition = new Vector2(rect.x, -rect.y);
            node.sizeDelta = rect.size;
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

        /// <summary>The news in its place: on a phone a slim pill as wide as its words, on a wide screen a card under the quest panel.</summary>
        void RefreshNews(float dt)
        {
            if (!Hush) news.Tick(dt);
            bool on = !Hush && news.Text.Length > 0;
            messageBox.gameObject.SetActive(on);
            if (!on) return;
            message.text = news.Text;
            float width = wide ? newsAt.width : Mathf.Min(newsAt.width, PreferredWidth(news.Text) + 30f);
            messageBox.rectTransform.sizeDelta = new Vector2(width, newsAt.height);
            message.rectTransform.sizeDelta = new Vector2(width - 20f, newsAt.height - 4f);
            messageBox.rectTransform.anchoredPosition = new Vector2(newsAt.x + (newsAt.width - width) / 2f, -newsAt.y);
            // It drops into place, so the corner of the eye catches it.
            float t = Quiet ? 1f : Mathf.Clamp01(news.Shown / 0.22f);
            messageBox.rectTransform.localScale = new Vector3(1f, 0.4f + 0.6f * Mathf.Sin(t * Mathf.PI * 0.5f), 1f);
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
            age.text = sim.Age > 0 ? HerdSim.AgeLabel(sim.Age) : "Year 0";
            place.text = sim.WhereLine;
            UiKit.SetBar(ageBar, sim.Age / 20f);
            UiKit.SetBar(lifeBar, sim.Life / sim.MaxLife);
            UiKit.SetBar(hungerBar, sim.Hunger / 100f);
            UiKit.SetBar(happyBar, sim.Happy / sim.MaxHappy);
            lifeValue.text = WithMaximum(sim.Life, sim.MaxLife);
            happyValue.text = WithMaximum(sim.Happy, sim.MaxHappy);
            hungerBar.color = Painter.Hex(sim.Hunger > 55 ? "#F08A24" : sim.Hunger > 25 ? "#E5A01F" : "#D33A2C");
            float life = sim.Life / sim.MaxLife;
            lifeBar.color = Painter.Hex(life > 0.6f ? "#3F9B4B" : life > 0.3f ? "#E5A01F" : "#D33A2C");

            // Until she has seen the Shed the count is of friends, not of captives.
            bool knows = sim.Progress.KnowsShed;
            farm.text = FarmLine(captive, sim.Progress);
            // One fewer in captivity (or one more friend, or the first sight of the Shed): the count bumps.
            int now = knows ? captive : 1000 + captive;
            if (lastCaptive >= 0 && now != lastCaptive) captivePunch = 1f;
            lastCaptive = now;
            captivePunch = Mathf.Max(0f, captivePunch - Time.deltaTime * 1.6f);
            farm.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(captivePunch * Mathf.PI));
            farm.color = Color.Lerp(UiKit.Accent, Painter.Hex("#2F9E44"), captivePunch);
            lives.text = $"Lives lived: {sim.Progress.livesLived}";

            var visitor = sim.Visitor;
            bool waiting = visitor != null && !visitor.leaving;
            cardStripe.color = waiting ? visitor.quest.cardColor : UiKit.Dim;
            cardName.text = waiting ? visitor.quest.label.ToUpperInvariant() : "NO VISITOR YET";
            cardHint.text = waiting ? $"<b>{QuestCues.Verb(visitor.quest)}{(HerdSim.IsGame(visitor.quest.action) ? $" ({visitor.count}/{sim.QuestGameCount})" : "")}</b>\n<size=12>{visitor.quest.hint}</size>"
                : sim.RoadOpen ? $"{(sim.Place.getaway ? "The truck is waiting." : "The road is open.")} Leave for the {sim.RoadLeadsTo}, or stay and help more pigs."
                : sim.BarnOpen ? "The barn door is open. The pigs in there need help."
                : "Stay fed and stay safe. Someone may come to see you.";
            cardTime.text = waiting && visitor.quest.action != QuestAction.Alive ? Mathf.CeilToInt(visitor.timer) + "s" : "";
            cardTime.color = waiting && visitor.timer <= sim.QuestWarnSeconds ? Painter.Hex("#DC2626") : UiKit.Accent;

            // The task, big, beside a visitor who has just arrived.
            float since = waiting && visitor.Arrived ? visitor.intro + (visitor.intro >= sim.QuestIntroSeconds ? visitor.duration - visitor.timer : 0f) : -1f;
            cue.enabled = !Hush && sim.Room == null && !Quiet && since >= 0f && since < sim.QuestIntroSeconds + CueLinger;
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

            bool ready = sim.BlastCooldown <= 0f;
            if (sim.CrateStage == CrateStage.Nursing)
            {
                // The Oink Blast is locked until the piglet is weaned.
                UiKit.SetBar(blastBar, 1f - sim.NursingLeft / sim.FarrowSeconds);
                blastBar.color = Painter.Hex("#E5A01F");
                blastHint.text = $"OINK LOCKED {Mathf.CeilToInt(sim.NursingLeft)}s";
                blastHint.color = UiKit.Dim;
                blast.interactable = false;
            }
            else if (sim.IsSuper)
            {
                // The super Oink: gold, and the bar shows how long it has left.
                blastBar.color = Painter.Hex("#F5B301");
                UiKit.SetBar(blastBar, sim.SuperLeft / sim.SuperSeconds);
                blastHint.text = $"SUPER OINK {Mathf.CeilToInt(sim.SuperLeft)}s (SPACE)";
                blastHint.color = UiKit.Accent;
                blast.interactable = sim.BlastCooldown <= 0f;
            }
            else
            {
                blastBar.color = Painter.Hex("#8B5CF6");
                UiKit.SetBar(blastBar, 1f - sim.BlastCooldown / sim.BlastRecharge);
                blastHint.text = !ready ? $"RECHARGING {sim.BlastCooldown:0.0}s"
                    : sim.CrateStage == CrateStage.Weaned ? "OINK TO BREAK OUT!" : "OINK BLAST (SPACE)";
                blastHint.color = ready ? UiKit.Accent : UiKit.Dim;
                blast.interactable = ready;
            }
            if (sim.Room != null)
            {
                blastHint.text = "SAFE INSIDE";
                blast.interactable = false;
            }
            // The ring game: her Oinks need no recharge, and the button lights up with the ring.
            if (sim.CueAsks)
            {
                blastHint.text = "OINK ON GOLD!";
                blastHint.color = UiKit.Accent;
                UiKit.SetBar(blastBar, sim.CueClosed);
                blastBar.color = Painter.Hex(sim.CueGold ? "#F5B301" : "#B9A7E8");
                blast.interactable = true;
            }
            // An Oink task and she is close enough: the Oink button calls for a press.
            bool callOink = waiting && visitor.quest.action == QuestAction.Blast && sim.InReach && blast.interactable;
            bool golden = sim.CueAsks && sim.CueGold;
            UiKit.Feel(blast).Swell = golden ? 1.12f : callOink ? 1f + 0.09f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 1f;
            // The ring is gold: so is the button.
            blast.targetGraphic.color = golden ? UiKit.Golden : UiKit.Go;

            // Each taken baby's stage on the way to market, under its timer.
            while (babyLabels.Count < sim.TakenBabies.Count)
            {
                var label = UiKit.Label(field, 0, 0, 70, 14, "", 10, Color.white, TextAnchor.MiddleCenter, true);
                label.gameObject.AddComponent<Outline>().effectColor = new Color(0.23f, 0.14f, 0.11f, 0.9f);
                babyLabels.Add(label);
            }
            for (int i = 0; i < babyLabels.Count; i++)
            {
                babyLabels[i].enabled = i < sim.TakenBabies.Count;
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

            fed.text = sim.Fed.ToString();
            days.text = sim.Day.ToString();
            seasonLabel.text = HerdSim.SeasonName(sim.Season);
            seasonLabel.color = SeasonColours[(int)sim.Season];
            if (seasonIcon != null && seasonIcons[(int)sim.Season] != null) seasonIcon.sprite = seasonIcons[(int)sim.Season];
            mood.text = Mathf.RoundToInt(sim.Happy).ToString();
            taken.text = sim.BabiesTaken.ToString();

            freedBox.gameObject.SetActive(!Hush && Time.time < freedUntil);

            visitorName.text = waiting ? visitor.quest.label : "";
            if (waiting) PlaceOverField(visitorName, visitor.position - new Vector2(0, QuestViews.LabelHeight(visitor.quest.id)), fieldSize);
            for (int i = 0; i < orbLabels.Length; i++)
            {
                orbLabels[i].enabled = i < sim.Orbs.Count && !sim.Orbs[i].collected;
                if (orbLabels[i].enabled) PlaceOverField(orbLabels[i], sim.Orbs[i].position, fieldSize);
            }
        }

        /// <summary>The count above the visitor card: friends at first, and the pigs in captivity once she has seen the Shed.</summary>
        public static string FarmLine(int captive, Progress progress) =>
            captive <= 0 ? "The farm is a sanctuary!"
            : progress.KnowsShed ? $"{captive} in captivity"
            : $"Friends: {progress.freedPigs.Count}";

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
