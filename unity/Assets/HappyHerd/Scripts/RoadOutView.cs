using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The way out of a place once its road is open: on the Farm the rescuer's truck drives in, elsewhere a signpost
    /// pops up. A gold circle marks where to stand, and closes round her as she leaves.
    /// </summary>
    public class RoadOutView : MonoBehaviour
    {
        const float TruckWidth = 118f, DriveSeconds = 1.5f, CircleRadius = 26f;
        /// <summary>How far above the circle the truck's wheels (or the foot of the post) stand.</summary>
        const float Behind = 16f;
        /// <summary>The truck is seen at an angle: how much it rises along its length, and how steep that is in degrees.</summary>
        const float Slope = 0.45f, Turned = 24f;

        float fieldSize, shown;
        int place = -1;
        /// <summary>Snow lies on the truck in winter (0-1), like on the trees and the barn.</summary>
        float snowy;
        SpriteRenderer truck, truckSnow, truckShadow, post, circle, pool;

        /// <summary>Where its name goes, in field pixels.</summary>
        public static Vector2 LabelAt(HerdSim sim) => sim.RoadOut - new Vector2(0f, sim.Place.getaway ? 117f : 74f);

        public void Init(float size)
        {
            fieldSize = size;
            float ppu = HappyHerdGame.PixelsPerUnit;
            truckShadow = HappyHerdGame.Make("Truck Shadow", PlaceholderArt.Shadow(TruckWidth * 0.5f, 15f, ppu, 0.45f), 3, transform).GetComponent<SpriteRenderer>();
            truck = HappyHerdGame.Make("Truck", Loaded("farm-truck", ppu) ?? GetawayArt.Drawn("pickup", TruckWidth, ppu) ?? GetawayArt.Pickup(ppu), 24, transform).GetComponent<SpriteRenderer>();
            truckShadow.transform.rotation = Quaternion.Euler(0f, 0f, Turned);
            truckSnow = HappyHerdGame.Make("Truck Snow", Loaded("farm-truck-snow", ppu), 25, truck.transform).GetComponent<SpriteRenderer>();
            post = HappyHerdGame.Make("Signpost", Post(ppu), 25, transform).GetComponent<SpriteRenderer>();
            circle = HappyHerdGame.Make("Way Out", QuestViews.ReachSprite(CircleRadius), 5, transform).GetComponent<SpriteRenderer>();
            pool = HappyHerdGame.Make("Way Out Light", Pool(ppu), 4, transform).GetComponent<SpriteRenderer>();
            Show(false, false);
        }

        /// <summary>
        /// The rescuer's truck as it waits on the Farm: seen at an angle, the vet at the wheel, or the
        /// snow that lies on it (both pictures are the same size). Null when there is none.
        /// </summary>
        public static Sprite Loaded(string name, float ppu)
        {
            var texture = Resources.Load<Texture2D>("Places/" + name);
            return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width * ppu / TruckWidth);
        }

        /// <summary>A soft pool of light in the circle, white so it can be tinted.</summary>
        static Sprite Pool(float ppu)
        {
            const float r = CircleRadius + 8f;
            var p = new Painter(new Rect(-r, -r, r * 2f, r * 2f));
            for (int i = 0; i < 8; i++) p.Circle(0, 0, r * (1f - i * 0.09f), new Color(1f, 1f, 1f, 0.12f));
            return p.ToSprite(ppu);
        }

        void Show(bool on, bool byTruck)
        {
            truck.enabled = truckSnow.enabled = truckShadow.enabled = on && byTruck;
            post.enabled = on && !byTruck;
            circle.enabled = pool.enabled = on;
        }

        /// <summary>A wooden post with an arrow, its foot at the origin.</summary>
        static Sprite Post(float ppu)
        {
            var p = new Painter(new Rect(-30, -58, 60, 62));
            Color edge = Painter.Hex("#4A2A20"), wood = Painter.Hex("#C98A4B"), light = Painter.Hex("#E3AC6A");
            p.RoundRect(-5, -54, 10, 56, 3, edge);
            p.RoundRect(-2.5f, -52, 5, 52, 2, wood);
            p.Polygon(edge, new Vector2(-26, -50), new Vector2(14, -50), new Vector2(29, -38), new Vector2(14, -26), new Vector2(-26, -26));
            p.Polygon(light, new Vector2(-23, -47), new Vector2(13, -47), new Vector2(24.5f, -38), new Vector2(13, -29), new Vector2(-23, -29));
            p.Polygon(edge, new Vector2(4, -45), new Vector2(15, -38), new Vector2(4, -31));
            p.RoundRect(-16, -40, 22, 4, 1, edge);
            p.Ellipse(-9, 1, 6, 3, Painter.Hex("#4E9A3B"));
            p.Ellipse(8, 1, 7, 3, Painter.Hex("#5DAE46"));
            return p.ToSprite(ppu);
        }

        public void Sync(HerdSim sim, float dt)
        {
            float winter = sim.Season == Season.Winter ? 1f : 0f;
            if (place != sim.PlaceIndex) { place = sim.PlaceIndex; shown = 0f; snowy = winter; }
            snowy = Mathf.MoveTowards(snowy, winter, dt / 2f);
            if (!sim.RoadOpen) shown = 0f;
            bool byTruck = sim.Place.getaway;
            Show(sim.RoadOpen, byTruck);
            if (!sim.RoadOpen) return;
            shown += dt;

            var foot = sim.RoadOut - new Vector2(0f, Behind);
            float drive = Mathf.Clamp01(shown / DriveSeconds), there = 1f - Mathf.Pow(1f - drive, 3f);
            if (byTruck)
            {
                float height = truck.sprite.bounds.size.y * HappyHerdGame.PixelsPerUnit;
                // It comes down the field from the right, the way it faces.
                float left = (1f - there) * 150f, x = foot.x + left, y = foot.y - left * Slope;
                float seen = Mathf.Clamp01(shown / 0.35f);   // it comes in from beyond the field
                truck.color = truckShadow.color = new Color(1f, 1f, 1f, seen);
                truckSnow.color = new Color(1f, 1f, 1f, seen * snowy);
                // Bumping along as it comes, then the engine shakes it a little.
                float bump = drive < 1f ? Mathf.Abs(Mathf.Sin(shown * 13f)) * 3f * (1f - drive) : 0f;
                float shake = 1f + 0.01f * Mathf.Sin(shown * 22f);
                truck.transform.position = HappyHerdGame.ToWorld(new Vector2(x, y - height * shake / 2f - bump), fieldSize);
                truck.transform.localScale = new Vector3(1f, shake, 1f);
                truckShadow.transform.position = HappyHerdGame.ToWorld(new Vector2(x + 3f, y - height * 0.23f), fieldSize);
                // Behind it she is hidden by it, in front she stands over it.
                truck.sortingOrder = sim.PlayerPosition.y < foot.y - 30f ? 33 : 24;
                truckSnow.sortingOrder = truck.sortingOrder + 1;
            }
            else
            {
                float pop = Mathf.Clamp01(shown / 0.35f);
                float size = 0.86f * (pop < 1f ? ButtonFeel.Back(pop) : 1f);
                post.transform.position = HappyHerdGame.ToWorld(foot, fieldSize);
                post.transform.localScale = new Vector3(size, size, 1f);
                post.sortingOrder = sim.PlayerPosition.y < foot.y - 20f ? 33 : 25;
            }
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f), share = sim.LeavingShare;
            circle.transform.position = HappyHerdGame.ToWorld(sim.RoadOut + new Vector2(0f, 8f), fieldSize);
            float lit = Mathf.Clamp01(shown - DriveSeconds * 0.6f);
            circle.color = new Color(1f, 0.76f, 0.2f, lit * (0.8f + 0.2f * breath));
            pool.color = new Color(1f, 0.8f, 0.25f, lit * (0.55f + 0.25f * breath + 0.2f * share));
            pool.transform.position = circle.transform.position;
            circle.transform.localScale = Vector3.one * (1f - 0.35f * share + 0.04f * breath);
        }
    }
}
