using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The interface of the Sanctuary. There are no meters here: nothing runs out. The founder says one line at a time,
    /// the stick is where it always is, the big button does what fits the place, and two small ones hold the apples and
    /// the far view. Upright they stand under the land; on a wide screen at its sides.
    /// </summary>
    public class SanctuaryHud : MonoBehaviour
    {
        const float Least = 290f, Most = 350f, Column = 290f;

        RectTransform window, panel, left, right;
        Text line;
        OinkButton act;
        Image basketFace, farFace;
        Chip home;
        LandTouch touch;
        PopWords words;
        readonly List<Text> names = new List<Text>();
        Text friendName;
        RectTransform roles, dinner, laterButton;
        Image beHer, beCarer, beVet, pageFace, speaker;
        FootView foot;
        bool vetSpeaks;
        RectTransform bubble;
        readonly List<Plate> plates = new List<Plate>();
        readonly List<Image> hungry = new List<Image>();
        Sanctuary.Dinner laid;

        class Plate
        {
            public Button button;
            public Image icon;
            public Text name;
            public DinnerFood food;
            public float shake;
            public bool used;
        }
        Image veil;
        float veilLeft;
        ScreenLayout built;
        string said = "";
        float saidFor, hinted = 9f, quiet;
        string shownLine;
        const float HintAfter = 7f;
        static Sprite map;
        readonly Dictionary<Deed, Sprite> faces = new Dictionary<Deed, Sprite>();

        public Steering Steering { get; } = new Steering();
        /// <summary>The land's part of the screen, in interface units from the top-left.</summary>
        public Rect Window { get; private set; }
        /// <summary>A drag over the land scatters apples.</summary>
        public bool Basket { get; private set; }

        public Action pressed, far, menu, foodPage;
        public Action<Role> chosen;
        public Action<DinnerFood> offered;
        public Action<Tool> taken;
        /// <summary>Not now: the plates are cleared away.</summary>
        public Action later;
        public Action<Vector2> tapped, panned, scattered;
        public Action<float> zoomed;
        public Action released;

        /// <summary>Where the land is seen on a screen of this shape.</summary>
        public static Rect WindowFor(ScreenLayout layout)
        {
            if (layout.portrait) return new Rect(0f, 0f, layout.size.x, layout.size.y - Mathf.Clamp(layout.size.y * 0.33f, Least, Most));
            float side = Column * layout.panelScale;
            return new Rect(side, 0f, layout.size.x - side * 2f, layout.size.y);
        }

        public void Apply(ScreenLayout layout)
        {
            bool same = window != null && layout.portrait == built.portrait && layout.thumbs == built.thumbs && (layout.size - built.size).sqrMagnitude < 1f && Mathf.Approximately(layout.panelScale, built.panelScale);
            if (same) return;
            built = layout;
            Window = WindowFor(layout);
            Build(layout);
            Say(said);
        }

        void Build(ScreenLayout layout)
        {
            foreach (var old in new[] { window, panel, left, right }) if (old != null) UiKit.Drop(old.gameObject);
            panel = left = right = null;
            names.Clear();
            plates.Clear();
            hungry.Clear();
            laid = null;
            foot = null;
            vetSpeaks = false;
            Steering.Release(touch);

            window = UiKit.Node("Land Window", transform, Window.x, Window.y, Window.width, Window.height);
            window.gameObject.AddComponent<Image>().color = Color.clear;
            touch = window.gameObject.AddComponent<LandTouch>();
            touch.hud = this;
            friendName = UiKit.Word(window, 0, 0, 200, 34, "", 23, Look.Cream, tilt: 0f);
            UiKit.Centre(friendName.rectTransform);
            words = new PopWords(window);

            if (layout.portrait)
            {
                float high = layout.size.y - Window.height, wide = ScreenLayout.PhoneWidth;
                panel = UiKit.Node("Under the Land", transform, 0, Window.yMax, layout.size.x, high);
                Solid(panel, layout.size.x, high);
                UiKit.Box(panel, 0, -2, layout.size.x, 4, Painter.Hex("#4A2A20"), UiKit.Shape.Plain);
                var middle = UiKit.Node("Middle", panel, (layout.size.x - wide) / 2f, 0, wide, high);
                SpeechBubble(middle, new Rect(86, 5, wide - 90, 72), false);
                speaker = Person(middle, 2, 6, 68, SanctuaryBook.Founder);
                line = UiKit.Label(bubble, 14, 3, wide - 116, 60, "", 19, UiKit.Ink, TextAnchor.MiddleLeft, true);
                const float top = 80f;
                float room = high - top, across = Mathf.Min(204f, room - 8f), y = Mathf.Max(across / 2f + 2f, room * 0.47f);
                Joystick.Make(middle, new Rect(0, top, 236, room), new Vector2(118, y), across, Steering);
                act = new OinkButton(middle, new Vector2(422, top + y), 176f, () => pressed());
                Basketry(middle, new Vector2(286, top + y - 44f), 74f);
                FarButton(middle, new Vector2(286, top + y + 44f), 74f);
                Plates(middle, new Rect(-20, top, 352, room), new Rect(4, top + 2, 318, room - 12f));
                act.button.transform.SetAsLastSibling();
                float tall = room - 10f, broad = Mathf.Min(300f, tall * 1.28f);
                foot = FootView.Make(middle, new Rect(-20, top, wide + 40, room), new Rect(2, top + 2, broad, tall), middle, new Rect(broad + 6, top, wide + 14 - broad, room), new Rect(broad + 12, top + 2, wide - broad - 14, tall), tool => taken?.Invoke(tool));
                UiKit.Sign(window, 12, 12, 176, 46, Journey.End, 27, -1.5f);
                home = new Chip(window, layout.size.x - 262, 15, 184, "Friends home", PanelIcons.Heart(), 19, Painter.Hex("#F0507A"));
                Pause(window, layout.size.x - 66, 12);
            }
            else
            {
                float k = layout.panelScale, wide = ScreenLayout.PanelWidth, high = layout.size.y / k;
                left = Side("Left of the Land", 0f, layout);
                right = Side("Right of the Land", Window.xMax, layout);
                UiKit.Sign(left, 10, 12, wide, 52, Journey.End, 32, -1.5f);
                SpeechBubble(left, new Rect(10, 154, wide, 104), true);
                speaker = Person(left, 18, 76, 66, SanctuaryBook.Founder);
                line = UiKit.Label(bubble, 14, 4, wide - 28, 90, "", 18, UiKit.Ink, TextAnchor.MiddleLeft, true);
                float across = Mathf.Min(230f, high - 276f), y = Mathf.Max(268f + across / 2f, high - across / 2f - 26f);
                if (layout.thumbs) Joystick.Make(left, new Rect(0, 264, Column, high - 264f), new Vector2(Column / 2f, y - 264f), across, Steering);
                Plates(left, new Rect(2, 262, Column - 4f, high - 262f), new Rect(8, 268, Column - 16f, Mathf.Min(high - 276f, 230f)));
                home = new Chip(right, 10, 14, 206, "Friends home", PanelIcons.Heart(), 19, Painter.Hex("#F0507A"));
                Pause(right, 226, 12);
                Basketry(right, new Vector2(86, 130), 92f);
                FarButton(right, new Vector2(204, 130), 92f);
                act = new OinkButton(right, new Vector2(Column / 2f, layout.thumbs ? y : 320f), 186f, () => pressed());
                if (!layout.thumbs) UiKit.Label(right, 20, 440, wide - 20, 110, "Arrow keys: walk\nSpace: the big button\nB: apples · M: the whole land\nR: pig, carer or vet", 14, UiKit.Dim, TextAnchor.UpperCenter);
            }
            if (!layout.portrait)
            {
                float high = layout.size.y / layout.panelScale, room = Mathf.Min(high - 276f, 226f);
                foot = FootView.Make(left, new Rect(2, 262, Column - 4f, high - 262f), new Rect(8, 268, Column - 16f, room), right, new Rect(2, 70, Column - 2f, high - 70f), new Rect(12, 84, Column - 24f, Mathf.Min(high - 96f, 262f)), tool => taken?.Invoke(tool));
            }
            Roles(layout.portrait ? 72f : 14f);
            veil = UiKit.Box(window, 0, 0, Window.width, Window.height, Color.clear, UiKit.Shape.Plain);
            Paint();
        }

        RectTransform Side(string name, float x, ScreenLayout layout)
        {
            float k = layout.panelScale;
            var side = UiKit.Node(name, transform, x, 0, Column, layout.size.y / k);
            side.localScale = new Vector3(k, k, 1f);
            Solid(side, Column, layout.size.y / k);
            UiKit.Box(side, x > 0f ? -2 : Column - 2, 0, 4, layout.size.y / k, Painter.Hex("#4A2A20"), UiKit.Shape.Plain);
            return side;
        }

        static void Solid(Transform panel, float w, float h) => UiKit.Box(panel, 0, 0, w, h, UiKit.Paper, UiKit.Shape.Plain).raycastTarget = true;

        /// <summary>A face in a round frame: the founder's, or the vet's.</summary>
        static Image Person(Transform parent, float x, float y, float side, string picture)
        {
            var ring = UiKit.Node("Person", parent, x, y, side, side).gameObject.AddComponent<Image>();
            ring.sprite = Round();
            ring.raycastTarget = false;
            ring.gameObject.AddComponent<Mask>();
            var texture = Resources.Load<Texture2D>(picture);
            if (texture == null) return null;
            // The head is the upper half of the picture.
            float wide = side * 1.12f, high = wide * texture.height / texture.width;
            var face = UiKit.Node("Face", ring.transform, (side - wide) / 2f, 2f, wide, high).gameObject.AddComponent<Image>();
            face.sprite = PanelIcons.FromTexture(texture);
            face.raycastTarget = false;
            face.maskable = true;
            var edge = UiKit.Node("Edge", parent, x - 2, y - 2, side + 4, side + 4).gameObject.AddComponent<Image>();
            edge.sprite = Edge();
            edge.raycastTarget = false;
            return face;
        }

        /// <summary>What is said stands in a speech bubble, with its tail to the face beside it, or <paramref name="under"/> it.</summary>
        void SpeechBubble(Transform parent, Rect at, bool under)
        {
            // It grows out of its tail whenever something new is said.
            bubble = UiKit.Node("Bubble", parent, at.x, at.y, at.width, at.height);
            UiKit.Sheet("Words", bubble, 0, 0, at.width, at.height, UiKit.Tray);
            var tail = UiKit.Node("Tail", bubble, under ? 36f : -13f, under ? 3f : 24f, 18, 22).gameObject.AddComponent<Image>();
            tail.sprite = Tail();
            tail.raycastTarget = false;
            if (under) { UiKit.Pivot(tail.rectTransform, 1f, 0.5f); tail.rectTransform.anchoredPosition = new Vector2(46f, -5f); tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f); }
            UiKit.Pivot(bubble, under ? 0.14f : 0f, under ? 1f : 0.5f);
        }

        static Sprite tailPicture;
        static Sprite Tail()
        {
            if (tailPicture != null) return tailPicture;
            var p = new Painter(new Rect(0, 0, 18, 22));
            p.Polygon(Painter.Hex("#4A2A20"), new Vector2(0.5f, 12.5f), new Vector2(15.8f, 1f), new Vector2(15.8f, 21f));
            p.Polygon(Painter.Hex("#FDF6E4"), new Vector2(6f, 12f), new Vector2(18f, 4.5f), new Vector2(18f, 17.8f));
            return tailPicture = p.ToSprite(1f);
        }

        static Sprite round, edgePicture;
        static Sprite Round()
        {
            if (round != null) return round;
            var p = new Painter(new Rect(0, 0, 64, 64));
            p.Circle(32, 32, 31, Painter.Hex("#CFE6A8"));
            return round = p.ToSprite(1f);
        }

        static Sprite Edge()
        {
            if (edgePicture != null) return edgePicture;
            var p = new Painter(new Rect(-34, -34, 68, 68));
            p.Arc(0, 0, 31.5f, 3.4f, 0f, Mathf.PI * 2f, Painter.Hex("#4A2A20"));
            return edgePicture = p.ToSprite(1f);
        }

        void Pause(Transform parent, float x, float y)
        {
            var face = UiKit.Button(parent, x, y, 54, 46, "", UiKit.Panel, UiKit.Ink, () => menu()).targetGraphic.transform;
            foreach (int side in new[] { -1, 1 })
                UiKit.Box(face, 27f + side * 7f - 4f, (46f - UiKit.ButtonLip) / 2f - 10f, 8, 20, UiKit.Ink, UiKit.Shape.Fill);
        }

        static Image RoundFace(Transform parent, string name, Vector2 middle, float side, Sprite icon, float iconShare)
        {
            var node = UiKit.Node(name, parent, middle.x - side / 2f, middle.y - side / 2f, side, side * UiKit.DiscTall);
            var face = UiKit.Node("Face", node, 0, 0, side, side * UiKit.DiscTall).gameObject.AddComponent<Image>();
            face.sprite = UiKit.Disc;
            UiKit.Centre(face.rectTransform);
            if (icon != null) PanelIcons.Place(face.transform, icon, side * (1f - iconShare) / 2f, side * (1f - iconShare) / 2f - 1f, side * iconShare, Color.white);
            ButtonFeel.On(node.gameObject, face.rectTransform);
            return face;
        }

        void Basketry(Transform parent, Vector2 middle, float side)
        {
            basketFace = RoundFace(parent, "Apples", middle, side, PanelIcons.Apple(), 0.62f);
            basketFace.transform.parent.gameObject.AddComponent<AppleBasket>().hud = this;
        }

        void FarButton(Transform parent, Vector2 middle, float side)
        {
            farFace = RoundFace(parent, "Whole Land", middle, side, MapIcon(), 0.56f);
            var button = farFace.transform.parent.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = farFace;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => far());
        }

        /// <summary>Who one is: her face, the founder's and the vet's, and the care book for whoever looks after them.</summary>
        void Roles(float y)
        {
            roles = UiKit.Node("Roles", window, 0, 0, 90, 330);
            beHer = RoundFace(roles, "Be the Pig", new Vector2(44, y + 32f), 62f, PanelIcons.Sow("calm"), 0.8f);
            beCarer = RoundFace(roles, "Be the Carer", new Vector2(44, y + 104f), 62f, null, 0f);
            Person(beCarer.transform, 8, 6, 46, SanctuaryBook.Founder);
            beVet = RoundFace(roles, "Be the Vet", new Vector2(44, y + 176f), 62f, null, 0f);
            Person(beVet.transform, 8, 6, 46, SanctuaryBook.Vet);
            pageFace = RoundFace(roles, "Care Book", new Vector2(44, y + 246f), 54f, BookIcon(), 0.6f);
            Press(beHer, () => chosen?.Invoke(Role.Pig));
            Press(beCarer, () => chosen?.Invoke(Role.Carer));
            Press(beVet, () => chosen?.Invoke(Role.Vet));
            Press(pageFace, () => foodPage?.Invoke());
            laterButton = (RectTransform)UiKit.Button(window, 12, y, 96, 44, "Later", UiKit.Panel, UiKit.Ink, () => later?.Invoke(), 18).transform;
            laterButton.gameObject.SetActive(false);
            pageFace.transform.parent.gameObject.SetActive(false);
        }

        static void Press(Image face, Action press)
        {
            var button = face.transform.parent.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => press());
        }

        static Sprite bookPicture;
        static Sprite BookIcon()
        {
            if (bookPicture != null) return bookPicture;
            var p = new Painter(new Rect(0, 0, 48, 44));
            Color ink = Painter.Hex("#4A2A20");
            p.RoundRect(3, 5, 42, 35, 5, ink);
            p.RoundRect(5.5f, 7.5f, 37, 30, 3, Painter.Hex("#D9643A"));
            p.RoundRect(8, 9, 15, 25, 2, Painter.Hex("#FFF6DF"));
            p.RoundRect(25, 9, 15, 25, 2, Painter.Hex("#FFF6DF"));
            Color[] shades = { Painter.Hex("#5FA83A"), Painter.Hex("#F0A020"), Painter.Hex("#D2483A") };
            for (int i = 0; i < 3; i++)
            {
                p.RoundRect(10, 12 + i * 7f, 4, 4, 1, shades[i]);
                p.RoundRect(15.5f, 13 + i * 7f, 6, 2, 1, UiKit.Dim);
                p.RoundRect(27, 12 + i * 7f, 11, 2, 1, UiKit.Dim);
            }
            return bookPicture = p.ToSprite(1f);
        }

        /// <summary>The six plates, over the stick while a bowl is filled.</summary>
        void Plates(Transform parent, Rect cover, Rect area)
        {
            dinner = UiKit.Node("Plates", parent, cover.x, cover.y, cover.width, cover.height);
            UiKit.Box(dinner, 0, 0, cover.width, cover.height, UiKit.Paper, UiKit.Shape.Plain).raycastTarget = true;
            const float gap = 7f;
            float w = (area.width - gap * 2f) / 3f, h = Mathf.Min(118f, (area.height - gap) / 2f), y = area.y - cover.y + Mathf.Max(0f, (area.height - h * 2f - gap) * 0.3f);
            for (int i = 0; i < 6; i++)
            {
                var plate = new Plate();
                plate.button = UiKit.Button(dinner, area.x - cover.x + i % 3 * (w + gap), y + i / 3 * (h + gap), w, h, "", UiKit.Panel, UiKit.Ink, () => { if (plate.food != null) offered?.Invoke(plate.food); });
                var face = plate.button.targetGraphic.transform;
                float side = Mathf.Min(w - 20f, h - 34f);
                plate.icon = PanelIcons.Place(face, PanelIcons.Apple(), (w - side) / 2f, 5f, side, Color.white);
                UiKit.Centre(plate.icon.rectTransform);
                plate.name = UiKit.Label(face, 2, h - 30f, w - 4f, 20, "", 15, UiKit.Ink, TextAnchor.MiddleCenter, true);
                plates.Add(plate);
            }
            dinner.gameObject.SetActive(false);
        }

        /// <summary>A plate shakes its head: that is not for her, or not any more of it.</summary>
        public void Answer(DinnerFood food, Taken taken)
        {
            var plate = plates.Find(p => p.food == food);
            if (plate == null) return;
            if (taken == Taken.In) plate.used = true; else plate.shake = 0.5f;
        }

        /// <summary>The vet took a tool, or it was not its turn yet.</summary>
        public void Answer(Tool tool, bool right) => foot?.Answer(tool, right);

        Sprite Food(string name)
        {
            if (!foods.TryGetValue(name, out var shown)) foods[name] = shown = PanelIcons.FromTexture(Resources.Load<Texture2D>(name));
            return shown;
        }

        void Dine(Sanctuary land, float dt)
        {
            bool now = land.Choosing, work = land.AtWork, looksAfter = land.Role != Role.Pig, vet = land.Role == Role.Vet;
            if (dinner.gameObject.activeSelf != now) dinner.gameObject.SetActive(now);
            if (laterButton.gameObject.activeSelf != work)
            {
                laterButton.gameObject.SetActive(work);
                roles.gameObject.SetActive(!work);
                if (work) Steering.Release(touch);
            }
            foot.Sync(land, dt);
            if (pageFace.transform.parent.gameObject.activeSelf != looksAfter) pageFace.transform.parent.gameObject.SetActive(looksAfter);
            foreach (var (face, role) in new[] { (beHer, Role.Pig), (beCarer, Role.Carer), (beVet, Role.Vet) })
            {
                bool lit = land.Role == role;
                face.color = lit ? UiKit.Go : Painter.Hex("#FFF4DC");
                // Someone waits for the vet: his face asks to be tapped.
                float call = role == Role.Vet && !lit && land.Patient != null ? 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 3.2f)) : 0f;
                face.transform.parent.localScale = Vector3.one * ((lit ? 1.06f : 0.88f) + call);
            }
            if (vetSpeaks != vet && speaker != null)
            {
                vetSpeaks = vet;
                speaker.sprite = PanelIcons.FromTexture(Resources.Load<Texture2D>(vet ? SanctuaryBook.Vet : SanctuaryBook.Founder));
            }
            if (!now) { laid = null; return; }
            if (laid != land.Meal)
            {
                laid = land.Meal;
                for (int i = 0; i < plates.Count; i++)
                {
                    var plate = plates[i];
                    plate.food = i < laid.plates.Count ? laid.plates[i] : null;
                    plate.button.gameObject.SetActive(plate.food != null);
                    plate.used = false;
                    plate.shake = 0f;
                    if (plate.food == null) continue;
                    plate.icon.sprite = Food(plate.food.picture);
                    plate.name.text = plate.food.name;
                    if (Application.isPlaying) UiKit.Feel(plate.button).PopIn(0.05f + i * 0.05f);
                }
            }
            foreach (var plate in plates)
            {
                plate.shake = Mathf.Max(0f, plate.shake - dt);
                plate.icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(plate.shake * 40f) * Mathf.Min(1f, plate.shake * 4f));
                plate.icon.color = new Color(1f, 1f, 1f, plate.used ? 0.3f : 1f);
                plate.name.color = plate.used ? new Color(UiKit.Dim.r, UiKit.Dim.g, UiKit.Dim.b, 0.5f) : UiKit.Ink;
            }
        }

        /// <summary>A bowl in a bubble over everyone who would like her dinner, and a hoof over the one who waits for the vet.</summary>
        void Bubbles(Sanctuary land, SanctuaryView view)
        {
            int shown = 0;
            void Over(Sanctuary.Friend friend, float tall, bool hoof = false)
            {
                if (!hoof && friend.fed > 0f || friend == land.Near || friend.rubbed > 0f) return;
                var at = view.ToWindow(friend.at - new Vector2(0f, tall));
                // The vet is shown the way to her.
                if (hoof && land.Role == Role.Vet) at = new Vector2(Mathf.Clamp(at.x, 104f, Window.width - 34f), Mathf.Clamp(at.y, 124f, Window.height - 24f));
                if (at.x < 20f || at.y < 70f || at.x > Window.width - 20f || at.y > Window.height - 10f) return;
                if (shown == hungry.Count)
                {
                    var bubble = UiKit.Node("Hungry", window, 0, 0, 44, 52).gameObject.AddComponent<Image>();
                    bubble.sprite = QuestCues.Bubble();
                    bubble.raycastTarget = false;
                    UiKit.Pivot(bubble.rectTransform, 0.5f, 0f);
                    PanelIcons.Place(bubble.transform, Food("Food/dinner"), 7, 6, 30, Color.white).name = "Sign";
                    bubble.transform.SetSiblingIndex(0);
                    hungry.Add(bubble);
                }
                var node = hungry[shown++];
                var sign = node.transform.Find("Sign").GetComponent<Image>();
                var what = Food(hoof ? "Icons/vet-foot" : "Food/dinner");
                if (sign.sprite != what) sign.sprite = what;
                node.gameObject.SetActive(true);
                node.rectTransform.anchoredPosition = new Vector2(at.x, -at.y + 3f * Mathf.Sin(Time.time * 2.4f + friend.phase));
            }
            if (!view.Far && !land.AtWork)
            {
                if (land.Patient != null) Over(land.Patient, 108f * land.Patient.size, hoof: true);
                if (land.Role == Role.Carer)
                {
                    foreach (var friend in land.Friends) if (friend != land.Patient) Over(friend, 108f * friend.size);
                    Over(land.Self, 112f);
                }
            }
            for (int i = shown; i < hungry.Count; i++) hungry[i].gameObject.SetActive(false);
        }

        static Sprite MapIcon()
        {
            if (map != null) return map;
            var p = new Painter(new Rect(0, 0, 48, 44));
            Color ink = Painter.Hex("#4A2A20");
            Vector2[] Leaf(float x, float a, float b, float g) => new[] { new Vector2(x + g, a + g), new Vector2(x + 14f - g, b + g), new Vector2(x + 14f - g, b + 30f - g), new Vector2(x + g, a + 30f - g) };
            for (int i = 0; i < 3; i++)
            {
                float a = i % 2 == 0 ? 3f : 10f, b = i % 2 == 0 ? 10f : 3f;
                p.Polygon(ink, Leaf(3f + i * 14f, a, b, -1.6f));
                p.Polygon(Painter.Hex(i % 2 == 0 ? "#A9D65B" : "#7FB942"), Leaf(3f + i * 14f, a, b, 1.1f));
            }
            return map = p.ToSprite(1f);
        }

        public void SetBasket(bool on)
        {
            Basket = on;
            Paint();
            if (on) Say("Now drag over the grass. Tap the apple again when you are done.");
        }

        bool farOn;
        void Paint()
        {
            if (basketFace != null) basketFace.color = Basket ? UiKit.Go : Painter.Hex("#FFF4DC");
            if (farFace != null) farFace.color = farOn ? UiKit.Go : Painter.Hex("#FFF4DC");
        }

        /// <summary>The next line of the founder or the vet.</summary>
        public void Say(string text)
        {
            said = text ?? "";
            saidFor = 0f;
            if (line != null) line.text = said;
        }

        public void Show(string text, PopKind kind, Vector2? at) => words?.Show(new Pop { text = text, kind = kind, at = at });

        /// <summary>The land comes up out of the dark.</summary>
        public void Rise() => veilLeft = 1f;

        Sprite vetCalls;
        readonly Dictionary<string, Sprite> foods = new Dictionary<string, Sprite>();
        Sprite FaceFor(Deed deed, HomeThing snack, bool vet)
        {
            if (vet && deed == Deed.Call) return vetCalls != null ? vetCalls : vetCalls = PanelIcons.Portrait("vet-stand");
            if (deed == Deed.Pick && snack != null)
            {
                string food = SanctuaryBook.FoodOf(snack.picture);
                return Food(food);
            }
            if (faces.TryGetValue(deed, out var face)) return face;
            return faces[deed] = deed switch
            {
                Deed.Oink => null,   // her own calling face
                Deed.Rest => PanelIcons.Sow("sleepy"),
                Deed.Munch => PanelIcons.Apple(),
                Deed.Pull => PanelIcons.FromTexture(Resources.Load<Texture2D>("Food/carrot")),
                Deed.Roll => PanelIcons.FromTexture(Resources.Load<Texture2D>("Characters/pig-rolling")),
                Deed.Nuzzle => PanelIcons.Load("happy"),
                Deed.Road => PanelIcons.Portrait("farm-truck"),
                Deed.Feed or Deed.Serve => Food("Food/dinner"),
                Deed.Rub => PanelIcons.FromTexture(Resources.Load<Texture2D>("Characters/pig-rolling")),
                Deed.Call => PanelIcons.Portrait("carer-stand"),
                Deed.Treat => Food("Icons/vet-foot"),
                Deed.Listen => PanelIcons.Portrait("vet-stand"),
                _ => PanelIcons.Sow("happy"),
            };
        }

        public void Refresh(Sanctuary land, SanctuaryView view, float dt)
        {
            if (window == null) return;
            saidFor += dt;
            // What was said a while ago makes room for a word about where she is now, or for quiet.
            string hint = saidFor > HintAfter && !land.AtWork && land.Meal == null && !view.Far && !Basket ? land.Hint() : said;
            if (hint != shownLine && (hint ?? "") != line.text) { if (hint != null) { line.text = hint; hinted = 0f; } }
            shownLine = hint;
            hinted += dt;
            float popped = Mathf.Min(saidFor, hinted);
            quiet = Mathf.MoveTowards(quiet, hint == null ? 1f : 0f, dt * 6f);
            bubble.localScale = Vector3.one * (quiet > 0f ? 1f - quiet : popped < 0.3f ? Mathf.LerpUnclamped(0.8f, 1f, ButtonFeel.Back(Mathf.Clamp01(popped / 0.3f))) : 1f);
            line.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, Mathf.Clamp01(0.25f + popped * 4f));
            home.Set($"{land.Friends.Count} of {land.Pigs}", dt);
            act.Set(Sanctuary.Word(land.Offer), "", 1f, land.Offer == Deed.Oink || land.Offer == Deed.Nuzzle || land.Offer == Deed.Rub || land.Offer == Deed.Call || land.Offer == Deed.Listen ? Painter.Hex("#FF8FA3") : land.Offer == Deed.Serve && !land.Ready ? Painter.Hex("#E3C9A0") : UiKit.Go,
                land.Role == Role.Carer ? land.Care.busy <= 0f : land.Role == Role.Vet ? land.Doctor.busy <= 0f : land.Doing == Deed.None || land.DoingLeft < 0.3f, dt, FaceFor(land.Offer, land.Snack, land.Role == Role.Vet));
            if (farOn != view.Far) { farOn = view.Far; Paint(); }

            words.place = view.ToWindow;
            words.Tick(dt, land.You, view.Scale * 2.5f);
            var near = view.Far ? null : land.Growing ?? land.Near;
            friendName.enabled = near != null && near.name.Length > 0;
            if (near != null)
            {
                if (friendName.text != near.name) friendName.text = near.name;
                var at = view.ToWindow(near.at - new Vector2(0f, 122f * near.size));
                friendName.rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
            }
            Dine(land, dt);
            Bubbles(land, view);
            Names(land, view);
            veilLeft = Mathf.Max(0f, veilLeft - dt / 1.1f);
            veil.enabled = veilLeft > 0f;
            veil.color = new Color(0.16f, 0.1f, 0.07f, Mathf.SmoothStep(0f, 1f, veilLeft));
        }

        void Names(Sanctuary land, SanctuaryView view)
        {
            var places = view.Far ? land.Places() : null;
            int count = places?.Count ?? 0;
            while (names.Count < count)
            {
                var name = UiKit.Word(window, 0, 0, 170, 26, "", 17, Look.Gold, tilt: 0f);
                UiKit.Centre(name.rectTransform);
                name.transform.SetSiblingIndex(veil.transform.GetSiblingIndex());
                names.Add(name);
            }
            for (int i = 0; i < names.Count; i++)
            {
                names[i].enabled = i < count;
                if (i >= count) continue;
                if (names[i].text != places[i].name) names[i].text = places[i].name;
                var at = view.ToWindow(places[i].sign);
                names[i].rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(at.x, 50f, Window.width - 50f), -at.y);
            }
        }

        public void Clear()
        {
            words?.Clear();
            Basket = false;
            veilLeft = 0f;
            Steering.Release(touch);
            Paint();
        }

        /// <summary>A point of the screen in the window's units; null when it is outside it.</summary>
        internal Vector2? InWindow(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, finger.position, finger.pressEventCamera, out var at);
            var point = new Vector2(at.x, -at.y);
            return point.x < 0f || point.y < 0f || point.x > Window.width || point.y > Window.height ? null : point;
        }
    }

    /// <summary>The apple button: a tap takes the basket up or puts it down, a drag from it scatters apples straight away.</summary>
    public class AppleBasket : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
    {
        public SanctuaryHud hud;
        bool scattered;

        public void OnPointerDown(PointerEventData _) => scattered = false;
        public void OnInitializePotentialDrag(PointerEventData finger) => finger.useDragThreshold = true;
        public void OnDrag(PointerEventData finger)
        {
            if (!(hud.InWindow(finger) is Vector2 at)) return;
            scattered = true;
            hud.scattered(at);
        }
        public void OnPointerUp(PointerEventData _) { }
        public void OnPointerClick(PointerEventData _) { if (!scattered) hud.SetBasket(!hud.Basket); }
    }

    /// <summary>Fingers on the land: a tap sends her there, a drag looks round (or scatters apples), two fingers zoom.</summary>
    public class LandTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        const float Tap = 12f;

        public SanctuaryHud hud;
        readonly Dictionary<int, Vector2> fingers = new Dictionary<int, Vector2>();
        Vector2 start;
        bool moved;
        float apart;

        Vector2 At(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, finger.position, finger.pressEventCamera, out var at);
            return new Vector2(at.x, -at.y);
        }

        float Apart()
        {
            Vector2? one = null;
            foreach (var at in fingers.Values)
            {
                if (one is Vector2 first) return Mathf.Max(1f, (at - first).magnitude);
                one = at;
            }
            return 1f;
        }

        public void OnPointerDown(PointerEventData finger)
        {
            fingers[finger.pointerId] = At(finger);
            if (fingers.Count == 1)
            {
                start = At(finger);
                moved = false;
                if (hud.Basket) hud.scattered(start);
            }
            else { moved = true; apart = Apart(); }
        }

        public void OnInitializePotentialDrag(PointerEventData finger) => finger.useDragThreshold = false;

        public void OnDrag(PointerEventData finger)
        {
            if (!fingers.TryGetValue(finger.pointerId, out var before)) return;
            var at = At(finger);
            fingers[finger.pointerId] = at;
            if (fingers.Count > 1)
            {
                float now = Apart();
                hud.zoomed(now / apart);
                apart = now;
                return;
            }
            if (hud.Basket) { if (hud.InWindow(finger) != null) hud.scattered(at); return; }
            if (!moved && (at - start).magnitude < Tap) return;
            hud.panned(moved ? at - before : at - start);
            moved = true;
        }

        public void OnPointerUp(PointerEventData finger)
        {
            if (!fingers.Remove(finger.pointerId)) return;
            if (fingers.Count > 0) return;
            hud.released();
            if (!moved && !hud.Basket) hud.tapped(At(finger));
        }

        public void OnScroll(PointerEventData wheel)
        {
            if (wheel.scrollDelta.y != 0f) hud.zoomed(wheel.scrollDelta.y > 0f ? 1.12f : 1f / 1.12f);
        }

        void OnDisable() => fingers.Clear();
    }
}
