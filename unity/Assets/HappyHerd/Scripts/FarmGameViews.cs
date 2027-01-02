using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws the Farm's games: the photo frame and its flash, the chef's vegetables and card, and the teacher's buckets.</summary>
    public partial class QuestGameViews
    {
        SpriteRenderer frame, flash, photo, cardBack, pose, apple;
        readonly SpriteRenderer[] cardIcons = new SpriteRenderer[3], cardTicks = new SpriteRenderer[3];
        readonly SpriteRenderer[] buckets = new SpriteRenderer[3], bucketShadows = new SpriteRenderer[3];
        readonly Dictionary<int, Sprite> vegetables = new Dictionary<int, Sprite>();
        SpriteRenderer thought;
        Visitor framed;
        int shots;
        float shotAt = -10f;
        Vector2 shotFrom;

        void ClearFarm()
        {
            foreach (var r in new[] { frame, flash, photo, cardBack, pose, apple, thought }) if (r != null) r.enabled = false;
            foreach (var set in new[] { cardIcons, cardTicks, buckets, bucketShadows }) foreach (var r in set) if (r != null) r.enabled = false;
        }

        Sprite Vegetable(int kind)
        {
            if (!vegetables.TryGetValue(kind, out var sprite) || sprite == null)
                vegetables[kind] = sprite = FoodArt.Drawn(HerdSim.Vegetables[kind], 8f, HappyHerdGame.PixelsPerUnit) ?? QuestGameArt.Dot();
            return sprite;
        }

        SpriteRenderer Once(ref SpriteRenderer r, string name, Sprite sprite, int order) => r != null ? r : r = Piece(name, sprite, order);

        void SyncFarmMark(QuestMark mark, MarkView view, float bob)
        {
            if (mark.done) return;
            // A wrong one hops over to its new place.
            var at = mark.position;
            float hop = 0f;
            if (mark.progress > 0f)
            {
                float t = Mathf.SmoothStep(0f, 1f, 1f - mark.progress);
                at = Vector2.Lerp(mark.from, mark.position, t);
                hop = Mathf.Sin(t * Mathf.PI) * 34f;
            }
            view.back.sprite = QuestGameArt.Plate();
            view.icon.sprite = Vegetable(mark.kind);
            view.back.color = view.icon.color = Color.white;
            view.back.sortingOrder = 8;
            view.icon.sortingOrder = 9;
            Put(view.back, at + new Vector2(0f, 5f - hop));
            Put(view.icon, at + new Vector2(0f, -2f - hop + bob * 0.5f), 1.15f);
        }

        void SyncFarmGame(HerdSim sim, Visitor v)
        {
            if (v.quest.action == QuestAction.Photos) SyncPhotos(sim, v);
            else if (v.quest.action == QuestAction.Recipe) SyncCard(sim, v);
            else SyncBuckets(sim);
        }

        void SyncPhotos(HerdSim sim, Visitor v)
        {
            Once(ref frame, "Photo Frame", QuestGameArt.Frame(sim.FrameHalf), Order);
            Once(ref flash, "Flash", QuestGameArt.Flash(sim.FrameHalf), Order - 1);
            Once(ref photo, "Photo", QuestGameArt.Photo(), Order + 2);
            Once(ref pose, "Pose", null, Order + 1);
            if (v != framed) { framed = v; shots = 0; shotAt = -10f; }
            if (v.count > shots) { shots = v.count; shotAt = Time.time; shotFrom = sim.Frame; }

            bool inside = sim.InFrame;
            frame.color = inside ? Painter.Hex("#FFD84A") : Color.white;
            Put(frame, sim.Frame, sim.FrameGlides ? 0.8f : inside ? 1f + 0.02f * Mathf.Sin(Time.time * 9f) : 1.03f + 0.03f * Mathf.Sin(Time.time * 4f));
            if (v.holdTime > 0f)
            {
                pose.sprite = HunterArt.Ring(9, Mathf.Clamp01(v.holdTime / sim.PoseSeconds), Painter.Hex("#34D399"), HappyHerdGame.PixelsPerUnit);
                Put(pose, sim.Frame + new Vector2(sim.FrameHalf - 2f, -sim.FrameHalf + 2f));
            }
            float since = Time.time - shotAt;
            if (since < 0.35f)
            {
                flash.color = new Color(1f, 1f, 1f, 0.85f * (1f - since / 0.35f));
                Put(flash, shotFrom);
            }
            // The picture slides out and flies to the photographer.
            if (since < 1.5f)
            {
                float t = Mathf.SmoothStep(0f, 1f, (since - 0.5f) / 0.9f);
                Put(photo, Vector2.Lerp(shotFrom, v.position - new Vector2(0f, 20f), t) - new Vector2(0f, 30f * Mathf.Sin(t * Mathf.PI)), Mathf.Lerp(1.7f * Mathf.Clamp01(since / 0.2f), 0.6f, t));
                photo.transform.rotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(since * 9f));
            }
        }

        void SyncCard(HerdSim sim, Visitor v)
        {
            Once(ref cardBack, "Recipe Card", QuestGameArt.Card(), Order + 1);
            var at = new Vector2(Mathf.Clamp(v.position.x, 62f, fieldSize - 62f), Mathf.Max(28f, v.position.y - 98f));
            Put(cardBack, at);
            for (int i = 0; i < 3; i++)
            {
                if (cardIcons[i] == null)
                {
                    cardIcons[i] = Piece("Recipe", null, Order + 2);
                    cardTicks[i] = Piece("Recipe Tick", QuestGameArt.Tick(), Order + 3);
                }
                cardIcons[i].sprite = Vegetable(sim.Card[i]);
                bool done = i < v.count, next = i == v.count;
                cardIcons[i].color = new Color(1f, 1f, 1f, done ? 0.45f : next ? 1f : 0.85f);
                var spot = at + new Vector2((i - 1) * 32f, 0f);
                Put(cardIcons[i], spot, next ? 1.12f + 0.1f * Mathf.Sin(Time.time * 6f) : 0.85f);
                if (done) Put(cardTicks[i], spot + new Vector2(7f, 7f), 0.5f);
            }
            // And what comes next, over her own head.
            if (v.count >= 3) return;
            Once(ref thought, "Next Vegetable", null, Order + 1);
            thought.sprite = Vegetable(sim.Card[v.count]);
            // In her mouth once she has it; until then only a small one to remember it by.
            if (sim.CarriesVegetable) Put(thought, sim.PlayerPosition + new Vector2(sim.PlayerPosition.x < v.position.x ? 15f : -15f, 8f), 1f);
            else Put(thought, sim.PlayerPosition + new Vector2(25f, -28f + 1.5f * Mathf.Sin(Time.time * 3f)), 0.75f);
        }

        void SyncBuckets(HerdSim sim)
        {
            Once(ref apple, "Apple", FoodArt.Drawn("apple", 7f, HappyHerdGame.PixelsPerUnit) ?? QuestGameArt.Dot(), 10);
            for (int i = 0; i < 3; i++)
            {
                if (buckets[i] == null)
                {
                    bucketShadows[i] = Piece("Bucket Shadow", PlaceholderArt.Shadow(17, 6, HappyHerdGame.PixelsPerUnit), 9);
                    buckets[i] = Piece("Bucket", QuestGameArt.Bucket(), 12);
                }
                var at = sim.Buckets[i];
                float lift = sim.BucketLift(i), wobble = 0f;
                bool here = sim.BucketsAre == HerdSim.BucketPhase.Pick && sim.AtBucket == i;
                if (here) wobble = Mathf.Sin(Time.time * 34f) * 4f * sim.BucketSure;
                Put(bucketShadows[i], at + new Vector2(0f, 14f));
                // The one that passes in front is drawn over the other.
                buckets[i].sortingOrder = 12 + Mathf.RoundToInt((at.y - sim.Buckets[(i + 1) % 3].y) * 0.05f + (at.y - sim.Buckets[(i + 2) % 3].y) * 0.05f);
                Put(buckets[i], at - new Vector2(-6f * lift, 24f * lift), here ? 1.08f : 1f);
                buckets[i].transform.rotation = Quaternion.Euler(0f, 0f, wobble - 14f * lift);
            }
            if (sim.AppleThere && sim.BucketLift(sim.AppleUnder) > 0.15f) Put(apple, sim.Buckets[sim.AppleUnder] + new Vector2(0f, 7f), 1.1f);
        }
    }
}
