using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    public enum FoodType { Apple, Carrot, Golden, Berry, Mushroom, Corn }

    public enum Phase { Playing, GameOver, Nirvana }

    public class Food
    {
        public Vector2 position;
        public FoodType type;
        public float bobPhase;
    }

    /// <summary>
    /// Game rules, ported from GameScene.js. Works in the web game's coordinates
    /// (pixels, origin top-left, y down); only the view converts to Unity space.
    /// </summary>
    public partial class HerdSim
    {
        const float Diagonal = 0.707f;

        readonly GameConfig config;
        readonly System.Random random;
        readonly List<Food> foods = new List<Food>();

        public Vector2 PlayerPosition { get; set; }
        public IReadOnlyList<Food> Foods => foods;
        public int Fed { get; private set; }

        public Phase Phase { get; private set; } = Phase.Playing;
        public float Age { get; private set; }
        public float Life { get; private set; } = 100f;
        public float MaxLife { get; private set; } = 100f;
        public float Hunger { get; private set; } = 100f;
        public float Happy { get; private set; } = 100f;
        public float MaxHappy { get; private set; } = 100f;
        public int Day { get; private set; } = 1;
        public float DayTime { get; private set; }

        float elapsed;

        /// <summary>The combined help of the pigs freed in earlier lives.</summary>
        public PerkTotals Perks { get; }
        public float FoodValue => config.foodValue * (1f + Perks[PerkKind.FoodValue]);

        public event Action<Food> FoodSpawned;
        public event Action<Food> FoodEaten;

        public HerdSim(GameConfig config, System.Random random = null, QuestBook book = null, Progress progress = null)
        {
            this.book = book;
            Progress = progress ?? new Progress();
            Perks = PerkTotals.Of(Progress, book);
            this.config = config;
            this.random = random ?? new System.Random();
            PlayerPosition = config.playerStart;
            Difficulty = config.difficulty;
            PlaceIndex = config.PlaceIndexAt(0f);
            PlayerPosition = Map.NearestOpen(PlayerPosition, Body);
            ResetRoad();
            ResetHunterTimers();
        }

        public void Start()
        {
            if (!BeginsLater) SpawnFood(Level.foodInit);
            SelectLifeQuests();
            ResetRoad();   // the child, if they still come, comes soon
            if (BeginsLater) BeginAt(StartPlace);
            if (Getaway == null) Greet();   // else she is waiting where the road ends
        }

        void EndLife(Phase phase, LifeEnd cause)
        {
            if (Phase != Phase.Playing) return;
            Phase = phase;
            Progress.livesLived++;
            Progress.bestAge = Mathf.Max(Progress.bestAge, Age);
            Progress.furthestPlace = Mathf.Max(Progress.furthestPlace, PlaceIndex);
            Progress.lastPlace = PlaceIndex;
            Progress.lastAge = Age;
            Progress.lastEnd = cause;
            if (phase == Phase.Nirvana) Progress.reachedSanctuary = true;
            // The next life goes on from here; after the Sanctuary, from where a pig still waits.
            if (phase == Phase.Nirvana && book != null) Progress.startPlace = FreshStart.FirstWaiting(config, book.quests, Progress);
            else
            {
                int next = config.NextOnRoad(PlaceIndex);
                Progress.startPlace = Place.captive ? config.PlaceIndexAt(Age)
                    : Getaway != null ? next   // lost on the road: the next life begins with it
                    : PlaceIndex;
            }
        }

        /// <param name="direction">Each axis is -1, 0 or 1 (or more if keys and touch agree), y down; from the stick any way, up to 1 long.</param>
        public void Step(float dt, Vector2 direction)
        {
            if (Phase != Phase.Playing) return;
            if (Getaway != null) { StepGetaway(dt, direction); return; }   // on the road, the field waits
            if (Room != null) { StepRoom(dt, direction); return; }   // in the green shop, the street waits
            if (CaughtLeft > 0f) { StepCaught(dt); return; }   // he is carrying her off
            float real = dt;
            // A visitor has just arrived: the world slows while their task is shown.
            if (Introducing) { Visitor.intro += real; dt *= config.questIntroTimeScale; }
            dt *= TimeScale;   // the world crawls while she nurses; the crate and the baby keep real time
            CalmLeft = Mathf.Max(0f, CalmLeft - real);
            elapsed += dt;
            if (CrateStage == CrateStage.None) Move(dt, direction);
            else { PlayerPosition = CratePosition; walk = Vector2.zero; }
            Grow(dt);
            UpdateRoad(dt);
            UpdatePlace(dt);
            if (Phase != Phase.Playing || Getaway != null) return;
            UpdateNeeds(dt, real);
            if (Phase != Phase.Playing) return;
            UpdateDay(dt);
            UpdateSeason();
            UpdateTerrain(dt);
            UpdateBarn(dt);
            if (CaughtLeft > 0f) return;   // she slips into the barn
            UpdateForest(dt);
            UpdateShops(dt);
            if (Room != null) return;   // she slips into the green shop
            EatFood();
            BlastCooldown = Mathf.Max(0f, BlastCooldown - dt);
            UpdateQuests(dt, direction);
            if (CalmLeft <= 0f) UpdateFarmers(dt);   // after a rescue the hunters hold back a moment
            UpdateTakenBabies(real);
            UpdateCrate(real);
            UpdateFriends(dt);
            if (Life <= 0f) EndLife(Phase.GameOver, LifeEnd.Grief);   // only a lost piglet costs life here
            if (Phase != Phase.Playing) return;
            if (CalmLeft <= 0f) UpdateButchers(dt);
        }

        /// <summary>Seconds the hunters still hold back after a Freedom Moment.</summary>
        public float CalmLeft { get; private set; }

        /// <summary>The hunters hold back for so many seconds: they don't move, grab, strike or shoot.</summary>
        public void Calm(float seconds) => CalmLeft = Mathf.Max(CalmLeft, seconds);

        /// <summary>While the world stands still for a Freedom Moment, a newly freed pig still steps out of her crate.</summary>
        public void Celebrate(float dt)
        {
            foreach (var friend in friends) friend.age += dt;
        }

        public static string AgeLabel(float age)
        {
            int years = Mathf.FloorToInt(age);
            int months = Mathf.RoundToInt((age - years) * 12f);
            if (months == 12) { years++; months = 0; }
            if (years == 0) return $"{months} mo";
            return months == 0 ? $"Year {years}" : $"Year {years}, {months}mo";
        }

        /// <summary>
        /// She grows older, more and more slowly towards the age she can reach in this place: age tells the story of a
        /// life, but it doesn't carry her along the road, and a long stay on the Farm never makes her too old for it.
        /// </summary>
        void Grow(float dt)
        {
            int road = !Place.captive ? PlaceIndex : cameFrom >= 0 ? cameFrom : config.PlaceIndexAt(Age);
            float from = config.Place(road).startAge, to = config.AgeTo(road);
            float left = to > from ? Mathf.Clamp01((to - Age) / (to - from)) : 0f;
            Age += dt * left * Place.agePace / (config.daysPerYear * config.dayLength);
        }

        /// <summary>It is time to eat; at <see cref="Starving"/> nothing is left and she loses life.</summary>
        public bool VeryHungry => Hunger < config.starveWarningBelow && CrateStage == CrateStage.None;
        public bool Starving => Hunger <= 0f && CrateStage == CrateStage.None;

        void UpdateNeeds(float dt, float real)
        {
            // Locked in the crate she can't look for food: she grows hungry slowly, and hunger takes no life in there.
            bool lockedIn = CrateStage != CrateStage.None;
            float hungry = lockedIn ? real * config.crateHunger : dt;
            Hunger = Mathf.Max(0f, Hunger - config.hungerDrain * Place.hungerPace * SeasonRules.hungerDrain * (1f - Perks[PerkKind.SlowHunger]) * hungry);
            if (Hunger == 0f && !lockedIn)
            {
                Life = Mathf.Max(0f, Life - config.starveDamage * dt);
                if (Life <= 0f) { EndLife(Phase.GameOver, LifeEnd.Starved); return; }
            }
            Happy = Hunger > config.happyAbove
                ? Mathf.Min(MaxHappy, Happy + config.happyGain * (1f + Perks[PerkKind.HappyGain]) * dt)
                : Mathf.Max(0f, Happy - config.happyLoss * dt);

            if (Hunger < config.starveWarningBelow && !lockedIn &&
                Mathf.FloorToInt(elapsed / 4f) != Mathf.FloorToInt((elapsed - dt) / 4f))   // every 4 seconds, once
                Shout("Find food!", PopKind.Bad);
        }

        void UpdateDay(float dt)
        {
            DayTime += dt;
            if (DayTime < config.dayLength) return;
            DayTime = 0f;
            Day++;
            float plenty = SeasonRules.foodPlenty;
            if (Bushes) return;   // the bushes regrow on their own
            if (foods.Count < 4) SpawnFood(Mathf.RoundToInt(2f * plenty));
            else if (foods.Count < 6) SpawnFood(Mathf.RoundToInt(plenty));
        }

        public void SpawnFood(int count)
        {
            if (Bushes) { GrowBushes(count); return; }
            float margin = config.foodSpawnMargin, span = config.fieldSize - margin * 2f;
            for (int i = 0; i < count; i++)
            {
                AddFood(new Food
                {
                    position = FoodSpot(margin, span),
                    type = Next() > 0.5f ? FoodType.Apple : FoodType.Carrot,
                    bobPhase = Next() * Mathf.PI * 2f,
                });
            }
        }

        /// <summary>Anywhere open, or at one of the troughs where the place feeds her only there.</summary>
        Vector2 FoodSpot(float margin, float span)
        {
            if (Place.foodAtTroughs)
            {
                var troughs = new List<Vector2Int>(Map.SquaresOf(MapGrid.Trough));
                if (troughs.Count > 0)
                {
                    var trough = Map.Centre(troughs[Mathf.Min(troughs.Count - 1, (int)(Next() * troughs.Count))]);
                    return trough + new Vector2(Next() - 0.5f, Next() - 0.5f) * 14f;
                }
            }
            // Not where something would hide it.
            var spot = Map.RandomPoint(Next, margin, margin + span, Body);
            // Nor on the barn's doorstep or at the way out, where fetching it would take her away.
            for (int tries = 0; tries < 30 && (Covered(spot) || OnTheWay(spot, 48f, 48f) || Waiting && Visitor.quest.action == QuestAction.Buckets && AtTheBuckets(spot)); tries++) spot = Map.RandomPoint(Next, margin, margin + span, Body);
            return spot;
        }

        /// <summary>Whether food here would lie half under a hedge, whose picture is bigger than its square, or behind the rescuers' truck.</summary>
        public bool Covered(Vector2 spot)
        {
            foreach (var square in Map.SquaresOf(MapGrid.Hide))
            {
                var off = spot - Map.Centre(square);
                if (Mathf.Abs(off.x) < Map.cell * 1.35f && Mathf.Abs(off.y) < Map.cell * 1.35f) return true;
            }
            if (!Place.getaway || Place.roadOut == Vector2.zero) return false;
            var truck = spot - Place.roadOut;
            return Mathf.Abs(truck.x) < 72f && truck.y > -116f && truck.y < 0f;
        }

        public void AddFood(Food food)
        {
            foods.Add(food);
            FoodSpawned?.Invoke(food);
        }

        float Next() => (float)random.NextDouble();

        /// <summary>Two keys at once are no faster than one; the stick's way is as long as it should be already.</summary>
        public static Vector2 Pace(Vector2 direction) =>
            direction.x != 0f && direction.y != 0f && direction.sqrMagnitude > 1.001f ? direction * Diagonal : direction;

        /// <summary>How near the edge of the field she can walk: to the fence, or in the Town into the lanes along its thin wall.</summary>
        float Edge => Place.look == PlaceLook.Town ? Mathf.Min(config.fenceMargin, Map.cell + Body) : config.fenceMargin;

        /// <summary>How she moves now, as a share of her full speed: it follows what the player asks for softly.</summary>
        Vector2 walk;

        void Move(float dt, Vector2 direction)
        {
            direction = Pace(direction);
            if (Tiptoe) direction *= config.creepPace;
            direction = walk = Glide.Toward(walk, direction, dt, config.startSeconds, config.stopSeconds);
            float min = Edge, max = config.fieldSize - Edge;
            var next = PlayerPosition + direction * (config.playerSpeed * (1f + Perks[PerkKind.Speed]) * TerrainSpeed * dt);
            var before = PlayerPosition;
            PlayerPosition = Map.Slide(PlayerPosition, new Vector2(Mathf.Clamp(next.x, min, max), Mathf.Clamp(next.y, min, max)), Body);
            // What a wall has stopped is gone, or she would be slow to turn away from it.
            if (Mathf.Abs(PlayerPosition.x - before.x) < 0.001f) walk.x = 0f;
            if (Mathf.Abs(PlayerPosition.y - before.y) < 0.001f) walk.y = 0f;
        }

        void EatFood()
        {
            float reach = config.playerRadius + config.foodRadius;
            for (int i = foods.Count - 1; i >= 0; i--)
            {
                var food = foods[i];
                if (Vector2.Distance(PlayerPosition, food.position) >= reach) continue;
                foods.RemoveAt(i);
                Fed++;
                Hunger = Mathf.Min(100f, Hunger + FoodValue);
                FoodEaten?.Invoke(food);
                Shout("+" + Mathf.RoundToInt(FoodValue), PopKind.Good);
                if (food.type == FoodType.Corn) AteCorn();
                QuestAte(food);
                if (foods.Count < MinFood && !Bushes) SpawnFood(1);
            }
        }
    }
}
