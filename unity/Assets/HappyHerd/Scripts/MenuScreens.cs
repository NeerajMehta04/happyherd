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
        /// <summary>Every place on the road for the map, reached or not, and whether she has ever got to its end.</summary>
        public Func<IReadOnlyList<StartChoice>> road;
        public Func<bool> sanctuary;
        public Action toTitle, newJourney;
        /// <summary>Off to the Sanctuary for a while, once someone has reached it.</summary>
        public Action visit;
        public Func<SoundMode> sound;
        public Action<SoundMode> setSound;
        public Func<Difficulty> difficulty;
        public Action<Difficulty> setDifficulty;
        public Func<Progress> progress;
        public Func<IReadOnlyList<Quest>> quests;
        /// <summary>What the pause menu counts for a phone, whose thumbs need the room in play; null for none.</summary>
        public Func<(string what, string number, Sprite icon)[]> counts;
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
        /// <summary>A question in the middle of the field, not buttons at its side.</summary>
        bool centred;
        /// <summary>Which side of the field the pause buttons stand on.</summary>
        bool besideLeft;
        const float PauseWidth = 200f;
        /// <summary>Where Back (or Escape) goes from the page that is open; null where there is no way back.</summary>
        Action back;

        public bool OnTitle => current == Screen_.Title;
        /// <summary>A menu page is open (not one of the screens at the end of a life).</summary>
        public bool InMenu => current == Screen_.Title || current == Screen_.Menu || current == Screen_.Road || (current == Screen_.Journal && back != null);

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
                else Title(page, 60, "Happy Herd", 54, Look.Gold);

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
                    PigPicture.Make(page, name, coat, x - 28f, 232, 56, 56, i + 1.4f);
                }
                var sow = CharacterArt.Load("sow-happy", 70f, 20f);
                if (sow != null) PigPicture.Make(page, "Her", sow, 205, 204, 90, 90);

                UiKit.Button(page, 120, 304, 260, 56, PlayLabel(progress), UiKit.Go, UiKit.OnAccent, menu.play, 30);
                UiKit.Box(page, 90, 361, 320, 22, new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.88f), UiKit.Shape.Fill);
                Body(page, 361, 22, JourneyLine(progress, menu.quests().Count), 13, UiKit.Ink);
                if (CanVisit)
                {
                    MenuButton(page, 72, 392, 172, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), ShowTitle));
                    MenuButton(page, 256, 392, 172, Journey.End, menu.visit);
                    MenuButton(page, 72, 444, 114, "How to Play", () => ShowHowToPlay(ShowTitle));
                    MenuButton(page, 193, 444, 114, "Settings", () => ShowSettings(ShowTitle));
                    MenuButton(page, 314, 444, 114, "Credits", () => ShowCredits(ShowTitle));
                    return;
                }
                MenuButton(page, 72, 392, 172, "How to Play", () => ShowHowToPlay(ShowTitle));
                MenuButton(page, 256, 392, 172, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), ShowTitle));
                MenuButton(page, 72, 444, 172, "Settings", () => ShowSettings(ShowTitle));
                MenuButton(page, 256, 444, 172, "Credits", () => ShowCredits(ShowTitle));
            });
        }

        /// <summary>The Sanctuary has been reached, so it can be visited at any time.</summary>
        bool CanVisit => menu.visit != null && menu.sanctuary != null && menu.sanctuary();

        /// <summary>The Sanctuary's pause menu, over the still land.</summary>
        /// <param name="onLabel">What going on means: back to the life that waits, or a new one.</param>
        public void ShowSanctuaryMenu(string onLabel, Action resume, Action goOn, Action toTitle, Action<Action> foodPage = null)
        {
            overGame = bare = centred = true;
            void Again() => ShowSanctuaryMenu(onLabel, resume, goOn, toTitle, foodPage);
            Show(Screen_.Menu, page =>
            {
                UiKit.Word(page, 0, 60, page.sizeDelta.x, 54, "Resting", 46, Look.Cream);
                UiKit.Button(page, 130, 126, 240, 50, "Stay here", UiKit.Go, UiKit.OnAccent, resume, 21);
                MenuButton(page, 130, 186, 240, onLabel, goOn);
                MenuButton(page, 130, 238, 240, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), Again));
                MenuButton(page, 130, 290, 240, "Care book", () => foodPage?.Invoke(Again));
                MenuButton(page, 130, 342, 240, "Settings", () => ShowSettings(Again));
                MenuButton(page, 130, 394, 240, "Back to Title", toTitle);
            }, resume);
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
                var button = UiKit.Button(page, x, y + 22, width, 56, pick ? $"The {choice.name}" : "Live again",
                    lit ? UiKit.Go : UiKit.Panel, lit ? UiKit.OnAccent : UiKit.Ink, () => menu.startAt(place), pick ? 18 : 22);
                button.name = "From " + choice.name;
                var word = button.GetComponentInChildren<Text>();
                word.rectTransform.sizeDelta = new Vector2(width, 32);
                UiKit.Label(word.transform.parent, 0, 30, width, 16, choice.WaitingLine, 12, lit ? UiKit.Ink : UiKit.Dim, TextAnchor.MiddleCenter, true);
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
            centred = false;
            Show(Screen_.Menu, page =>
            {
                var counts = menu.counts?.Invoke();
                // Once another place is open to her, she can go there from here; until then there is nothing to pick.
                bool travel = menu.starts != null && menu.starts().Count > 1;
                float more = travel ? 48f : 0f;
                // Higher up when the counts stand under them.
                float y = counts != null ? 20f - more * 0.6f : 86f - more / 2f;
                UiKit.Word(page, 0, y, page.sizeDelta.x, 54, "Paused", 46, Look.Cream);
                UiKit.Button(page, 150, y + 64, PauseWidth, 48, "Resume", UiKit.Go, UiKit.OnAccent, menu.play, 20);
                if (travel) MenuButton(page, 150, y + 120, PauseWidth, "Change place", () => ShowWhereTo(ShowPause, menu.play));
                y += more;
                MenuButton(page, 150, y + 120, PauseWidth, "How to Play", () => ShowHowToPlay(ShowPause));
                MenuButton(page, 150, y + 168, PauseWidth, "The Herd", () => ShowJournal(menu.progress(), menu.quests(), ShowPause));
                MenuButton(page, 150, y + 216, PauseWidth, "Settings", () => ShowSettings(ShowPause));
                MenuButton(page, 150, y + 264, PauseWidth, "Back to Title", menu.toTitle);
                OnShade(UiKit.Label(page, 145, y + 314, PauseWidth + 10, 24, "Her life waits for you here.", 14, UiKit.Panel, TextAnchor.MiddleCenter, true));
                for (int i = 0; counts != null && i < counts.Length; i++)
                    new Chip(page, 143 + i % 2 * 110, y + 346 + i / 2 * 48, 104, counts[i].what, counts[i].icon, 17).Set(counts[i].number, 0f);
            }, () => menu.play());
        }

        /// <summary>
        /// Standing at the way out she is asked, so that no wrong step takes her away: on the Farm by the vet in the
        /// truck. The card keeps to the half of the field she is not in, so she and the way out stay in sight.
        /// </summary>
        /// <param name="waiting">How many pigs here still wait for help.</param>
        public void ShowHopIn(string next, bool byTruck, bool sheIsLow, int waiting, Action go, Action stay)
        {
            overGame = bare = centred = true;
            Show(Screen_.Menu, page =>
            {
                float top = sheIsLow ? 70f : 236f;
                UiKit.Sheet("Card", page, 50, top, 400, 224, UiKit.Tray);
                float left = byTruck ? 176f : 70f, width = 430f - left;
                if (byTruck) Art(page, CharacterArt.Load("vet", 60f, 0f), 60, top + 14f, 124);
                UiKit.Word(page, left, top + 14f, width, 46, byTruck ? "Hop in?" : "Go on?", 36, Look.Gold);
                UiKit.Label(page, left, top + 66f, width, 24, $"The {next} is next!", 18, UiKit.Ink, TextAnchor.MiddleCenter, true);
                UiKit.Label(page, left, top + 94f, width, 40, HopInLine(next, waiting), 15, UiKit.Dim, TextAnchor.MiddleCenter);
                UiKit.Button(page, 72, top + 156f, 172, 48, "Let's go!", UiKit.Go, UiKit.OnAccent, go, 20);
                UiKit.Button(page, 256, top + 156f, 172, 48, waiting > 0 ? "Stay and help" : "Stay a while", UiKit.Panel, UiKit.Ink, stay, 17);
            }, stay);
        }

        public static string HopInLine(string next, int waiting) =>
            (waiting == 0 ? "All her friends here are free." : waiting == 1 ? "1 friend here still needs you." : $"{waiting} friends here still need you.")
            + (next == Journey.End ? " This life's road ends there, safe." : "");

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
                Title(page, 0, "How to Play", 32, Look.Gold);
                HowTo(page, 58, "Move and eat", (thumbs ? "Push the stick, or drag on the field." : "Drag a finger, or use the arrow keys.") + "\nEat to stay alive. Hide from hunters.", art =>
                {
                    Art(art, CharacterArt.Load("sow-calm", 70f, 20f), 8, 14, 78);
                    var apple = PanelIcons.Apple();
                    if (apple != null) Picture(art, "Apple", apple, 84, 56, 30, 30);
                });
                HowTo(page, 182, "Oink!", (thumbs ? "Press the Oink! button, or tap the field twice." : "Double-tap, press Space or the Oink! button.") + "\nIt scares hunters away, then recharges.", art =>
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
                UiKit.Button(page, 150, 440, 200, 46, button, UiKit.Go, UiKit.OnAccent, leave, 18);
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
                Title(page, 20, "Settings", 34, Look.Gold);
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
                UiKit.Button(page, 150, 420, 200, 46, "Back", UiKit.Go, UiKit.OnAccent, leave, 18);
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
                    UiKit.Dress(button, on ? UiKit.Go : UiKit.Panel, on ? UiKit.OnAccent : UiKit.Dim);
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
                Title(page, 40, "Credits", 34, Look.Gold);
                Body(page, 116, 24, "<b>Pig calls</b>", 16, UiKit.Ink);
                Body(page, 142, 66, SoundCredit, 14, UiKit.Dim);
                Body(page, 226, 24, "<b>Pictures</b>", 16, UiKit.Ink);
                Body(page, 252, 44, "Drawn with AI image tools, then cut out, animated and recoloured for the game. Letters: Lilita One and Fredoka (OFL).", 14, UiKit.Dim);
                Body(page, 316, 60, "The visitors are made up. The 20 breeds are real.", 14, UiKit.Dim);
                UiKit.Button(page, 150, 420, 200, 46, "Back", UiKit.Go, UiKit.OnAccent, leave, 18);
            }, leave);
        }

        /// <summary>The credit the pig calls' licence (CC BY 4.0) asks for.</summary>
        public const string SoundCredit =
            "Pig calls: Soundwel Database (Briefer et al. 2022), CC BY 4.0, zenodo.org/records/8252482. Volume adjusted.";

        static void MenuButton(RectTransform page, float x, float y, float width, string text, Action click) =>
            UiKit.Button(page, x, y, width, 44, text, UiKit.Panel, UiKit.Ink, click, 16);
    }
}
