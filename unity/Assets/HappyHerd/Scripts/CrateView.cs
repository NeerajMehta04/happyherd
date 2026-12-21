using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the farrowing crate. With the pictures, each one shows the crate, the sow and her piglets together,
    /// and they are swapped to make her breathe, blink and shove. Without them the crate is painted around her.
    /// </summary>
    public class CrateView : MonoBehaviour
    {
        const int Piglets = 3;

        // In the order Frame() numbers them.
        public static readonly string[] Pictures =
        {
            "crate-nursing", "crate-wriggle", "crate-breath", "crate-breath-wriggle", "crate-blink", "crate-sitting", "crate-shove",
        };
        const float PictureWidth = 120f, PictureHeight = 80f;   // field pixels

        SpriteRenderer bars, picture;
        Sprite[] frames;

        /// <summary>True when the crate is drawn from pictures, which include the sow.</summary>
        public bool Drawn => frames != null;

        /// <summary>Which picture to show. Nursing: piglets wriggle, she breathes and now and then shuts her eyes.
        /// Weaned: she sits, then shoves at the bars.</summary>
        public static int Frame(CrateStage stage, float seconds)
        {
            if (stage == CrateStage.Weaned) return seconds % 1.2f < 0.75f ? 5 : 6;
            float blink = seconds % 5f;
            if (blink >= 3.8f && blink < 4.6f) return 4;
            int wriggle = (int)(seconds * 3f) % 2, breath = seconds % 2.6f < 1.3f ? 0 : 1;
            return breath * 2 + wriggle;
        }

        readonly Transform[] piglets = new Transform[Piglets];
        readonly Vector2[] home = { new Vector2(66, 4), new Vector2(84, -4), new Vector2(76, 14) };
        float fieldSize;

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;
            frames = LoadPictures();
            if (frames != null)
            {
                var shadow = HappyHerdGame.Make("Shadow", PlaceholderArt.Shadow(52f, 8f, ppu), 3, transform);
                shadow.localPosition = new Vector3(0f, -33f / ppu, 0f);
                picture = HappyHerdGame.Make("Picture", frames[0], 31, transform).GetComponent<SpriteRenderer>();
                gameObject.SetActive(false);
                return;
            }
            HappyHerdGame.Make("Floor", PlaceholderArt.CrateFloor(ppu), 10, transform);
            var piglet = CharacterArt.Load("piglet", 23f, 11f) ?? PlaceholderArt.Piglet(ppu);
            for (int i = 0; i < Piglets; i++) piglets[i] = HappyHerdGame.Make("Piglet", piglet, 20, transform);
            bars = HappyHerdGame.Make("Bars", PlaceholderArt.CrateBars(ppu), 31, transform).GetComponent<SpriteRenderer>();
            gameObject.SetActive(false);
        }

        static Sprite[] LoadPictures()
        {
            var made = new Sprite[Pictures.Length];
            for (int i = 0; i < made.Length; i++)
            {
                var texture = Resources.Load<Texture2D>("Characters/" + Pictures[i]);
                if (texture == null) return null;
                made[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                    texture.width * HappyHerdGame.PixelsPerUnit / PictureWidth, 0, SpriteMeshType.FullRect);
            }
            return made;
        }

        public void Sync(HerdSim sim)
        {
            bool shut = sim.CrateStage != CrateStage.None;
            gameObject.SetActive(shut);
            if (!shut) return;

            bool ready = sim.CrateStage == CrateStage.Weaned;
            var rattle = ready ? new Vector2(Mathf.Sin(Time.time * 40f) * 1.2f, 0f) : Vector2.zero;
            var glow = ready ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : Color.white;
            if (frames != null)
            {
                // The picture is wider than the crate margin, so keep it on the field.
                var centre = new Vector2(Mathf.Clamp(sim.CratePosition.x, PictureWidth / 2f, fieldSize - PictureWidth / 2f),
                    Mathf.Clamp(sim.CratePosition.y, PictureHeight / 2f, fieldSize - PictureHeight / 2f));
                transform.position = HappyHerdGame.ToWorld(centre + rattle, fieldSize);
                picture.sprite = frames[Frame(sim.CrateStage, Time.time)];
                picture.color = Color.Lerp(Color.white, glow, 0.6f);   // softer, so the pigs keep their colour
                return;
            }
            // The piglet pen goes on whichever side has room.
            transform.localScale = new Vector3(sim.CratePosition.x < fieldSize / 2f ? 1f : -1f, 1f, 1f);
            // Once weaned the crate rattles and glows, asking for an Oink Blast.
            transform.position = HappyHerdGame.ToWorld(sim.CratePosition + rattle, fieldSize);
            bars.color = glow;

            for (int i = 0; i < Piglets; i++)
            {
                float bob = Mathf.Sin(Time.time * 6f + i * 2f) * 1.2f;
                piglets[i].localPosition = new Vector3(home[i].x, -(home[i].y + bob), 0f) / HappyHerdGame.PixelsPerUnit;
            }
        }
    }
}
