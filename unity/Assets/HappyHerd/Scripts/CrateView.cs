using System.Collections.Generic;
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

        SpriteRenderer bars, picture, shadow, lamp;
        Sprite[] frames;

        /// <summary>
        /// In the Shed, which is seen from above, she lies in the same flat crate as the other pigs, one pig more in the
        /// row, with a warm lamp on her. These are that place's pictures; the first four play while she nurses.
        /// </summary>
        static readonly string[] FlatPictures = { "crate-sow", "crate-nurse-1", "crate-sow", "crate-nurse-2", "crate-sow-blink", "crate-sow-up" };
        const float FlatWidth = 72f * CrateSowViews.Oversize;
        readonly Dictionary<string, Sprite[]> flats = new Dictionary<string, Sprite[]>();

        /// <summary>The gate falls shut a moment after she is put in.</summary>
        public const float LandSeconds = 0.3f;
        float shutFor = -1f;
        public event System.Action<Vector2> Landed;

        /// <summary>Which flat picture to show: the piglets wriggle and she blinks; once weaned she looks up, ready to go.</summary>
        public static int FlatFrame(CrateStage stage, float seconds)
        {
            if (stage == CrateStage.Weaned) return 5;
            float blink = seconds % 5f;
            return blink >= 3.8f && blink < 4.3f ? 4 : (int)(seconds * 3f) % 4;
        }

        Sprite[] Flat(PlaceSettings place)
        {
            if (flats.TryGetValue(place.name, out var made)) return made;
            if (CrateSowViews.Drawn(place))
            {
                made = new Sprite[FlatPictures.Length];
                for (int i = 0; i < made.Length; i++)
                {
                    var t = PlaceArt.Picture(place, FlatPictures[i]) ?? PlaceArt.Picture(place, "crate-sow");
                    made[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(CrateSowViews.CrateMiddle, 0.5f),
                        t.width * HappyHerdGame.PixelsPerUnit / FlatWidth, 0, SpriteMeshType.FullRect);
                }
            }
            return flats[place.name] = made;
        }

        /// <summary>A soft pool of warm light.</summary>
        static Sprite Pool()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * HappyHerdGame.PixelsPerUnit / 100f);
        }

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
                shadow = HappyHerdGame.Make("Shadow", PlaceholderArt.Shadow(52f, 8f, ppu), 3, transform).GetComponent<SpriteRenderer>();
                shadow.transform.localPosition = new Vector3(0f, -33f / ppu, 0f);
                picture = HappyHerdGame.Make("Picture", frames[0], 31, transform).GetComponent<SpriteRenderer>();
                lamp = HappyHerdGame.Make("Lamp", Pool(), 5, transform).GetComponent<SpriteRenderer>();
                lamp.transform.localScale = new Vector3(1.75f, 1.05f, 1f);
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

        public void Sync(HerdSim sim, float dt)
        {
            bool shut = sim.CrateStage != CrateStage.None;
            gameObject.SetActive(shut);
            if (!shut) { shutFor = -1f; return; }
            if (shutFor < 0f) shutFor = 0f;
            else if (shutFor < LandSeconds && shutFor + dt >= LandSeconds) Landed?.Invoke(sim.CratePosition);
            shutFor += dt;

            bool ready = sim.CrateStage == CrateStage.Weaned;
            var rattle = ready ? new Vector2(Mathf.Sin(Time.time * 40f) * 1.2f, 0f) : Vector2.zero;
            var glow = ready ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : Color.white;
            var flat = frames != null ? Flat(sim.Place) : null;
            if (frames != null) shadow.enabled = !(lamp.enabled = flat != null);
            if (flat != null)
            {
                // It comes down on her and settles with a clang.
                float fall = Mathf.Clamp01(shutFor / LandSeconds);
                transform.position = HappyHerdGame.ToWorld(sim.CratePosition, fieldSize);
                picture.transform.localScale = Vector3.one * (1f + 0.3f * (1f - fall * fall));
                picture.transform.localPosition = new Vector3(rattle.x, 0f, 0f) / HappyHerdGame.PixelsPerUnit;
                picture.sprite = flat[FlatFrame(sim.CrateStage, Time.time)];
                picture.sortingOrder = 6;   // on the floor with the others, over their food and under anyone who walks by
                picture.color = Color.Lerp(Color.white, glow, 0.6f);
                lamp.color = new Color(1f, 0.8f, 0.48f, 0.42f * fall);
                return;
            }
            if (frames != null)
            {
                picture.transform.localScale = Vector3.one;
                picture.transform.localPosition = Vector3.zero;
                picture.sortingOrder = 31;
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
