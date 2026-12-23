using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>What the menus can do; the game fills this in.</summary>
    public class MenuActions
    {
        /// <summary>Start, or carry on with, the life.</summary>
        public Action play;
        /// <summary>Begin a new life in a place on the road, and the places there are to pick from.</summary>
        public Action<int> startAt;
        public Func<IReadOnlyList<StartChoice>> starts;
        public Action toTitle, newJourney;
        public Func<SoundMode> sound;
        public Action<SoundMode> setSound;
        public Func<Difficulty> difficulty;
        public Action<Difficulty> setDifficulty;
        public Func<Progress> progress;
        public Func<IReadOnlyList<Quest>> quests;
    }

    /// <summary>The menus: the title screen, the pause menu, How to Play, Settings and Credits.</summary>
    public partial class Screens
    {
        MenuActions menu;
        /// <summary>A light dusk over the paused game: dark enough to read the menu, clear enough to see her and what is near.</summary>
        public static readonly Color PauseShade = Painter.Hex("#24140E", 0.36f);
        /// <summary>The menu was opened from a life in play, so the game stays in sight behind it.</summary>
        bool overGame;
        /// <summary>Only buttons on this page: no card behind them.</summary>
        bool bare;
        /// <summary>Which side of the field the pause buttons stand on.</summary>
        bool besideLeft;
        const float PauseWidth = 200f;
        /// <summary>Where Back (or Escape) goes from the page that is open; null where there is no way back.</summary>
        Action back;

        public bool OnTitle => current == Screen_.Title;
        /// <summary>A menu page is open (not one of the screens at the end of a life).</summary>
        public bool InMenu => current == Screen_.Title || current == Screen_.Menu || (current == Screen_.Journal && back != null);

        public void SetMenu(MenuActions actions) => menu = actions;

        /// <summary>Escape or P: one page back, or on with the game from the pause menu.</summary>
        public void Back() => back?.Invoke();

        /// <summary>"Play" for a new player, "Continue" for one with a journey behind them.</summary>
        public static string PlayLabel(Progress progress) =>
            progress.livesLived > 0 || progress.freedPigs.Count > 0 || progress.furthestPlace > 1 ? "Continue" : "Play";

        public static string JourneyLine(Progress progress, int pigs) =>
            PlayLabel(progress) == "Play" ? "One pig. One life at a time."
            : $"Life {progress.livesLived + 1} · {progress.freedPigs.Count} of {pigs} pigs free";

        public void ShowTitle()
        {
            overGame = bare = false;
            Show(Screen_.Title, page =>
            {
                var progress = menu.progress();
                var logo = PanelIcons.Load("logo-stacked");
                if (logo != null) Picture(page, "Logo", logo, 85, 0, 330, 206);
                else Title(page, 60, "Happy Herd", 54, UiKit.Accent);

                // Her, with the friends she has freed so far on each side.
                var friends = progress.freedPigs;
                int shown = Mathf.Min(6, friends.Count);
                for (int i = 0; i < shown; i++)
                {
                    // The newest stand closest to her, left and right in turn.
                    string name = friends[friends.Count - 1 - i].name;
                    var coat = PigCoats.Standing(name, 51f, 14f);
                    if (coat == null) continue;
                    float x = 250f + (i % 2 == 0 ? -1f : 1f) * (72f + i / 2 * 56f);
                    Picture(page, name, coat, x - 28f, 232, 56, 56);
                }
                var sow = CharacterArt.Load("sow-happy", 70f, 20f);
                if (sow != null) Picture(page, "Her", sow, 205, 204, 90, 90);

                UiKit.Button(page, 120, 304, 260, 54, PlayLabel(progress), UiKit.Accent, UiKit.OnAccent, menu.play, 24);
                UiKit.Box(page, 90, 361, 320, 22, new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.88f), UiKit.Shape.Fill);
                Body(page, 361, 22, JourneyLine(progress, menu.quests().Count), 13, UiKit.Ink);
                MenuButton(page, 72, 392, 172, "How to Play", () => ShowHowToPlay(ShowTitle));
                MenuButton(page, 256, 392, 172, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), ShowTitle));
                MenuButton(page, 72, 444, 172, "Settings", () => ShowSettings(ShowTitle));
                MenuButton(page, 256, 444, 172, "Credits", () => ShowCredits(ShowTitle));
            });
        }

        static readonly Dictionary<string, string> PlacePictures = new Dictionary<string, string>
        {
            ["Farm"] = "farm-barn", ["Town"] = "town-shopfront", ["Forest"] = "forest-tree",
        };

        /// <summary>Where the next life begins: a card for each place on the road she has reached, the last one lit.</summary>
        public void ShowWhereTo(Action leave)
        {
            overGame = bare = false;
            Show(Screen_.Menu, page =>
            {
                Title(page, 24, "Where to?", 34, UiKit.Accent);
                Body(page, 76, 24, "Her next life can begin anywhere she has been.", 14, UiKit.Dim);
                float y = 116;
                foreach (var choice in menu.starts())
                {
                    int place = choice.place;
                    Color fill = choice.picked ? UiKit.Accent : UiKit.Panel, words = choice.picked ? UiKit.OnAccent : UiKit.Ink;
                    var card = UiKit.Button(page, 30, y, 440, 88, "", fill, words, () => menu.startAt(place));
                    card.name = choice.name;
                    var texture = PlacePictures.TryGetValue(choice.name, out var file) ? Resources.Load<Texture2D>("Places/" + file) : null;
                    if (texture != null)
                    {
                        UiKit.Box(card.transform, 12, 9, 92, 70, Painter.Hex("#CFE3B4"), UiKit.Shape.Fill);
                        Picture(card.transform, "Picture", Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f)), 16, 12, 84, 64);
                    }
                    UiKit.Label(card.transform, 122, 10, 306, 30, $"The {choice.name}  <size=13>from age {choice.age}</size>", 22, words, TextAnchor.MiddleLeft, true);
                    UiKit.Label(card.transform, 122, 42, 306, 36, WaitingNames(choice), 13, words, TextAnchor.UpperLeft);
                    y += 98;
                }
                UiKit.Button(page, 150, 428, 200, 44, "Back", UiKit.Panel, UiKit.Ink, leave, 18);
            }, leave);
        }

        /// <summary>"Tina, Pearl, Sara and 4 more are waiting."</summary>
        public static string WaitingNames(StartChoice choice)
        {
            var names = choice.waiting;
            if (names.Count == 0) return "Every pig here is free.";
            if (names.Count == 1) return $"{names[0]} is waiting.";
            if (names.Count <= 4) return $"{string.Join(", ", names.GetRange(0, names.Count - 1))} and {names[names.Count - 1]} are waiting.";
            return $"{names[0]}, {names[1]}, {names[2]} and {names.Count - 3} more are waiting.";
        }

        /// <summary>The next life, one tap away: a button for each place on the road she has reached, the last one lit.</summary>
        void LiveAgain(RectTransform page, float y)
        {
            var choices = menu.starts();
            bool pick = choices.Count > 1;
            Body(page, y, 20, pick ? "<b>Live again from:</b>" : "", 14, UiKit.Ink);
            float gap = 10f, width = pick ? (440f - gap * (choices.Count - 1)) / choices.Count : 240f, x = pick ? 30f : 130f;
            foreach (var choice in choices)
            {
                int place = choice.place;
                bool lit = choice.picked;
                UiKit.Button(page, x, y + 22, width, 54, (pick ? $"The {choice.name}" : "Live again") + $"\n<size=12>{choice.WaitingLine}</size>",
                    lit ? UiKit.Accent : UiKit.Panel, lit ? UiKit.OnAccent : UiKit.Ink, () => menu.startAt(place), 18).name = "From " + choice.name;
                x += width + gap;
            }
        }

        /// <summary>Only the buttons cover the field: the rest of the game stays in sight, still, under a light shade.</summary>
        /// <param name="onLeft">Put them at the left side of the field: she is on the right.</param>
        public void ShowPause(bool onLeft)
        {
            besideLeft = onLeft;
            ShowPause();
        }

        void ShowPause()
        {
            overGame = bare = true;
            Show(Screen_.Menu, page =>
            {
                OnShade(UiKit.Label(page, 0, 88, page.sizeDelta.x, 54, "Paused", 40, UiKit.Panel, TextAnchor.MiddleCenter, true));
                UiKit.Button(page, 150, 150, PauseWidth, 48, "Resume", UiKit.Accent, UiKit.OnAccent, menu.play, 20);
                MenuButton(page, 150, 206, PauseWidth, "How to Play", () => ShowHowToPlay(ShowPause));
                MenuButton(page, 150, 254, PauseWidth, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), ShowPause));
                MenuButton(page, 150, 302, PauseWidth, "Settings", () => ShowSettings(ShowPause));
                MenuButton(page, 150, 350, PauseWidth, "Back to Title", menu.toTitle);
                OnShade(UiKit.Label(page, 145, 400, PauseWidth + 10, 24, "Her life waits for you here.", 14, UiKit.Panel, TextAnchor.MiddleCenter, true));
            }, () => menu.play());
        }

        /// <summary>A dark edge round pale words that lie straight on the game.</summary>
        static void OnShade(Text words)
        {
            var edge = words.gameObject.AddComponent<Outline>();
            edge.effectColor = Painter.Hex("#4A2A20");
            edge.effectDistance = new Vector2(1.5f, 1.5f);
        }

        /// <summary>Three cards, a picture on each: move, Oink and the visitors.</summary>
        /// <param name="leave">Where its button goes.</param>
        /// <param name="button">What its button says.</param>
        public void ShowHowToPlay(Action leave, string button = "Back")
        {
            bare = false;
            Show(Screen_.Menu, page =>
            {
                Title(page, 0, "How to Play", 32, UiKit.Accent);
                HowTo(page, 58, "Move and eat", "Drag a finger, or use the arrow keys.\nEat to stay alive. Hide from hunters.", art =>
                {
                    Art(art, CharacterArt.Load("sow-calm", 70f, 20f), 8, 14, 78);
                    var apple = PanelIcons.Apple();
                    if (apple != null) Picture(art, "Apple", apple, 84, 56, 30, 30);
                });
                HowTo(page, 182, "Oink!", "Double-tap, press Space or the Oink! button.\nIt scares hunters away, then recharges.", art =>
                {
                    var wave = Resources.Load<Texture2D>("Effects/oink-wave");
                    if (wave != null)
                    {
                        var ring = Picture(art, "Wave", Sprite.Create(wave, new Rect(0, 0, wave.width, wave.height), new Vector2(0.5f, 0.5f)), 6, 0, 108, 108);
                        ring.color = Painter.Hex("#F5B301");
                    }
                    Art(art, CharacterArt.Load("sow-oink", 70f, 20f), 25, 19, 70);
                });
                HowTo(page, 306, "Help the visitors", "Their bubble shows what to do.\nDo it in time and a new friend joins you!", art =>
                {
                    Art(art, CharacterArt.Load("child", 54f, 19f), 4, 22, 80);
                    Picture(art, "Bubble", QuestCues.Bubble(), 66, 4, 46, 54);
                    Picture(art, "Icon", QuestCues.Icon(QuestAction.Tag), 75, 11, 28, 28);
                });
                UiKit.Button(page, 150, 440, 200, 46, button, UiKit.Accent, UiKit.OnAccent, leave, 18);
            }, leave);
        }

        static void HowTo(RectTransform page, float y, string title, string text, Action<RectTransform> draw)
        {
            UiKit.Box(page, 10, y, 480, 114, UiKit.Panel);
            draw(UiKit.Node("Art", page, 18, y + 3, 120, 108));
            UiKit.Label(page, 150, y + 14, 326, 28, title, 19, UiKit.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(page, 150, y + 44, 326, 60, text, 14, UiKit.Dim, TextAnchor.UpperLeft);
        }

        static void Art(Transform parent, Sprite sprite, float x, float y, float size)
        {
            if (sprite != null) Picture(parent, "Picture", sprite, x, y, size, size);
        }

        public void ShowSettings(Action leave)
        {
            bare = false;
            bool confirming = false;
            Show(Screen_.Menu, page =>
            {
                Title(page, 20, "Settings", 34, UiKit.Accent);
                Choice(page, 92, "Sound", menu.sound(), menu.setSound);
                Body(page, 160, 20, "Gentle never plays the screams.", 12, UiKit.Dim);
                Choice(page, 196, "Difficulty", menu.difficulty(), menu.setDifficulty);
                Body(page, 264, 20, "Harder: more hunters, and they hurt more.", 12, UiKit.Dim);

                Body(page, 312, 20, "Start again from the very beginning:", 13, UiKit.Dim);
                Text label = null;
                var erase = UiKit.Button(page, 130, 338, 240, 42, confirming ? EraseAgain : "New Journey", UiKit.Panel, UiKit.Dim, () =>
                {
                    // Erasing every freed pig can't be undone, so ask for a second click.
                    if (confirming) { menu.newJourney(); return; }
                    confirming = true;
                    label.text = EraseAgain;
                    label.color = Painter.Hex("#B91C1C");
                });
                label = erase.GetComponentInChildren<Text>();
                UiKit.Button(page, 150, 420, 200, 46, "Back", UiKit.Accent, UiKit.OnAccent, leave, 18);
            }, leave);
        }

        const string EraseAgain = "Click again to erase";

        /// <summary>A named row of buttons, one for each value, the chosen one filled.</summary>
        static void Choice<T>(RectTransform page, float y, string name, T chosen, Action<T> choose) where T : Enum
        {
            UiKit.Label(page, 60, y, 380, 22, name, 15, UiKit.Ink, TextAnchor.MiddleLeft, true);
            var values = Enum.GetValues(typeof(T));
            float width = (380f - (values.Length - 1) * 8f) / values.Length, x = 60f;
            var buttons = new List<(T value, Button button)>();
            void Paint(T now)
            {
                foreach (var (value, button) in buttons)
                {
                    bool on = value.Equals(now);
                    button.targetGraphic.color = on ? UiKit.Accent : UiKit.Panel;
                    button.GetComponentInChildren<Text>().color = on ? UiKit.OnAccent : UiKit.Dim;
                }
            }
            foreach (T value in values)
            {
                var mine = value;
                buttons.Add((mine, UiKit.Button(page, x, y + 24, width, 40, mine.ToString(), UiKit.Panel, UiKit.Dim, () => { choose(mine); Paint(mine); }, 15)));
                x += width + 8f;
            }
            Paint(chosen);
        }

        public void ShowCredits(Action leave)
        {
            Show(Screen_.Menu, page =>
            {
                Title(page, 40, "Credits", 34, UiKit.Accent);
                Body(page, 116, 24, "<b>Pig calls</b>", 16, UiKit.Ink);
                Body(page, 142, 66, SoundCredit, 14, UiKit.Dim);
                Body(page, 226, 24, "<b>Pictures</b>", 16, UiKit.Ink);
                Body(page, 252, 44, "Drawn with AI image tools, then cut out, animated and recoloured for the game.", 14, UiKit.Dim);
                Body(page, 316, 60, "The visitors are made up. The 20 breeds are real.", 14, UiKit.Dim);
                UiKit.Button(page, 150, 420, 200, 46, "Back", UiKit.Accent, UiKit.OnAccent, leave, 18);
            }, leave);
        }

        /// <summary>The credit the pig calls' licence (CC BY 4.0) asks for.</summary>
        public const string SoundCredit =
            "Pig calls: Soundwel Database (Briefer et al. 2022), CC BY 4.0, zenodo.org/records/8252482. Volume adjusted.";

        static void MenuButton(RectTransform page, float x, float y, float width, string text, Action click) =>
            UiKit.Button(page, x, y, width, 44, text, UiKit.Panel, UiKit.Ink, click, 16);
    }
}
