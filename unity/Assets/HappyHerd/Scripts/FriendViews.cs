using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws the freed pigs wandering the field, each marked by a ring, a heart and her own coat.</summary>
    public class FriendViews : MonoBehaviour
    {
        class View
        {
            public GameObject root;
            public Transform body, ring, heart;
            public Vector2 last;
            public float hop;
            public bool drawn;
        }

        class Joining
        {
            public Transform body;
            public GameObject root;
            public Vector2 from;
            public float t;
        }

        readonly Dictionary<Friend, View> views = new();
        readonly List<Joining> joining = new();
        readonly Dictionary<string, Sprite> sprites = new();
        readonly HashSet<string> drawn = new();   // friends wearing the drawn picture
        Sprite shadow, ring, heart;
        float fieldSize, radius;

        public void Init(float size, float playerRadius)
        {
            fieldSize = size;
            radius = playerRadius * 0.92f;
            float ppu = HappyHerdGame.PixelsPerUnit;
            shadow = PlaceholderArt.Shadow(radius * 0.9f, 4f, ppu);
        }

        public void Clear()
        {
            foreach (var view in views.Values) Destroy(view.root);
            views.Clear();
            foreach (var j in joining) Destroy(j.root);
            joining.Clear();
        }

        Sprite SpriteFor(Friend friend)
        {
            if (sprites.TryGetValue(friend.name, out var sprite)) return sprite;
            sprite = CharacterArt.Coat(SuperArt.CoatColor(friend.name), 46f, radius + 2f);
            if (sprite != null) drawn.Add(friend.name);
            else sprite = SuperArt.FriendPig(radius, HappyHerdGame.PixelsPerUnit, friend.name, friend.color);
            return sprites[friend.name] = sprite;
        }

        /// <summary>She runs into the sow and disappears in a pop.</summary>
        public void Join(Friend friend)
        {
            if (!views.TryGetValue(friend, out var view)) return;
            views.Remove(friend);
            Destroy(view.ring.gameObject);
            Destroy(view.heart.gameObject);
            joining.Add(new Joining { body = view.body, root = view.root, from = friend.position, t = 0f });
        }

        public void Sync(HerdSim sim, float dt)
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
                        ring = HappyHerdGame.Make("Ring", SuperArt.Ring(friend.color, ppu), 25, root.transform),
                        heart = HappyHerdGame.Make("Heart", SuperArt.Heart(friend.color, ppu), 33, root.transform),
                        last = friend.position,
                    };
                    HappyHerdGame.Make("Shadow", shadow, 3, root.transform).name = "Shadow";
                    view.drawn = drawn.Contains(friend.name);
                    if (view.drawn) HappyHerdGame.Make("Trim", SuperArt.FriendTrim(friend.color, ppu), 27, view.body);
                    views[friend] = view;
                }

                bool walking = (friend.position - view.last).sqrMagnitude > 0.0004f;
                view.last = friend.position;
                view.hop = walking ? view.hop + dt * 12f : 0f;
                float bounce = Mathf.Abs(Mathf.Sin(view.hop));
                float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 4f + friend.age);
                float arrive = Mathf.Clamp01(friend.age / 0.4f);   // pops in
                var at = friend.position;

                view.body.position = HappyHerdGame.ToWorld(at - new Vector2(0, bounce * 3f), fieldSize);
                // The drawn picture faces left, the painted one faces the viewer.
                view.body.localScale = new Vector3((view.drawn ? -friend.facing : friend.facing) * (1f + (walking ? 0.05f - bounce * 0.1f : 0f)), 1f - (walking ? 0.05f - bounce * 0.1f : 0f), 1f) * arrive;
                view.ring.position = HappyHerdGame.ToWorld(at, fieldSize);
                view.ring.localScale = Vector3.one * pulse * arrive;
                view.heart.position = HappyHerdGame.ToWorld(at + new Vector2(0, -radius - (view.drawn ? 27f : 14f) + Mathf.Sin(Time.time * 3f + friend.age) * 2.5f), fieldSize);
                view.heart.localScale = Vector3.one * arrive;
                view.root.transform.Find("Shadow").position = HappyHerdGame.ToWorld(at + new Vector2(0, radius + 2f), fieldSize);
            }

            // Friends that left the list without being met (a new life) disappear.
            var stale = new List<Friend>();
            foreach (var friend in views.Keys) if (!Contains(sim, friend)) stale.Add(friend);
            foreach (var friend in stale) { Destroy(views[friend].root); views.Remove(friend); }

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
