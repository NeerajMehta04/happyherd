using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws the farrowing crate around the sow and the pen where her piglets nurse.</summary>
    public class CrateView : MonoBehaviour
    {
        const int Piglets = 3;

        SpriteRenderer bars;
        readonly Transform[] piglets = new Transform[Piglets];
        readonly Vector2[] home = { new Vector2(66, 4), new Vector2(84, -4), new Vector2(76, 14) };
        float fieldSize;

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;
            HappyHerdGame.Make("Floor", PlaceholderArt.CrateFloor(ppu), 10, transform);
            var piglet = CharacterArt.Load("piglet", 23f, 11f) ?? PlaceholderArt.Piglet(ppu);
            for (int i = 0; i < Piglets; i++) piglets[i] = HappyHerdGame.Make("Piglet", piglet, 20, transform);
            bars = HappyHerdGame.Make("Bars", PlaceholderArt.CrateBars(ppu), 31, transform).GetComponent<SpriteRenderer>();
            gameObject.SetActive(false);
        }

        public void Sync(HerdSim sim)
        {
            bool shut = sim.CrateStage != CrateStage.None;
            gameObject.SetActive(shut);
            if (!shut) return;

            bool ready = sim.CrateStage == CrateStage.Weaned;
            // The piglet pen goes on whichever side has room.
            transform.localScale = new Vector3(sim.CratePosition.x < fieldSize / 2f ? 1f : -1f, 1f, 1f);
            // Once weaned the crate rattles and glows, asking for an Oink Blast.
            var rattle = ready ? new Vector2(Mathf.Sin(Time.time * 40f) * 1.2f, 0f) : Vector2.zero;
            transform.position = HappyHerdGame.ToWorld(sim.CratePosition + rattle, fieldSize);
            bars.color = ready ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : Color.white;

            for (int i = 0; i < Piglets; i++)
            {
                float bob = Mathf.Sin(Time.time * 6f + i * 2f) * 1.2f;
                piglets[i].localPosition = new Vector3(home[i].x, -(home[i].y + bob), 0f) / HappyHerdGame.PixelsPerUnit;
            }
        }
    }
}
