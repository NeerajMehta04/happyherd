using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Draws the freed pigs wandering the field: each in her breed's coat, walking like the sow, over a soft gold glow
    /// that says "walk up to me" (gold, like the super pig's Oink). Now and then a sparkle rises from her; when the sow
    /// comes close the glow brightens and she turns to face her.
    /// </summary>
    public class FriendViews : MonoBehaviour
    {
        class View
        {
            public GameObject root;
            public Transform body, glow;
            public SpriteRenderer glowRenderer;
            public Vector2 last;
            public float step, turned = 1f, sparkle, side;
            public bool drawn;
            public SpriteRenderer picture;
            public PigBody bones;
            public PigMotion motion;
        }

        class Joining
        {
            public Transform body;
            public GameObject root;
            public Vector2 from;
            public float t;
        }

        /// <summary>The gold of the glow and her sparkles (the super pig's gold).</summary>
        public static readonly Color Gold = new Color(1f, 0.88f, 0.45f);
        /// <summary>How far, in meeting distances, the sow is "close": the glow brightens and the friend looks at her.</summary>
        public const float CloseMeets = 3f;
        /// <summary>Seconds between her sparkles (each friend's own rhythm adds up to a second).</summary>
        public const float SparkleSeconds = 2.2f;

        /// <summary>Asked for one rising sparkle at a point on the field.</summary>
        public event System.Action<Vector2> Sparkle;

        readonly Dictionary<Friend, View> views = new();
        readonly List<Joining> joining = new();
        readonly Dictionary<string, Sprite> sprites = new();
        readonly HashSet<string> drawn = new();   // friends wearing the drawn picture
        Sprite shadow, glow;
        float fieldSize, radius;

        public void Init(float size, float playerRadius)
        {
            fieldSize = size;
            radius = playerRadius * 0.92f;
            float ppu = HappyHerdGame.PixelsPerUnit;
            shadow = PlaceholderArt.Shadow(radius * 0.9f, 4f, ppu);
            glow = GroundGlow(radius + 10f, ppu);
        }

        /// <summary>A soft round glow, white so it can be tinted; laid flat on the ground under her.</summary>
        static Sprite GroundGlow(float reach, float ppu)
        {
            var p = new Painter(new Rect(-reach, -reach, reach * 2f, reach * 2f));
            const int rings = 8;
            for (int i = 0; i < rings; i++)
            {
                float t = (i + 1f) / rings;
                p.Circle(0, 0, reach * (1f - t * 0.85f), new Color(1f, 1f, 1f, 0.17f));
            }
            return p.ToSprite(ppu);
        }

        public void Clear()
        {
            foreach (var view in views.Values) { view.bones.Dispose(); Destroy(view.root); }
            views.Clear();
            foreach (var j in joining) Destroy(j.root);
            joining.Clear();
        }

        Sprite SpriteFor(Friend friend)
        {
            if (sprites.TryGetValue(friend.name, out var sprite)) return sprite;
            sprite = PigCoats.Standing(friend.name, 51f, radius + 2f);
            if (sprite != null) drawn.Add(friend.name);
            else sprite = SuperArt.FriendPig(radius, HappyHerdGame.PixelsPerUnit, friend.name, friend.color);
            return sprites[friend.name] = sprite;
        }

        /// <summary>She runs into the sow and disappears in a pop.</summary>
        public void Join(Friend friend)
        {
            if (!views.TryGetValue(friend, out var view)) return;
            views.Remove(friend);
            Destroy(view.glow.gameObject);
            view.bones.Flat();
            view.bones.Dispose();
            joining.Add(new Joining { body = view.body, root = view.root, from = friend.position, t = 0f });
        }

        /// <summary>How bright her glow is (0 to 1): breathing slowly, brighter as the sow comes close.</summary>
        public static float GlowStrength(float distance, float meetRadius, float time)
        {
            float close = 1f - Mathf.Clamp01((distance - meetRadius) / (meetRadius * (CloseMeets - 1f)));
            float breath = 0.5f + 0.5f * Mathf.Sin(time * 2f);
            return Mathf.Lerp(0.45f + 0.15f * breath, 1f, close);
        }

        public void Sync(HerdSim sim, float dt, float meetRadius = 36f)
        {
            float ppu = HappyHerdGame.PixelsPerUnit;
            foreach (var friend in sim.Friends)
            {
                if (!views.TryGetValue(friend, out var view))
                {
                    var root = new GameObject("Friend " + friend.name);
                    root.transform.SetParent(transform, false);
                    view = new View
                    {
                        root = root,
                        body = HappyHerdGame.Make("Body", SpriteFor(friend), 26, root.transform),
                        glow = HappyHerdGame.Make("Glow", glow, 2, root.transform),
                        last = friend.position,
                        sparkle = 0.6f + Mathf.Abs(friend.name.GetHashCode() % 100) / 100f,
                        side = friend.facing,
                    };
                    view.glowRenderer = view.glow.GetComponent<SpriteRenderer>();
                    HappyHerdGame.Make("Shadow", shadow, 3, root.transform).name = "Shadow";
                    view.drawn = drawn.Contains(friend.name);
                    view.picture = view.body.GetComponent<SpriteRenderer>();
                    view.bones = new PigBody(view.picture);
                    view.motion = new PigMotion(Mathf.Repeat(Mathf.Abs(friend.name.GetHashCode()) * 0.13f, 9f));
                    views[friend] = view;
                }

                var at = friend.position;
                float moved = (at - view.last).magnitude;
                view.last = at;
                view.step = CharacterArt.Step(view.step, moved, dt);
                var pose = CharacterArt.Gait(view.step, Time.time + friend.age);
                float arrive = Mathf.Clamp01(friend.age / 0.4f);   // pops in

                // She faces the way she walks; when the sow is close she turns to look at her.
                float distance = (sim.PlayerPosition - at).magnitude;
                float side = distance < meetRadius * CloseMeets && view.step == 0f
                    ? (sim.PlayerPosition.x >= at.x ? 1f : -1f) : friend.facing;
                if (side != view.side) { view.side = side; view.turned = 0f; view.motion.Turned(); }
                view.turned += dt;
                // She walks on her own legs, like the sow, and wags her tail when she comes.
                if (distance < meetRadius * CloseMeets) view.motion.Wag(0.3f);
                view.motion.Update(dt, view.step > 0f, view.step);
                float width = CharacterArt.Turn(view.turned);

                view.body.position = HappyHerdGame.ToWorld(at - new Vector2(0, pose.lift), fieldSize);
                // The drawn picture faces left, the painted one faces the viewer.
                view.body.localScale = new Vector3((view.drawn ? -side : side) * pose.scaleX * width, pose.scaleY, 1f) * arrive;
                if (view.drawn) view.bones.Bend(view.motion);

                float strength = GlowStrength(distance, meetRadius, Time.time + friend.age) * arrive;
                view.glow.position = HappyHerdGame.ToWorld(at + new Vector2(0, radius + 1f), fieldSize);
                view.glow.localScale = new Vector3(1.5f, 0.6f, 1f) * (0.9f + 0.15f * strength);
                view.glowRenderer.color = new Color(Gold.r, Gold.g, Gold.b, strength);
                view.root.transform.Find("Shadow").position = HappyHerdGame.ToWorld(at + new Vector2(0, radius + 2f), fieldSize);

                // A sparkle rises from her now and then.
                if (dt > 0f && arrive >= 1f && (view.sparkle -= dt) <= 0f)
                {
                    view.sparkle = SparkleSeconds + Mathf.Abs(Mathf.Sin(friend.age * 7.3f));
                    // Above and to one side of her head, never on her face.
                    float beside = (Mathf.Sin(friend.age * 3.1f) >= 0f ? 1f : -1f) * (radius + 6f);
                    Sparkle?.Invoke(at + new Vector2(beside, -radius * 2f - 14f));
                }
            }

            // Friends that left the list without being met (a new life) disappear.
            var stale = new List<Friend>();
            foreach (var friend in views.Keys) if (!Contains(sim, friend)) stale.Add(friend);
            foreach (var friend in stale) { views[friend].bones.Dispose(); Destroy(views[friend].root); views.Remove(friend); }

            for (int i = joining.Count - 1; i >= 0; i--)
            {
                var j = joining[i];
                j.t += dt / 0.35f;
                var to = sim.PlayerPosition;
                var at = Vector2.Lerp(j.from, to, Mathf.SmoothStep(0f, 1f, j.t));
                j.body.position = HappyHerdGame.ToWorld(at, fieldSize);
                j.body.localScale = Vector3.one * Mathf.Max(0f, 1f - j.t * 0.9f);
                if (j.t >= 1f) { Destroy(j.root); joining.RemoveAt(i); }
            }
        }

        static bool Contains(HerdSim sim, Friend friend)
        {
            foreach (var f in sim.Friends) if (f == friend) return true;
            return false;
        }
    }
}
