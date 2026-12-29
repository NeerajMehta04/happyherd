using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// Where a thumb, a finger or the mouse sends her: the joystick and dragging on the field share it. One finger
    /// walks her at a time, the first one down, so two never pull her two ways; the others are free for the Oink.
    /// </summary>
    public class Steering
    {
        /// <summary>How far a thumb pushes for full speed, in interface units.</summary>
        public const float Reach = 69f;
        const float Dead = 9f, Slowest = 0.35f;

        object holder;
        int finger;

        /// <summary>The way she walks, y down: 0 to 1 long, or a whole step on each axis when dragged with a mouse.</summary>
        public Vector2 Direction { get; private set; }
        /// <summary>How far the stick leans, y down, 0 to 1 long.</summary>
        public Vector2 Lean { get; private set; }

        public bool Holds(object who, int id) => holder == who && finger == id;

        public bool Take(object who, int id)
        {
            if (holder != null) return false;
            holder = who;
            finger = id;
            Direction = Lean = Vector2.zero;
            return true;
        }

        public void Point(Vector2 direction, Vector2 lean)
        {
            Direction = direction;
            Lean = Vector2.ClampMagnitude(lean, 1f);
        }

        /// <summary>The finger is up, or what it held is gone from the screen.</summary>
        public void Release(object who)
        {
            if (holder != who) return;
            holder = null;
            Direction = Lean = Vector2.zero;
        }

        /// <summary>The way to walk for a push of so many units: a small one is a slow walk, a full one full speed.</summary>
        public static Vector2 Push(Vector2 push)
        {
            float far = push.magnitude;
            if (far < Dead) return Vector2.zero;
            return push / far * Mathf.Min(1f, Slowest + (1f - Slowest) * (far - Dead) / (Reach - Dead - 7f));
        }

        /// <summary>The way to walk for a drag with the mouse, as in the web game: a whole step on each axis past the dead zone.</summary>
        public static Vector2 Steps(Vector2 drag, float dead) =>
            new Vector2(drag.x < -dead ? -1f : drag.x > dead ? 1f : 0f, drag.y < -dead ? -1f : drag.y > dead ? 1f : 0f);
    }

    /// <summary>
    /// The joystick under the left thumb. It stays where it is, but takes a thumb anywhere in the area round it, and
    /// follows it wherever it slides. Its knob is her snout; it leans too when she is led over the field.
    /// </summary>
    public class Joystick : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        const float KnobSize = 0.5f;

        Steering steering;
        RectTransform area, knob;
        Vector2 middle;
        float travel;
        bool held;

        /// <param name="middle">The middle of the ring, from the area's top-left.</param>
        /// <param name="across">How wide the ring is.</param>
        public static Joystick Make(Transform parent, Rect area, Vector2 middle, float across, Steering steering)
        {
            var node = UiKit.Node("Stick", parent, area.x, area.y, area.width, area.height);
            // Seen by the finger, not by the eye.
            node.gameObject.AddComponent<Image>().color = Color.clear;
            var stick = node.gameObject.AddComponent<Joystick>();
            stick.steering = steering;
            stick.area = node;
            stick.middle = middle;
            float side = across * KnobSize;
            stick.travel = across * 0.34f;
            Picture(node, "Ring", ThumbArt.Ring, middle, across);
            stick.knob = Picture(node, "Snout", ThumbArt.Snout, middle, side);
            return stick;
        }

        static RectTransform Picture(Transform parent, string name, Sprite sprite, Vector2 middle, float side)
        {
            var image = UiKit.Node(name, parent, middle.x - side / 2f, middle.y - side / 2f, side, side).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return UiKit.Centre(image.rectTransform);
        }

        /// <summary>Where a finger is from the middle of the ring, in units, y down.</summary>
        Vector2 From(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, finger.position, finger.pressEventCamera, out var at);
            return new Vector2(at.x - middle.x, -at.y - middle.y);
        }

        public void OnPointerDown(PointerEventData finger)
        {
            if (!steering.Take(this, finger.pointerId)) return;
            held = true;
            Lead(finger);
        }

        public void OnInitializePotentialDrag(PointerEventData finger) => finger.useDragThreshold = false;

        public void OnDrag(PointerEventData finger)
        {
            if (steering.Holds(this, finger.pointerId)) Lead(finger);
        }

        public void OnPointerUp(PointerEventData finger)
        {
            if (steering.Holds(this, finger.pointerId)) LetGo();
        }

        void Lead(PointerEventData finger)
        {
            var push = From(finger);
            steering.Point(Steering.Push(push), push / Steering.Reach);
        }

        /// <summary>The thumb is up, or the stick makes way for another as the phone is turned.</summary>
        public void LetGo()
        {
            held = false;
            steering?.Release(this);
        }

        void OnDisable() => LetGo();

        void Update() => Settle(Time.unscaledDeltaTime);

        /// <summary>The snout follows the thumb at once and springs home when it is let go.</summary>
        public void Settle(float dt)
        {
            var to = middle + steering.Lean * travel;
            var home = new Vector2(to.x, -to.y);
            knob.anchoredPosition = held ? home : Vector2.MoveTowards(knob.anchoredPosition, home, dt * 900f);
            knob.localScale = Vector3.one * Mathf.MoveTowards(knob.localScale.x, held ? 1.08f : 1f, dt);
        }
    }

    /// <summary>
    /// The window behind the panels: a drag that starts anywhere on it leads her, as in the web game, and two quick taps
    /// on the field are an Oink. A finger gives slow and full speed like the stick; the mouse steers as it always did.
    /// </summary>
    public class FieldTouch : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        const float TapSeconds = 0.3f, TapReach = 14f;

        public Steering steering;
        public System.Action doubleTapped;
        /// <summary>The field, in this node's units from its top-left.</summary>
        public Rect field;
        /// <summary>How far the mouse must be dragged to steer, in the same units.</summary>
        public float mouseDead = 12f;
        /// <summary>How big one unit of the thumbs' controls is in this node's.</summary>
        public float grain = 1f;

        Vector2 start;
        float lastTap = -1f;

        Vector2 At(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, finger.position, finger.pressEventCamera, out var at);
            return new Vector2(at.x, -at.y);
        }

        static bool ByMouse(PointerEventData finger) => finger is ExtendedPointerEventData kind && kind.pointerType == UIPointerType.MouseOrPen;

        public void OnPointerDown(PointerEventData finger)
        {
            if (steering.Take(this, finger.pointerId)) start = At(finger);
        }

        public void OnInitializePotentialDrag(PointerEventData finger) => finger.useDragThreshold = false;

        public void OnDrag(PointerEventData finger)
        {
            if (!steering.Holds(this, finger.pointerId)) return;
            var drag = At(finger) - start;
            if (ByMouse(finger))
            {
                var steps = Steering.Steps(drag, mouseDead);
                steering.Point(steps, steps);
                return;
            }
            float reach = Steering.Reach * grain;
            // The start follows a finger that goes far, so turning back takes no long way.
            if (drag.magnitude > reach) start += drag * (1f - reach / drag.magnitude);
            steering.Point(Steering.Push(drag / grain), drag / reach);
        }

        public void OnPointerUp(PointerEventData finger)
        {
            if (steering.Holds(this, finger.pointerId)) steering.Release(this);
            // Another finger may tap while the first one leads her.
            bool tap = field.Contains(At(finger)) && (At(finger) - Pressed(finger)).magnitude < TapReach * grain;
            bool twice = tap && Time.unscaledTime - lastTap < TapSeconds;
            lastTap = tap && !twice ? Time.unscaledTime : -1f;
            if (twice) doubleTapped?.Invoke();
        }

        Vector2 Pressed(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, finger.pressPosition, finger.pressEventCamera, out var at);
            return new Vector2(at.x, -at.y);
        }

        void OnDisable() => steering?.Release(this);
    }

    /// <summary>The pieces under the thumbs, painted in code: the stick's ring, and her snout as its knob.</summary>
    public static class ThumbArt
    {
        static Sprite ring, snout;
        static readonly Color Ink = Painter.Hex("#4A2A20");

        public static Sprite Ring => ring != null ? ring : ring = PaintRing();
        public static Sprite Snout => snout != null ? snout : snout = PaintSnout();

        static Sprite PaintRing()
        {
            var p = new Painter(new Rect(-75, -75, 150, 150));
            p.Circle(0, 0, 74, Ink);
            p.Circle(0, 0, 70, Painter.Hex("#8A5637"));
            p.Circle(0, -3, 67, Painter.Hex("#C9925F"));
            p.Circle(0, 0, 46, Painter.Hex("#8E5A38"));
            p.Circle(0, 3, 43, Painter.Hex("#A56D43"));
            foreach (var way in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                var side = new Vector2(way.y, -way.x);
                p.Triangle(way * 64f, way * 52f + side * 9f, way * 52f - side * 9f, Painter.Hex("#FFF1D2"));
            }
            return p.ToSprite(1f);
        }

        static Sprite PaintSnout()
        {
            var p = new Painter(new Rect(-34, -34, 68, 68));
            p.Ellipse(0, 4, 32, 28, Ink);
            p.Ellipse(0, 0, 32, 28, Ink);
            p.Ellipse(0, 0, 28, 24, Painter.Hex("#F59BA6"));
            p.Ellipse(0, -9, 20, 9, Painter.Hex("#FFC4C9"));
            p.Ellipse(-9.5f, 3, 5, 8, Painter.Hex("#9C4350"));
            p.Ellipse(9.5f, 3, 5, 8, Painter.Hex("#9C4350"));
            return p.ToSprite(1f);
        }
    }
}
