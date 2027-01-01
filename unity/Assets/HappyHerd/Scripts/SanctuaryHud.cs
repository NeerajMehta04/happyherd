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
        Image veil;
        float veilLeft;
        ScreenLayout built;
        string said = "";
        float saidFor;
        static Sprite map;
        readonly Dictionary<Deed, Sprite> faces = new Dictionary<Deed, Sprite>();

        public Steering Steering { get; } = new Steering();
        /// <summary>The land's part of the screen, in interface units from the top-left.</summary>
        public Rect Window { get; private set; }
        /// <summary>A drag over the land scatters apples.</summary>
        public bool Basket { get; private set; }

        public Action pressed, far, menu;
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
                Founder(middle, 4, 10, 64);
                line = UiKit.Label(middle, 82, 10, wide - 92, 66, "", 19, UiKit.Ink, TextAnchor.MiddleLeft, true);
                const float top = 80f;
                float room = high - top, across = Mathf.Min(204f, room - 8f), y = Mathf.Max(across / 2f + 2f, room * 0.47f);
                Joystick.Make(middle, new Rect(0, top, 236, room), new Vector2(118, y), across, Steering);
                act = new OinkButton(middle, new Vector2(422, top + y), 176f, () => pressed());
                Basketry(middle, new Vector2(286, top + y - 44f), 74f);
                FarButton(middle, new Vector2(286, top + y + 44f), 74f);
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
                UiKit.Sheet("Card", left, 10, 78, wide, 178, UiKit.Tray);
                Founder(left, 22, 90, 62);
                line = UiKit.Label(left, 24, 160, wide - 28, 88, "", 18, UiKit.Ink, TextAnchor.UpperLeft, true);
                float across = Mathf.Min(230f, high - 276f), y = Mathf.Max(268f + across / 2f, high - across / 2f - 26f);
                if (layout.thumbs) Joystick.Make(left, new Rect(0, 264, Column, high - 264f), new Vector2(Column / 2f, y - 264f), across, Steering);
                home = new Chip(right, 10, 14, 206, "Friends home", PanelIcons.Heart(), 19, Painter.Hex("#F0507A"));
                Pause(right, 226, 12);
                Basketry(right, new Vector2(86, 130), 92f);
                FarButton(right, new Vector2(204, 130), 92f);
                act = new OinkButton(right, new Vector2(Column / 2f, layout.thumbs ? y : 320f), 186f, () => pressed());
                if (!layout.thumbs) UiKit.Label(right, 20, 440, wide - 20, 100, "Arrow keys: walk\nSpace: the big button\nB: apples · M: the whole land", 14, UiKit.Dim, TextAnchor.UpperCenter);
            }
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

        /// <summary>Her face in a round frame.</summary>
        static void Founder(Transform parent, float x, float y, float side)
        {
            var ring = UiKit.Node("Founder", parent, x, y, side, side).gameObject.AddComponent<Image>();
            ring.sprite = Round();
            ring.raycastTarget = false;
            ring.gameObject.AddComponent<Mask>();
            var texture = Resources.Load<Texture2D>("Characters/sanctuary-founder");
            if (texture == null) return;
            // Her head is the upper half of the picture.
            float wide = side * 1.12f, high = wide * texture.height / texture.width;
            var face = UiKit.Node("Face", ring.transform, (side - wide) / 2f, 2f, wide, high).gameObject.AddComponent<Image>();
            face.sprite = PanelIcons.FromTexture(texture);
            face.raycastTarget = false;
            face.maskable = true;
            var edge = UiKit.Node("Edge", parent, x - 2, y - 2, side + 4, side + 4).gameObject.AddComponent<Image>();
            edge.sprite = Edge();
            edge.raycastTarget = false;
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

        /// <summary>The founder's next line; it stays until she says another.</summary>
        public void Say(string text)
        {
            said = text ?? "";
            saidFor = 0f;
            if (line != null) line.text = said;
        }

        public void Show(string text, PopKind kind, Vector2? at) => words?.Show(new Pop { text = text, kind = kind, at = at });

        /// <summary>The land comes up out of the dark.</summary>
        public void Rise() => veilLeft = 1f;

        readonly Dictionary<string, Sprite> foods = new Dictionary<string, Sprite>();
        Sprite FaceFor(Deed deed, HomeThing snack)
        {
            if (deed == Deed.Pick && snack != null)
            {
                string food = SanctuaryBook.FoodOf(snack.picture);
                if (!foods.TryGetValue(food, out var shown)) foods[food] = shown = PanelIcons.FromTexture(Resources.Load<Texture2D>(food));
                return shown;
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
                _ => PanelIcons.Sow("happy"),
            };
        }

        public void Refresh(Sanctuary land, SanctuaryView view, float dt)
        {
            if (window == null) return;
            saidFor += dt;
            line.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, Mathf.Clamp01(0.25f + saidFor * 4f));
            home.Set($"{land.Friends.Count} of {land.Pigs}", dt);
            act.Set(Sanctuary.Word(land.Offer), "", 1f, land.Offer == Deed.Oink || land.Offer == Deed.Nuzzle ? Painter.Hex("#FF8FA3") : UiKit.Go, land.Doing == Deed.None || land.DoingLeft < 0.3f, dt, FaceFor(land.Offer, land.Snack));
            if (farOn != view.Far) { farOn = view.Far; Paint(); }

            words.place = view.ToWindow;
            words.Tick(dt, land.Her, view.Scale * 2.5f);
            var near = view.Far ? null : land.Growing ?? land.Near;
            friendName.enabled = near != null;
            if (near != null)
            {
                if (friendName.text != near.name) friendName.text = near.name;
                var at = view.ToWindow(near.at - new Vector2(0f, 122f * near.size));
                friendName.rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
            }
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
