using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>The Life Ended, journal and true ending screens (the menus are in MenuScreens.cs).</summary>
    public partial class Screens : MonoBehaviour
    {
        static readonly string[] JournalLines =
        {
            "The herd is just beginning…", "Every life helps another…", "Every life helps another…",
            "The tide is turning…", "The tide is turning…", "The tide is turning…",
            "Half the farm senses something new…", "Half the farm senses something new…",
            "So close to change…", "So close to change…", "So close to change…", "So close to change…",
            "The world is watching…", "The world is watching…", "The world is watching…",
            "One final push…", "One final push…", "One final push…",
            "One final life may free them all…", "One final life may free them all…",
            "All 20 pigs are free — the story must be told.",
        };

        enum Screen_ { None, LifeEnded, Journal, TrueEnd, Title, Menu, Road }

        Action reincarnate, newJourney;
        CanvasGroup group;
        RectTransform page;
        Screen_ current;
        bool portrait, thumbs;
        Vector2 size;
        Rect field;
        // What the current screen shows, so it can be rebuilt if the window changes shape.
        Action<RectTransform> content;

        public bool Open => current != Screen_.None;

        public void Init(Action onReincarnate, Action onNewJourney)
        {
            reincarnate = onReincarnate;
            newJourney = onNewJourney;
        }

        public void Apply(ScreenLayout layout)
        {
            bool changed = portrait != layout.portrait || thumbs != layout.thumbs || (size - layout.size).sqrMagnitude > 1f;
            portrait = layout.portrait;
            thumbs = layout.thumbs;
            size = layout.size;
            field = layout.field;
            if (changed && Open) Build();
        }

        public void Hide()
        {
            current = Screen_.None;
            content = null;
            back = null;
            if (group != null) Remove(group.gameObject);
            group = null;
        }

        /// <summary>Unity only allows removing at once outside a running game (in the tests).</summary>
        static void Remove(GameObject old)
        {
            if (Application.isPlaying) Destroy(old);
            else DestroyImmediate(old);
        }

        void Update()
        {
            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime / (InMenu ? 0.15f : 0.6f));
        }

        void Show(Screen_ screen, Action<RectTransform> build, Action goBack = null)
        {
            // From one pause page to the next the shade stays as it is, without a flash of the bright game.
            bool shaded = group != null && current == Screen_.Menu && overGame && screen == Screen_.Menu;
            Hide();
            current = screen;
            back = goBack;
            content = build;
            Build();
            // Its buttons pop up one after another.
            if (Application.isPlaying)
            {
                float wait = 0.05f;
                foreach (var button in group.GetComponentsInChildren<ButtonFeel>()) { button.PopIn(wait); wait += 0.04f; }
            }
            group.alpha = screen == Screen_.Title || shaded ? 1f : 0f;   // the title is there at once: no glimpse of the game first
        }

        void Build()
        {
            float alpha = 0f;
            if (group != null)
            {
                alpha = group.alpha;
                Remove(group.gameObject);
            }
            bool dusk = current == Screen_.Menu && overGame;
            var shade = dusk ? PauseShade : Painter.Hex(current == Screen_.LifeEnded ? "#F3D9CF"
                : current == Screen_.TrueEnd ? "#DDF0CE"
                : "#F4E6CC");
            var back = UiKit.Box(transform, 0, 0, size.x, size.y, shade, UiKit.Shape.Plain);
            back.raycastTarget = true;
            group = back.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;

            if (current == Screen_.Title) MeadowBehind(back.transform, size);
            var area = current == Screen_.Journal ? new Vector2(portrait ? 520 : 1000, portrait ? 920 : 540) : current == Screen_.Road ? (size.x > 0f ? size : new Vector2(540, 960)) : new Vector2(500, 500);
            var corner = current == Screen_.Road ? Vector2.zero : (size - area) / 2f;
            // The pause buttons stand at one side of the field, so she and the middle stay in sight.
            if (dusk && bare && field.width > 0f)
                corner = field.center - area / 2f + new Vector2(centred ? 0f : (besideLeft ? -1f : 1f) * (field.width / 2f - PauseWidth / 2f - 14f), 0f);
            page = UiKit.Node("Page", back.transform, corner.x, corner.y, area.x, area.y);
            // The buttons of the pause menu float over the game; pages to read get a card under them.
            if (dusk && !bare) UiKit.Box(page, -8, -14, area.x + 16, area.y + 28, UiKit.Paper);
            content(page);
        }

        static void Title(RectTransform page, float y, string text, int size, Look look) =>
            UiKit.Word(page, 0, y, page.sizeDelta.x, size + 16, text, size + 8, look);

        static void Body(RectTransform page, float y, float height, string text, int size, Color color) =>
            UiKit.Label(page, 40, y, page.sizeDelta.x - 80, height, text, size, color, TextAnchor.MiddleCenter);

        static void Numbers(RectTransform page, float y, params (string value, string name)[] stats)
        {
            float x = (page.sizeDelta.x - stats.Length * 100) / 2f;
            foreach (var (value, name) in stats)
            {
                UiKit.Label(page, x, y, 100, 36, value, 30, UiKit.Accent, TextAnchor.MiddleCenter, true);
                UiKit.Label(page, x, y + 36, 100, 18, name, 11, UiKit.Dim, TextAnchor.MiddleCenter, true);
                x += 100;
            }
        }

        public void ShowLifeEnded(HerdSim sim, GameConfig config, IReadOnlyList<Quest> quests, Action openJournal) => Show(Screen_.LifeEnded, page =>
        {
            // Her crate, empty. No halo and no peaceful place: she is simply gone.
            var crate = Resources.Load<Texture2D>("Characters/crate-empty");
            float top = 40;
            if (crate != null)
            {
                var picture = UiKit.Node("Empty Crate", page, 160, 0, 180, 120).gameObject.AddComponent<Image>();
                picture.sprite = Sprite.Create(crate, new Rect(0, 0, crate.width, crate.height), new Vector2(0.5f, 0.5f));
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                picture.color = new Color(0.82f, 0.84f, 0.88f);   // drained of warmth
                top = 122;
            }
            Title(page, top, "Life Ended", 38, Look.Sorrow);
            Body(page, top + 54, 26, Journey.HowFar(config, sim.PlaceIndex, sim.PigsToGo), 15, UiKit.Ink);
            Road(page, top + 100, config, quests, sim.Progress, sim.PlaceIndex);
            Body(page, top + 160, 22, Journey.StillWaiting(config, quests, sim.Progress, sim.PlaceIndex), 14, UiKit.Dim);
            Numbers(page, top + 192, (sim.Age.ToString("0.0", CultureInfo.InvariantCulture), "YEARS"),
                (sim.Fed.ToString(), "FED"), (sim.Day.ToString(), "DAYS"));
            LiveAgain(page, top + 248);
            UiKit.Button(page, 170, top + 334, 160, 38, "The Herd", UiKit.Panel, UiKit.Ink, openJournal, 16);
        });

        /// <summary>The road: as golden as the friends she has made have opened it, and where this life ended.</summary>
        static void Road(RectTransform page, float y, GameConfig config, IReadOnlyList<Quest> quests, Progress progress, int endedIn)
        {
            const float left = 40f, width = 420f;
            var stops = new List<int>();
            for (int p = config.PlaceIndexAt(0f); p < config.PlaceCount; p = config.NextOnRoad(p)) stops.Add(p);
            if (config.Place(endedIn).captive) endedIn = stops[0];

            float each = width / stops.Count, open = 0f;
            foreach (int p in stops)
            {
                int toGo = Gate.ToGo(config, quests, progress, p), needed = Mathf.Max(1, Gate.Needed(config, quests, p));
                open += 1f - toGo / (float)needed;
                if (toGo > 0) break;   // the road goes no further yet
            }
            UiKit.SetBar(UiKit.Bar(page, left, y, width, 16, Painter.Hex("#F7B733")), open / stops.Count);
            for (int i = 0; i < stops.Count; i++)
            {
                bool been = open >= i, here = stops[i] == endedIn;
                if (i > 0) UiKit.Box(page, left + each * i - 1, y - 2, 3, 20, UiKit.Dim, UiKit.Shape.Plain);
                if (here) UiKit.Box(page, left + each * (i + 0.5f) - 9, y - 1, 18, 18, Painter.Hex("#E0456B"));   // where she stopped
                UiKit.Label(page, left + each * i, y + 22, each, 18, config.Place(stops[i]).name, 13, been ? UiKit.Ink : UiKit.Dim, TextAnchor.MiddleCenter, been);
            }
            UiKit.Label(page, left + width - 32, y + 23, 80, 16, Journey.End, 12, open >= stops.Count ? UiKit.Ink : UiKit.Dim, TextAnchor.MiddleCenter, true);
        }

        /// <summary>The drawn Sanctuary meadow across the whole window, behind the title: where the road leads.</summary>
        static void MeadowBehind(Transform parent, Vector2 window)
        {
            var texture = Resources.Load<Texture2D>("Places/sanctuary-meadow");
            if (texture == null) return;
            float scale = Mathf.Max(window.x / texture.width, window.y / texture.height);
            float w = texture.width * scale, h = texture.height * scale;
            Picture(parent, "Meadow", SanctuaryArt.Backdrop(), (window.x - w) / 2f, (window.y - h) / 2f, w, h);
        }

        static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = UiKit.Node(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <param name="home">To the Sanctuary, where all 20 live now.</param>
        public void ShowTrueEnd(Action home) => Show(Screen_.TrueEnd, page =>
        {
            var green = Painter.Hex("#2F7D32");
            Title(page, 30, "All 20 Pigs Free", 38, Look.Gold);
            Body(page, 100, 70, "Because one pig lived its full life — again, and again — humanity finally listened.", 18, UiKit.Ink);
            Body(page, 180, 50, "This is a story that could be true.\nIt isn't yet.", 15, UiKit.Dim);
            Body(page, 250, 24, "<b>Real sanctuaries that make it possible:</b>", 14, green);
            Body(page, 280, 50, "Farm Sanctuary · The Gentle Barn\nEdgar's Mission · Pigs Peace Sanctuary", 13, UiKit.Dim);
            UiKit.Button(page, 110, 350, 280, 54, "See them all at home", UiKit.Go, UiKit.OnAccent, home, 21);
            UiKit.Button(page, 150, 420, 200, 42, "Begin Again", UiKit.Panel, UiKit.Ink, newJourney, 16);
        });

        /// <param name="leave">From a menu: a Back button that goes here, in place of Reincarnate and New Journey.</param>
        public void ShowJournal(Progress progress, IReadOnlyList<Quest> quests, Action leave = null)
        {
            bool confirming = false;
            Show(Screen_.Journal, page =>
            {
                float width = page.sizeDelta.x;
                int freed = progress.freedPigs.Count;
                Title(page, 0, "The Herd", 30, Look.Gold);
                Body(page, 46, 22, JournalLines[Mathf.Min(freed, 20)], 13, UiKit.Dim);

                float statWidth = (width - 16) / 3f;
                var stats = new[] { (progress.livesLived, "LIVES"), (freed, "FREED"), (Mathf.Max(0, quests.Count - freed), "WAITING") };
                for (int i = 0; i < stats.Length; i++)
                {
                    float x = i * (statWidth + 8);
                    UiKit.Box(page, x, 74, statWidth, 48, UiKit.Panel);
                    UiKit.Label(page, x, 76, statWidth, 28, stats[i].Item1.ToString(), 20, UiKit.Accent, TextAnchor.MiddleCenter, true);
                    UiKit.Label(page, x, 102, statWidth, 16, stats[i].Item2, 10, UiKit.Dim, TextAnchor.MiddleCenter, true);
                }

                int columns = portrait ? 2 : 4, rows = Mathf.CeilToInt(quests.Count / (float)columns);
                float cardWidth = (width - (columns - 1) * 8) / columns, cardHeight = portrait ? 66 : 68;
                for (int i = 0; i < quests.Count; i++)
                {
                    var quest = quests[i];
                    var pig = progress.freedPigs.Find(p => p.name == quest.pigName);
                    float x = i % columns * (cardWidth + 8), y = 132 + i / columns * (cardHeight + 6);
                    UiKit.Box(page, x, y, cardWidth, cardHeight, UiKit.Panel);
                    UiKit.Box(page, x + 5, y + 8, 4, cardHeight - 16,
                        Painter.Hex(pig != null ? "#3F9B4B" : "#C9B8A6"), UiKit.Shape.Fill);
                    UiKit.Label(page, x + 12, y + 4, cardWidth - 16, 18, quest.pigName, 13,
                        pig != null ? Painter.Hex("#2F7D32") : UiKit.Ink, bold: true);
                    // Her breed beside her name; while she waits, a line about her kind.
                    if (!string.IsNullOrEmpty(quest.breed))
                        UiKit.Label(page, x + 12, y + 5, cardWidth - 18, 16, quest.breed, 9, UiKit.Dim, TextAnchor.MiddleRight);
                    UiKit.Label(page, x + 12, y + 22, cardWidth - 18, 30,
                        pig != null ? pig.story : string.IsNullOrEmpty(quest.breedNote) ? "Still waiting…" : quest.breedNote, 10,
                        UiKit.Dim, TextAnchor.UpperLeft);
                    if (pig != null)
                    {
                        UiKit.Label(page, x + 12, y + cardHeight - 16, cardWidth - 100, 14,
                            quest.perk == PerkKind.None ? "" : PerkTotals.Describe(quest), 9, Painter.Hex("#2F7D32"), bold: true);
                        UiKit.Label(page, x + cardWidth - 92, y + cardHeight - 16, 82, 14,
                            $"Life {pig.life} · age {pig.age.ToString("0.0", CultureInfo.InvariantCulture)}", 9,
                            UiKit.Dim, TextAnchor.MiddleRight);
                    }
                }

                float buttons = 132 + rows * (cardHeight + 6) + 8;
                UiKit.Label(page, 0, buttons + 48, width, 30,
                    SoundCredit, 10, UiKit.Dim, TextAnchor.UpperCenter);
                if (leave != null)
                {
                    UiKit.Button(page, width / 2f - 90, buttons, 180, 40, "Back", UiKit.Go, UiKit.OnAccent, leave);
                    return;
                }
                UiKit.Button(page, width / 2f - 190, buttons, 180, 40, "Reincarnate (R)", UiKit.Go, UiKit.OnAccent, reincarnate);
                Text label = null;
                var erase = UiKit.Button(page, width / 2f + 10, buttons, 180, 40,
                    confirming ? EraseAgain : "New Journey", UiKit.Panel, UiKit.Dim, () =>
                    {
                        // Erasing every freed pig can't be undone, so ask for a second click.
                        if (confirming) { newJourney(); return; }
                        confirming = true;
                        label.text = EraseAgain;
                    });
                label = erase.GetComponentInChildren<Text>();
            }, leave);
        }
    }
}
