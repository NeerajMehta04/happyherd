using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HappyHerd.Tests
{
    /// <summary>The joystick, dragging on the field and the round Oink: one finger walks her, another is free to call.</summary>
    public class SteeringTests
    {
        GameObject root;
        Hud hud;
        int oinks;

        [SetUp]
        public void SetUp()
        {
            oinks = 0;
            root = new GameObject("Interface", typeof(Canvas));
            hud = UiKit.Node("HUD", root.transform, 0, 0, 0, 0).gameObject.AddComponent<Hud>();
            hud.Init(() => oinks++, () => { });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        T Piece<T>() where T : Component => hud.GetComponentInChildren<T>();

        /// <summary>A finger so many units from a piece's top-left, y down.</summary>
        static ExtendedPointerEventData Finger(int id, Component on, Vector2 at, UIPointerType kind = UIPointerType.Touch)
        {
            var spot = RectTransformUtility.WorldToScreenPoint(null, on.transform.TransformPoint(new Vector3(at.x, -at.y)));
            return new ExtendedPointerEventData(null) { pointerId = id, position = spot, pressPosition = spot, pointerType = kind };
        }

        static void Move(PointerEventData finger, Component on, Vector2 at) =>
            finger.position = RectTransformUtility.WorldToScreenPoint(null, on.transform.TransformPoint(new Vector3(at.x, -at.y)));

        Vector2 Middle(Joystick stick)
        {
            var ring = (RectTransform)stick.transform.Find("Ring");
            return new Vector2(ring.anchoredPosition.x, -ring.anchoredPosition.y);   // turned about its middle
        }

        [Test]
        public void ASmallPushIsASlowWalkAndAFullOneIsFullSpeed()
        {
            Assert.AreEqual(Vector2.zero, Steering.Push(new Vector2(5, 0)), "a thumb at rest");
            Assert.AreEqual(0.4f, Steering.Push(new Vector2(12, 0)).magnitude, 0.06f);
            Assert.AreEqual(1f, Steering.Push(new Vector2(0, -Steering.Reach)).magnitude, 0.001f);
            Assert.AreEqual(1f, Steering.Push(new Vector2(300, 300)).magnitude, 0.001f, "never faster than she is");
            Assert.Greater(Steering.Push(new Vector2(0, 40)).y, 0f, "y down, like the field");
        }

        [Test]
        public void TheStickGoesAnyWayAtTheSameSpeedAsTheKeys()
        {
            Assert.AreEqual(new Vector2(0.6f, 0.8f), HerdSim.Pace(new Vector2(0.6f, 0.8f)), "already as long as it should be");
            Assert.AreEqual(0.707f, HerdSim.Pace(new Vector2(1, 1)).x, 0.0001f);
            Assert.AreEqual(new Vector2(-1, 0), HerdSim.Pace(new Vector2(-1, 0)));
        }

        [TestCase(1170, 2370)]
        [TestCase(1080, 1920)]
        [TestCase(2200, 1115)]
        public void AThumbLeadsHerWithTheStickWhereverItSlides(int width, int height)
        {
            hud.Apply(ScreenLayout.For(width, height, true));
            var stick = Piece<Joystick>();
            var middle = Middle(stick);
            var finger = Finger(1, stick, middle);
            stick.OnPointerDown(finger);
            Assert.AreEqual(Vector2.zero, hud.Steering.Direction);
            Move(finger, stick, middle + new Vector2(69, 0));
            stick.OnDrag(finger);
            Assert.AreEqual(1f, hud.Steering.Direction.x, 0.01f);
            Move(finger, stick, middle + new Vector2(-500, 0));   // far off the ring
            stick.OnDrag(finger);
            Assert.AreEqual(-1f, hud.Steering.Direction.x, 0.01f);
            stick.Settle(0.1f);
            Assert.Less(((RectTransform)stick.transform.Find("Snout")).anchoredPosition.x, middle.x - 30f, "the snout leans that way");
            stick.OnPointerUp(finger);
            Assert.AreEqual(Vector2.zero, hud.Steering.Direction, "she stops when it lets go");
        }

        [Test]
        public void AThumbBesideTheRingCounts()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            var stick = Piece<Joystick>();
            stick.OnPointerDown(Finger(1, stick, new Vector2(Middle(stick).x + 170f, Middle(stick).y)));
            Assert.AreEqual(1f, hud.Steering.Direction.x, 0.02f);
        }

        [Test]
        public void TheFieldCanStillBeDraggedAndTheFirstFingerLeads()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            var field = Piece<FieldTouch>();
            var stick = Piece<Joystick>();
            var at = field.field.center;
            var one = Finger(1, field, at);
            field.OnPointerDown(one);
            Move(one, field, at + new Vector2(0, 80));
            field.OnDrag(one);
            Assert.AreEqual(1f, hud.Steering.Direction.y, 0.01f);
            Assert.Greater(hud.Steering.Lean.y, 0.9f, "the stick leans with it");
            stick.OnPointerDown(Finger(2, stick, Middle(stick) + new Vector2(60, 0)));
            Assert.AreEqual(0f, hud.Steering.Direction.x, 0.01f, "a second finger doesn't pull her away");
            stick.OnPointerUp(Finger(2, stick, Middle(stick)));
            Assert.AreEqual(1f, hud.Steering.Direction.y, 0.01f);
            // Back the other way without going all the way back.
            Move(one, field, at + new Vector2(0, 200));
            field.OnDrag(one);
            Move(one, field, at + new Vector2(0, 60));
            field.OnDrag(one);
            Assert.Less(hud.Steering.Direction.y, -0.9f);
            field.OnPointerUp(one);
            Assert.AreEqual(Vector2.zero, hud.Steering.Direction);
        }

        [Test]
        public void TheMouseSteersAsItAlwaysDid()
        {
            hud.Apply(ScreenLayout.For(1920, 1080));
            Assert.IsNull(Piece<Joystick>(), "no stick on a computer");
            var field = Piece<FieldTouch>();
            var mouse = Finger(-1, field, field.field.center, UIPointerType.MouseOrPen);
            field.OnPointerDown(mouse);
            Move(mouse, field, field.field.center + new Vector2(field.mouseDead * 0.9f, 0));
            field.OnDrag(mouse);
            Assert.AreEqual(Vector2.zero, hud.Steering.Direction);
            Move(mouse, field, field.field.center + new Vector2(field.mouseDead * 1.2f, -200));
            field.OnDrag(mouse);
            Assert.AreEqual(new Vector2(1, -1), hud.Steering.Direction);
        }

        [Test]
        public void TwoQuickTapsOnTheFieldAreAnOinkEvenWhileAThumbLeadsHer()
        {
            hud.Apply(ScreenLayout.For(1170, 2370));
            var stick = Piece<Joystick>();
            stick.OnPointerDown(Finger(1, stick, Middle(stick) + new Vector2(60, 0)));
            var field = Piece<FieldTouch>();
            void Tap(Vector2 at)
            {
                var finger = Finger(2, field, at);
                field.OnPointerDown(finger);
                field.OnPointerUp(finger);
            }
            Tap(field.field.center);
            Assert.AreEqual(0, oinks);
            Tap(field.field.center);
            Assert.AreEqual(1, oinks);
            Assert.Greater(hud.Steering.Direction.x, 0.5f, "and she walks on");
            Tap(new Vector2(field.field.center.x, 2f));
            Tap(new Vector2(field.field.center.x, 2f));
            Assert.AreEqual(1, oinks, "only on the field");
        }

        [TestCase(1170, 2370)]
        [TestCase(2200, 1115)]
        public void TheRoundOinkCallsAsTheFingerComesDown(int width, int height)
        {
            hud.Apply(ScreenLayout.For(width, height, true));
            var button = hud.GetComponentsInChildren<Button>().First(b => b.name == "Oink");
            void Press() { foreach (var part in button.GetComponents<IPointerDownHandler>()) part.OnPointerDown(new PointerEventData(null)); }
            Press();
            Assert.AreEqual(1, oinks);
            button.onClick.Invoke();
            Assert.AreEqual(1, oinks, "once for each touch");
            button.interactable = false;
            Press();
            Assert.AreEqual(1, oinks, "not while it recharges");
        }

        [Test]
        public void TurningThePhoneLetsGo()
        {
            hud.Apply(ScreenLayout.For(1170, 2370, true));
            var stick = Piece<Joystick>();
            stick.OnPointerDown(Finger(1, stick, Middle(stick) + new Vector2(60, 0)));
            Assert.AreNotEqual(Vector2.zero, hud.Steering.Direction);
            stick.LetGo();
            Assert.AreEqual(Vector2.zero, hud.Steering.Direction);
            hud.Apply(ScreenLayout.For(2370, 1170, true));
            Assert.AreEqual(1, hud.GetComponentsInChildren<Joystick>().Length);
        }

        [TestCase(1170, 2370)]
        [TestCase(1080, 1920)]
        [TestCase(1000, 1001)]
        [TestCase(2200, 1115)]
        [TestCase(1334, 750)]
        [TestCase(2340, 1080)]
        [TestCase(2048, 1536)]
        public void TheThumbsHaveRoomAndNothingLiesOnTheField(int width, int height)
        {
            var layout = ScreenLayout.For(width, height, true);
            Assert.IsTrue(layout.thumbs);
            hud.Apply(layout);
            var window = new Rect(-1, -1, layout.size.x + 2, layout.size.y + 2);
            foreach (var rect in new[] { layout.field, layout.first, layout.second, layout.news })
                Assert.IsTrue(window.Contains(rect.min) && window.Contains(rect.max), rect.ToString());
            Assert.IsFalse(layout.news.Overlaps(layout.field));
            Rect Of(Component piece)
            {
                var corners = new Vector3[4];
                ((RectTransform)piece.transform).GetWorldCorners(corners);
                Vector2 low = hud.transform.InverseTransformPoint(corners[0]), high = hud.transform.InverseTransformPoint(corners[2]);
                return new Rect(low.x, -high.y, high.x - low.x, high.y - low.y);
            }
            var stick = Of(Piece<Joystick>());
            var ring = Of(Piece<Joystick>().transform.Find("Ring"));
            var oink = Of(hud.GetComponentsInChildren<Button>().First(b => b.name == "Oink"));
            var pause = Of(hud.GetComponentsInChildren<Button>().First(b => b.name == "Button"));
            var card = Of(hud.GetComponentsInChildren<RectTransform>().First(r => r.name == "Card"));
            Assert.IsFalse(stick.Overlaps(oink), "the stick's area ends before the Oink");
            foreach (var (name, piece) in new[] { ("stick", stick), ("ring", ring), ("oink", oink), ("pause", pause), ("card", card) })
            {
                Assert.IsFalse(piece.Overlaps(layout.field), name + " " + piece + " lies on the field " + layout.field);
                Assert.IsTrue(window.Contains(piece.min) && window.Contains(piece.max), name + " " + piece);
            }
            Assert.IsFalse(card.Overlaps(oink) || card.Overlaps(stick) || card.Overlaps(pause));
            if (!layout.portrait) Assert.IsFalse(layout.news.Overlaps(pause) || layout.news.Overlaps(card));
            // Big enough for a thumb: on a phone about a third of its short side.
            Assert.GreaterOrEqual(ring.width, 190f * layout.panelScale);
        }
    }
}
