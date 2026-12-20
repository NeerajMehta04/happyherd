using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws the mud wallows and the hay pile.</summary>
    public class TerrainViews : MonoBehaviour
    {
        float fieldSize, hayRadius;
        Transform hayRoot;
        SpriteRenderer hayBack, hayFront;

        public void Init(GameConfig config)
        {
            fieldSize = config.fieldSize;
            hayRadius = config.hayRadius;
            float ppu = HappyHerdGame.PixelsPerUnit;
            var mud = NatureArt.Mud(config.mudRadius, ppu);
            foreach (var spot in config.mudSpots)
                HappyHerdGame.Make("Mud", mud, 1, transform).position = HappyHerdGame.ToWorld(spot, fieldSize);

            hayRoot = new GameObject("Hay").transform;
            hayRoot.SetParent(transform, false);
            hayBack = HappyHerdGame.Make("Hay Back", NatureArt.HayBack(hayRadius, ppu), 5, hayRoot).GetComponent<SpriteRenderer>();
            hayFront = HappyHerdGame.Make("Hay Front", NatureArt.HayFront(hayRadius, ppu), 32, hayRoot).GetComponent<SpriteRenderer>();
            hayRoot.gameObject.SetActive(false);
        }

        public void Sync(HerdSim sim)
        {
            var hay = sim.Hay;
            hayRoot.gameObject.SetActive(hay != null);
            if (hay == null) return;

            hayRoot.position = HappyHerdGame.ToWorld(hay.position, fieldSize);
            // Pops up when it appears, and blinks for the last few seconds.
            float pop = Mathf.Clamp01(hay.age / 0.3f);
            hayRoot.localScale = Vector3.one * (0.4f + 0.6f * (1f - Mathf.Pow(1f - pop, 3f)));
            bool blink = hay.timeLeft < 4f && Mathf.Sin(Time.time * 14f) < 0f;
            var color = new Color(1f, 1f, 1f, blink ? 0.45f : 1f);
            hayBack.color = hayFront.color = color;

            // Walking past below it, she is in front; inside or above it, the tuft covers her.
            bool below = sim.PlayerPosition.y > hay.position.y + hayRadius * 0.55f;
            hayFront.sortingOrder = below ? 5 : 32;
        }
    }
}
