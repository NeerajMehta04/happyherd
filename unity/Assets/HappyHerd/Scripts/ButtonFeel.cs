using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// A button that feels like a thing: it squashes under the finger and springs back, and can pop up as its page
    /// opens. Only its face moves; the part that takes the press stays where it is.
    /// </summary>
    public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float PopSeconds = 0.28f;

        public RectTransform face;
        /// <summary>Asks for a press: 1 is its own size.</summary>
        public float Swell { get; set; } = 1f;

        Vector2 home;
        float pressed, press, speed, popped = PopSeconds;

        public static ButtonFeel On(GameObject button, RectTransform face)
        {
            var feel = button.AddComponent<ButtonFeel>();
            feel.face = face;
            feel.home = face.anchoredPosition;
            return feel;
        }

        /// <summary>Pops up after <paramref name="delay"/> seconds.</summary>
        public void PopIn(float delay)
        {
            popped = -delay;
            face.localScale = Vector3.zero;
        }

        public void OnPointerDown(PointerEventData _)
        {
            var button = GetComponent<Button>();
            if (button == null || button.interactable) pressed = 1f;
        }

        public void OnPointerUp(PointerEventData _) => pressed = 0f;
        public void OnPointerExit(PointerEventData _) => pressed = 0f;

        /// <summary>From nothing to its size, a little past it and back (0 to 1 in, about 0 to 1 out).</summary>
        public static float Back(float t, float past = 2.2f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * ((past + 1f) * t + past);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            speed += ((pressed - press) * 900f - speed * 26f) * dt;
            press += speed * dt;
            popped = Mathf.Min(PopSeconds, popped + dt);
            float grown = popped >= PopSeconds ? 1f : Back(popped / PopSeconds);
            var scale = new Vector3((1f + 0.035f * press) * grown * Swell, (1f - 0.12f * press) * grown * Swell, 1f);
            if (face.localScale != scale) face.localScale = scale;
            var at = home - new Vector2(0f, 2.5f * press);
            if (face.anchoredPosition != at) face.anchoredPosition = at;
        }
    }
}
