using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HappyHerd
{
    /// <summary>
    /// The Sanctuary in the game: a life that reaches the end of the road goes on here, and anyone who has been here once
    /// can come back from the title or the road map to see who has come home since.
    /// </summary>
    public partial class HappyHerdGame
    {
        Sanctuary sanctuary;
        SanctuaryView sanctuaryView;
        SanctuaryHud sanctuaryHud;
        bool resting;   // its pause menu is open
        Vector2 lastApple;
        Color fieldPaper;

        bool InSanctuary => sanctuary != null;

        /// <summary>A life on the road waits while she is here.</summary>
        bool LifeWaits => sim != null && sim.Phase == Phase.Playing && !freshLife;

        bool setsOut;
        static readonly List<Texture2D> ground = new List<Texture2D>();

        void EnterSanctuary()
        {
            if (setsOut) return;
            if (InSanctuary) { BackToSanctuary(); return; }   // from the road map, while she is here
            setsOut = true;
            paused = true;
            StartCoroutine(SetOut());
        }

        /// <summary>
        /// Brings the big pictures in one by one behind a page that says where she goes. A phone reads them as they are;
        /// a computer has to unpack them the first time, about three seconds in all, which froze the game.
        /// </summary>
        System.Collections.IEnumerator SetOut()
        {
            var size = layout.size;
            var cover = UiKit.Box(canvas.transform, 0, 0, size.x, size.y, new Color(0.16f, 0.1f, 0.07f), UiKit.Shape.Plain);
            cover.raycastTarget = true;
            UiKit.Word(cover.transform, size.x / 2f - 230f, size.y / 2f - 30f, 460, 60, "To the Sanctuary!", 42, Look.Cream);
            yield return null;
            yield return null;
            if (ground.Count == 0)
            {
                PigSheet.Use(questBook.quests);
                foreach (string name in new[] { "floor-wild", "floor-1", "floor-2", "floor-3", "floor-4", "tree", "shelter", "bridge" })
                {
                    ground.Add(Resources.Load<Texture2D>("Places/sanctuary-" + name));
                    yield return null;
                }
            }
            setsOut = false;
            Destroy(cover.gameObject);
            ArriveInSanctuary();
        }

        void ArriveInSanctuary()
        {
            CancelInvoke(nameof(ShowTrueEnd));
            moment.Stop();
            paused = true;
            resting = false;
            screens.Hide();
            voice.Stop();
            effects.Clear();
            hud.gameObject.SetActive(false);
            PigSheet.Use(questBook.quests);
            var book = SanctuaryBook.Load();
            if (sanctuaryView == null)
            {
                sanctuaryView = new GameObject("Sanctuary View").AddComponent<SanctuaryView>();
                sanctuaryView.transform.SetParent(transform, false);
                sanctuaryView.Init(moods, walkFrames);
                sanctuaryHud = UiKit.Node("Sanctuary HUD", canvas.transform, 0, 0, 0, 0).gameObject.AddComponent<SanctuaryHud>();
                sanctuaryHud.transform.SetSiblingIndex(screens.transform.GetSiblingIndex());
                fieldPaper = view.backgroundColor;
            }
            sanctuaryHud.gameObject.SetActive(true);

            bool first = progress.welcomed.Count == 0;
            var freed = new List<(string, float)>();
            foreach (var quest in questBook.quests)
                if (progress.freedPigs.Exists(p => p.name == quest.pigName)) freed.Add((quest.pigName, quest.size));
            sanctuary = new Sanctuary(book, freed, first ? null : new List<string>(progress.welcomed), questBook.quests.Count);
            progress.welcomed = freed.ConvertAll(f => f.Item1);
            progress.reachedSanctuary = true;
            ProgressStore.Save(progress);

            sanctuaryHud.pressed = Press;
            sanctuaryHud.far = () =>
            {
                sanctuaryView.SetFar(!sanctuaryView.Far);
                if (sanctuaryHud.Basket) sanctuaryHud.SetBasket(false);
                if (sanctuaryView.Far) sanctuaryHud.Say("The whole Sanctuary! Tap a place to go there.");
            };
            sanctuaryHud.menu = OpenSanctuaryMenu;
            sanctuaryHud.tapped = at =>
            {
                if (!sanctuaryView.Far) { sanctuaryView.Follow(); sanctuary.WalkTo(sanctuaryView.ToLand(at)); return; }
                var to = sanctuaryView.ToLand(at);
                var places = sanctuary.Places();
                places.Sort((a, b) => (a.sign - to).sqrMagnitude.CompareTo((b.sign - to).sqrMagnitude));
                sanctuaryView.SetFar(false);
                sanctuary.GoTo(places[0]);
            };
            sanctuaryHud.panned = by => sanctuaryView.Pan(by);
            sanctuaryHud.released = () => sanctuaryView.LetGo();
            sanctuaryHud.zoomed = by => sanctuaryView.Zoom(by);
            lastApple = new Vector2(-999f, -999f);
            sanctuaryHud.scattered = at =>
            {
                if (sanctuaryView.Far) sanctuaryView.SetFar(false);
                var to = sanctuaryView.ToLand(at);
                if ((to - lastApple).magnitude < 62f) return;
                lastApple = to;
                if (sanctuary.Drop(to + Random.insideUnitCircle * 8f)) sanctuaryHud.Say("Apples! Here come her friends.");
            };

            sanctuary.Said += sanctuaryHud.Say;
            sanctuary.Popped += sanctuaryHud.Show;
            sanctuary.Look += sanctuaryView.LookAt;
            sanctuary.CameHome += friend =>
            {
                voice.Play(Call.Reunion);
                effects.Burst(Here(friend.at - new Vector2(0f, 70f)), Painter.Hex("#F472B6"), 10, Shape.Heart);
                effects.Burst(Here(friend.at - new Vector2(0f, 50f)), Painter.Hex("#FFD166"), 14, Shape.Sparkle);
            };
            sanctuary.Did += OnDeed;
            sanctuary.Found += (at, picture) =>
            {
                sanctuaryView.Show(at, picture);
                effects.Burst(Here(at - new Vector2(0f, 60f)), Painter.Hex("#FFD166"), 10, Shape.Sparkle);
            };
            sanctuary.Munched += (at, food) =>
            {
                voice.Play(Call.Eat);
                effects.Burst(Here(at - new Vector2(0f, 14f)), Painter.Hex(food == SanctuaryBook.BerryFood ? "#5B2A86" : food == SanctuaryBook.MushroomFood ? "#B87440" : food == SanctuaryBook.CarrotFood ? "#F08A24" : "#D92B1E"), food == SanctuaryBook.BerryFood ? 9 : 5);
            };
            sanctuary.Washed += () => effects.Burst(Here(sanctuary.Her), Painter.Hex("#C9F0FF"), 14);
            sanctuary.RoadAsked += () =>
            {
                voice.Honk();
                GoOnFromSanctuary();
            };

            sanctuaryView.Begin(sanctuary, book);
            sanctuaryHud.Apply(ScreenLayout.For(Screen.width, Screen.height, touched));
            sanctuaryHud.Clear();
            sanctuaryHud.Rise();
            sanctuaryHud.Say(Welcome(first, sanctuary.Coming, freed.Count));
            view.backgroundColor = SanctuaryView.Beyond;
            voice.Play(Call.Joy);
        }

        /// <summary>The founder's first words: to someone new, when friends are on their way, or simply hello.</summary>
        public static string Welcome(bool first, int coming, int friends) =>
            first ? friends == 0 ? "Welcome, dear. Nobody hunts you here. Look around!" : "Welcome, dear. Nobody hunts you here, and your friends are waiting!"
            : coming > 1 ? $"Welcome back! {coming} friends are coming home today." : coming == 1 ? "Welcome back! A friend is coming home today."
            : "Welcome back, dear. They have missed you.";

        static Vector2 Here(Vector2 onLand) => onLand + SanctuaryView.Offset;

        void OnDeed(Deed deed)
        {
            var her = sanctuary.Her;
            switch (deed)
            {
                case Deed.Oink: voice.Play(Call.Joy); effects.Wave(Here(her - new Vector2(0f, 40f))); break;
                case Deed.Nuzzle: voice.Play(Call.Reunion); effects.Burst(Here((her + sanctuary.Near.at) / 2f - new Vector2(0f, 90f)), Painter.Hex("#F472B6"), 6, Shape.Heart); break;
                case Deed.Splash: voice.Play(Call.Joy); effects.Burst(Here(her), Painter.Hex("#C9F0FF"), 26); break;
                case Deed.Roll: voice.Play(Call.Calm); effects.Burst(Here(her), Painter.Hex("#7A4C2E"), 20); break;
                case Deed.Dig: case Deed.Pull: effects.Burst(Here(her + new Vector2(sanctuary.Side * 40f, -6f)), Painter.Hex("#8A5A36"), 18); break;
                case Deed.Push: voice.Play(Call.Calm); effects.Burst(Here(her), Painter.Hex("#8A5A36"), 12); break;
                case Deed.Munch: effects.Burst(Here(her - new Vector2(0f, 150f)), Painter.Hex("#6FAF3D"), 12); break;
                case Deed.LookUp: voice.Play(Call.Joy); effects.Burst(Here(new Vector2(1400f, 1050f)), Painter.Hex("#FFD166"), 16, Shape.Sparkle); break;
                case Deed.Rest: voice.Play(Call.Calm); break;
            }
        }

        void Press()
        {
            if (resting || screens.Open) return;
            sanctuaryView.Follow();
            sanctuary.Act();
        }

        /// <summary>Back to the life that waits, or on to choose where the next one begins.</summary>
        void GoOnFromSanctuary()
        {
            if (LifeWaits) { LeaveSanctuary(); Play(); return; }
            resting = true;
            screens.ShowWhereTo(BackToSanctuary);
        }

        void BackToSanctuary()
        {
            resting = false;
            screens.Hide();
        }

        void OpenSanctuaryMenu()
        {
            if (screens.Open) return;
            resting = true;
            screens.ShowSanctuaryMenu(LifeWaits ? "Back to her life" : "Live again", BackToSanctuary, GoOnFromSanctuary, SanctuaryToTitle);
        }

        void SanctuaryToTitle()
        {
            LeaveSanctuary();
            // A life that ended here is over: the next one begins from the title.
            if (sim.Phase != Phase.Playing) freshLife = true;
            paused = true;
            screens.ShowTitle();
        }

        void LeaveSanctuary()
        {
            if (!InSanctuary) return;
            sanctuary = null;
            resting = false;
            sanctuaryView.End();
            sanctuaryHud.Clear();
            sanctuaryHud.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            view.backgroundColor = fieldPaper;
            effects.Clear();
            voice.Stop();
        }

        void TickSanctuary(float dt)
        {
            var keys = Keyboard.current;
            if (resting || screens.Open)
            {
                if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame)) screens.Back();
                if (!InSanctuary) return;
            }
            else
            {
                if (keys != null)
                {
                    if (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame) { OpenSanctuaryMenu(); return; }
                    if (keys.spaceKey.wasPressedThisFrame) Press();
                    if (!InSanctuary) return;
                    if (keys.mKey.wasPressedThisFrame) sanctuaryHud.far();
                    if (keys.bKey.wasPressedThisFrame) sanctuaryHud.SetBasket(!sanctuaryHud.Basket);
                }
                var push = Vector2.ClampMagnitude(KeysDirection() + sanctuaryHud.Steering.Direction, 1f);
                if (push.sqrMagnitude > 0.01f) sanctuaryView.Follow();
                sanctuary.Step(dt, push);
                effects.Tick(dt);
                voice.TickCalm(dt);
            }
            touched |= Application.isMobilePlatform || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
            layout = ScreenLayout.For(Screen.width, Screen.height, touched);
            canvas.scaleFactor = layout.scale;
            screens.Apply(layout);
            sanctuaryHud.Apply(layout);
            float time = resting ? 0f : dt;
            sanctuaryView.Sync(time);
            sanctuaryView.Aim(view, sanctuaryHud.Window, layout.size, layout.scale, time);
            sanctuaryHud.Refresh(sanctuary, sanctuaryView, time);
        }
    }
}
