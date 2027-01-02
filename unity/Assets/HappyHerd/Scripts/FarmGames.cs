using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Farm's visitors and their little games in the open field:
    /// <list type="bullet">
    /// <item>Photos (the photographer): a photo frame wanders over the grass. She keeps inside it until it clicks, 3 times.</item>
    /// <item>Recipe (the chef): five vegetables lie about. She brings the three on the chef's card, one by one and in their order; a wrong one hops away.</item>
    /// <item>Buckets (the teacher): an apple goes under one of three buckets, they swap places, and she stands at the right one.</item>
    /// </list>
    /// </summary>
    public partial class HerdSim
    {
        static bool IsFarmGame(QuestAction action) => action >= QuestAction.Photos && action <= QuestAction.Buckets;

        void SetUpFarmGame(Visitor v)
        {
            if (v.quest.action == QuestAction.Photos) SetUpPhotos(v);
            else if (v.quest.action == QuestAction.Recipe) SetUpRecipe(v);
            else SetUpBuckets(v);
        }

        void UpdateFarmGame(Visitor v, float dt)
        {
            if (v.quest.action == QuestAction.Photos) Photos(v, dt);
            else if (v.quest.action == QuestAction.Recipe) Recipe(v, dt);
            else ShuffleBuckets(v, dt);
        }

        // ---- Keep inside the photo frame ----

        /// <summary>The middle of the photo frame, whether it is gliding to its next spot, and whether she is in it.</summary>
        public Vector2 Frame { get; private set; }
        public bool FrameGlides { get; private set; }
        public bool InFrame
        {
            get
            {
                var off = PlayerPosition - Frame;
                return !FrameGlides && Mathf.Abs(off.x) < config.frameHalf - 4f && Mathf.Abs(off.y) < config.frameHalf - 4f;
            }
        }
        Vector2 frameGoal;

        void SetUpPhotos(Visitor v)
        {
            Frame = v.position;
            NextFrame();
        }

        void NextFrame()
        {
            frameGoal = FrameSpot(130f, 400f);
            FrameGlides = true;
        }

        /// <summary>An open spot so far from her (at least, at most) where the whole frame is on the field.</summary>
        Vector2 FrameSpot(float least, float most)
        {
            float min = config.fenceMargin + config.frameHalf * 0.7f, max = config.fieldSize - min;
            var best = Frame;
            float bestMiss = float.MaxValue;
            for (int tries = 0; tries < 24; tries++)
            {
                var spot = Map.RandomPoint(Next, min, max, Body + 6f);
                float gap = (spot - PlayerPosition).magnitude, miss = Mathf.Max(least - gap, gap - most, 0f) + (OnTheWay(spot, 70f, 70f) ? 200f : 0f);
                if (miss < bestMiss) { bestMiss = miss; best = spot; }
                if (miss <= 0f) break;
            }
            return best;
        }

        void Photos(Visitor v, float dt)
        {
            if (v.pause > 0f)
            {
                // The flash: a moment to see it before the frame is off again.
                v.pause -= dt;
                if (v.pause <= 0f) NextFrame();
                return;
            }
            var to = frameGoal - Frame;
            float step = (FrameGlides ? config.frameGlideSpeed : config.frameSpeed) * dt;
            if (to.magnitude > step) Frame += to.normalized * step;
            else
            {
                Frame = frameGoal;
                FrameGlides = false;
                frameGoal = FrameSpot(60f, 190f);
            }
            v.holdTime = Mathf.Max(0f, v.holdTime + (InFrame ? dt : -dt * 0.5f));
            if (v.holdTime < config.poseSeconds) return;
            v.holdTime = 0f;
            v.pause = 0.7f;
            string says = v.count == 0 ? "What a smile!" : "So clever!";
            StepDone(v, Frame);
            if (Waiting) Popped?.Invoke(new Pop { text = says, kind = PopKind.Plain, at = v.position - new Vector2(0f, 46f) });
        }

        // ---- Fetch what the chef's card says ----

        /// <summary>The vegetables the chef cooks with; <see cref="QuestMark.kind"/> counts in this list.</summary>
        public static readonly string[] Vegetables = { "carrot", "pumpkin", "corn", "lettuce", "mushroom-brown" };
        static readonly string[] vegetableNames = { "carrot", "pumpkin", "corn", "lettuce", "mushroom" };

        readonly int[] card = new int[3];
        /// <summary>The three on the chef's card, in their order.</summary>
        public IReadOnlyList<int> Card => card;

        /// <summary>She has the next vegetable of the card in her mouth and is on her way to the chef.</summary>
        public bool CarriesVegetable { get; private set; }

        void SetUpRecipe(Visitor v)
        {
            CarriesVegetable = false;
            var kinds = new List<int>();
            for (int i = 0; i < Vegetables.Length; i++) kinds.Insert((int)(Next() * (i + 1)) % (i + 1), i);
            for (int i = 0; i < card.Length; i++) card[i] = kinds[i];
            foreach (int kind in kinds) marks.Add(new QuestMark { position = VegetableSpot(v, 90f), kind = kind });
        }

        /// <summary>Away from her, the chef, the other vegetables and the field's own food.</summary>
        Vector2 VegetableSpot(Visitor v, float away)
        {
            var best = v.position;
            float bestGap = -1f;
            float min = config.fenceMargin + 14f, max = config.fieldSize - min;
            for (int tries = 0; tries < 30; tries++)
            {
                var spot = Map.RandomPoint(Next, min, max, Body);
                float gap = Mathf.Min((spot - v.position).magnitude, (spot - PlayerPosition).magnitude);
                foreach (var mark in marks) gap = Mathf.Min(gap, (spot - mark.position).magnitude);
                foreach (var food in foods) gap = Mathf.Min(gap, (spot - food.position).magnitude * 2f);
                if (OnTheWay(spot, 60f, 60f) || IsMud(spot) || Covered(spot)) gap *= 0.2f;
                if (gap > bestGap) { bestGap = gap; best = spot; }
                if (gap >= away) break;
            }
            return best;
        }

        void Recipe(Visitor v, float dt)
        {
            if (CarriesVegetable && DistanceTo(v) < Reach(QuestAction.Recipe))
            {
                CarriesVegetable = false;
                StepDone(v, v.position);
                return;
            }
            foreach (var mark in marks)
            {
                mark.progress = Mathf.Max(0f, mark.progress - dt * 2f);   // it has just hopped away
                if (CarriesVegetable) continue;
                if (mark.done || mark.progress > 0f || (mark.position - PlayerPosition).magnitude > config.recipeReach) continue;
                int next = card[Mathf.Min(v.count, card.Length - 1)];
                if (mark.kind == next)
                {
                    mark.done = CarriesVegetable = true;
                    Shout("Got it! To the chef!", PopKind.Good);
                    return;
                }
                Shout("First the " + vegetableNames[next] + "!", PopKind.Plain);
                mark.from = mark.position;
                mark.position = VegetableSpot(v, 80f);
                mark.progress = 1f;
            }
        }

        // ---- Which bucket is the apple under? ----

        public enum BucketPhase { Show, Swap, Pick, Reveal }

        /// <summary>The three buckets: where each stands now, and how far it is lifted (0 down, 1 up).</summary>
        public IReadOnlyList<Vector2> Buckets => buckets;
        public float BucketLift(int i) => BucketsAre switch
        {
            BucketPhase.Show => i == AppleUnder ? Mathf.Clamp01(bucketTime / 0.3f) : 0f,
            BucketPhase.Reveal => i == AppleUnder || i == picked ? Mathf.Clamp01((config.bucketRevealSeconds - bucketTime) / 0.2f) : 0f,
            _ => 0f,
        };
        /// <summary>Which bucket the apple is under, whether it still lies there, and what is going on.</summary>
        public int AppleUnder { get; private set; }
        public bool AppleThere => BucketsAre != BucketPhase.Reveal || picked != AppleUnder;
        public BucketPhase BucketsAre { get; private set; }
        /// <summary>The bucket she stands at, and how sure she is (0 to 1); -1 for none.</summary>
        public int AtBucket { get; private set; }
        public float BucketSure { get; private set; }

        readonly Vector2[] buckets = new Vector2[3];
        readonly Vector2[] spots = new Vector2[3];   // left, middle, right
        readonly int[] standsAt = new int[3];        // which of the spots each bucket stands at
        float bucketTime, swapTime;
        int swapA, swapB, swapsLeft, picked;

        void SetUpBuckets(Visitor v)
        {
            // A clear row of three in front of the teacher.
            var middle = Vector2.one * (config.fieldSize / 2f);
            float gap = config.bucketGap, min = config.fenceMargin + 16f, max = config.fieldSize - min;
            for (int tries = 0; tries < 120; tries++)
            {
                var at = new Vector2(Mathf.Lerp(min + gap, max - gap, Next()), Mathf.Lerp(min + 66f, max, Next()));
                if (!RowFits(at)) continue;
                middle = at;
                break;
            }
            for (int i = 0; i < 3; i++)
            {
                spots[i] = buckets[i] = middle + new Vector2((i - 1) * gap, 0f);
                standsAt[i] = i;
            }
            v.position = v.target = Map.NearestOpen(middle - new Vector2(0f, 62f), Body);
            // The field's own apples would only puzzle her.
            foreach (var food in foods)
                for (int tries = 0; tries < 20 && AtTheBuckets(food.position); tries++) food.position = Inside(FoodSpot(config.fenceMargin + 20f, config.fieldSize - config.fenceMargin * 2f - 40f), 4f);
            NewRound();
        }

        bool RowFits(Vector2 middle)
        {
            for (float x = -config.bucketGap; x <= config.bucketGap; x += config.bucketGap / 2f)
                if (!Map.Fits(middle + new Vector2(x, 0f), Body + 4f) || OnTheWay(middle + new Vector2(x, 0f), 70f, 70f) || IsMud(middle + new Vector2(x, 0f)) || ByTheTruck(middle + new Vector2(x, 0f))) return false;
            var teacher = middle - new Vector2(0f, 62f);
            return Map.Fits(teacher, Body) && !IsMud(teacher) && !OnTheWay(teacher, 70f, 70f) && !ByTheTruck(teacher);
        }

        /// <summary>Where the rescuers' truck stands, with the words over it.</summary>
        public bool ByTheTruck(Vector2 spot)
        {
            if (!Place.getaway || Place.roadOut == Vector2.zero) return false;
            var off = spot - Place.roadOut;
            return Mathf.Abs(off.x) < 92f && off.y > -155f && off.y < 40f;
        }

        /// <summary>Food here would lie among the teacher's buckets.</summary>
        bool AtTheBuckets(Vector2 spot) =>
            Mathf.Abs(spot.x - spots[1].x) < config.bucketGap + 40f && spot.y > spots[1].y - 80f && spot.y < spots[1].y + 40f;

        void NewRound()
        {
            AppleUnder = (int)(Next() * 3f) % 3;
            picked = AtBucket = -1;
            BucketSure = 0f;
            BucketsAre = BucketPhase.Show;
            bucketTime = config.bucketShowSeconds;
        }

        /// <summary>How long one swap takes: each round a little quicker.</summary>
        float SwapSeconds(Visitor v) => config.bucketSwapSeconds * Mathf.Pow(config.bucketFaster, v.count);

        void NextSwap(Visitor v)
        {
            swapsLeft--;
            swapTime = SwapSeconds(v);
            // Every other swap moves the apple for certain, or there would be nothing to follow.
            swapA = swapsLeft % 2 == 0 ? AppleUnder : (int)(Next() * 3f) % 3;
            swapB = (swapA + (Next() < 0.5f ? 1 : 2)) % 3;
        }

        void ShuffleBuckets(Visitor v, float dt)
        {
            bucketTime -= dt;
            switch (BucketsAre)
            {
                case BucketPhase.Show:
                    // The teacher waits with the apple in sight until she is there to watch.
                    if ((PlayerPosition - spots[1]).magnitude > config.bucketWatch && v.timer > 0f) bucketTime = Mathf.Max(bucketTime, 0.8f);
                    if (bucketTime > 0f) return;
                    BucketsAre = BucketPhase.Swap;
                    swapsLeft = config.bucketSwaps + v.count;
                    NextSwap(v);
                    return;
                case BucketPhase.Swap:
                    swapTime -= dt;
                    float t = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(swapTime / SwapSeconds(v)));
                    Vector2 a = spots[standsAt[swapA]], b = spots[standsAt[swapB]];
                    var round = new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 17f);   // one passes in front of the other
                    buckets[swapA] = Vector2.Lerp(a, b, t) + round;
                    buckets[swapB] = Vector2.Lerp(b, a, t) - round;
                    if (swapTime > 0f) return;
                    (standsAt[swapA], standsAt[swapB]) = (standsAt[swapB], standsAt[swapA]);
                    buckets[swapA] = spots[standsAt[swapA]];
                    buckets[swapB] = spots[standsAt[swapB]];
                    if (swapsLeft > 0) { NextSwap(v); return; }
                    BucketsAre = BucketPhase.Pick;
                    Shout("Which one?", PopKind.Plain);
                    return;
                case BucketPhase.Pick:
                    int at = -1;
                    for (int i = 0; i < 3; i++) if ((buckets[i] - PlayerPosition).magnitude <= config.bucketReach) at = i;
                    if (at != AtBucket) { AtBucket = at; BucketSure = 0f; }
                    if (at < 0) return;
                    BucketSure += dt / Mathf.Max(0.05f, config.bucketSureSeconds);
                    if (BucketSure < 1f) return;
                    picked = at;
                    BucketsAre = BucketPhase.Reveal;
                    bucketTime = config.bucketRevealSeconds;
                    if (picked == AppleUnder)
                    {
                        Hunger = Mathf.Min(100f, Hunger + config.bucketFood);   // and it is hers
                        StepDone(v, buckets[picked]);
                    }
                    else Shout("Not there. Watch again!", PopKind.Plain);
                    return;
                default:
                    if (bucketTime <= 0f) NewRound();
                    return;
            }
        }

        /// <summary>Where the arrow points in the Farm's games; null when she has to work it out.</summary>
        Vector2? FarmGoal(Visitor v) =>
            v.quest.action == QuestAction.Photos ? Frame
            : v.quest.action == QuestAction.Buckets ? spots[1]
            : CarriesVegetable ? v.position
            : (Vector2?)null;
    }
}
