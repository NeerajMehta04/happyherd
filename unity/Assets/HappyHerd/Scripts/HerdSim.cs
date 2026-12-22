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
        /// <summary>Text for the message banner and how many seconds to show it.</summary>
        public event Action<string, float> Message;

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
            ResetHunterTimers();
        }

        public void Start()
        {
            SpawnFood(Level.foodInit);
            SelectLifeQuests();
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
        }

        /// <param name="direction">Each axis is -1, 0 or 1 (or more if keys and touch agree), y down.</param>
        public void Step(float dt, Vector2 direction)
        {
            if (Phase != Phase.Playing) return;
            if (Getaway != null) { StepGetaway(dt, direction); return; }   // on the road, the field waits
            float real = dt;
            // A visitor has just arrived: the world slows while their task is shown.
            if (Introducing) { Visitor.intro += real; dt *= config.questIntroTimeScale; }
            dt *= TimeScale;   // the world crawls while she nurses; the crate and the baby keep real time
            CalmLeft = Mathf.Max(0f, CalmLeft - real);
            elapsed += dt;
            if (CrateStage == CrateStage.None) Move(dt, direction);
            else PlayerPosition = CratePosition;
            Grow(dt);
            if (Phase != Phase.Playing) return;
            UpdatePlace(dt);
            if (Getaway != null) return;
            UpdateNeeds(dt);
            if (Phase != Phase.Playing) return;
            UpdateDay(dt);
            UpdateSeason();
            UpdateTerrain(dt);
            UpdateForest(dt);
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

        void Grow(float dt)
        {
            Age = Mathf.Min(config.lifespanYears, Age + dt / (config.daysPerYear * config.dayLength));
            if (Age >= config.lifespanYears) EndLife(Phase.Nirvana, LifeEnd.Safe);
        }

        void UpdateNeeds(float dt)
        {
            Hunger = Mathf.Max(0f, Hunger - config.hungerDrain * SeasonRules.hungerDrain * (1f - Perks[PerkKind.SlowHunger]) * dt);
            if (Hunger == 0f)
            {
                Life = Mathf.Max(0f, Life - config.starveDamage * dt);
                if (Life <= 0f) { EndLife(Phase.GameOver, LifeEnd.Starved); return; }
            }
            Happy = Hunger > config.happyAbove
                ? Mathf.Min(MaxHappy, Happy + config.happyGain * (1f + Perks[PerkKind.HappyGain]) * dt)
                : Mathf.Max(0f, Happy - config.happyLoss * dt);

            if (Hunger < config.starveWarningBelow && Mathf.FloorToInt(elapsed / 2f) % 2 == 0 && elapsed % 2f < 0.08f)
                Message?.Invoke("Starving! Find food!", 1.5f);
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
            // Not under a hedge, where she could not see it.
            var spot = Map.RandomPoint(Next, margin, margin + span, Body);
            for (int tries = 0; tries < 8 && Map.KindAt(spot) == MapGrid.Hide; tries++) spot = Map.RandomPoint(Next, margin, margin + span, Body);
            return spot;
        }

        public void AddFood(Food food)
        {
            foods.Add(food);
            FoodSpawned?.Invoke(food);
        }

        float Next() => (float)random.NextDouble();

        void Move(float dt, Vector2 direction)
        {
            if (direction.x != 0f && direction.y != 0f) direction *= Diagonal;
            float min = config.fenceMargin, max = config.fieldSize - config.fenceMargin;
            var next = PlayerPosition + direction * (config.playerSpeed * (1f + Perks[PerkKind.Speed]) * TerrainSpeed * dt);
            PlayerPosition = Map.Slide(PlayerPosition, new Vector2(Mathf.Clamp(next.x, min, max), Mathf.Clamp(next.y, min, max)), Body);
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
                var praise = food.type == FoodType.Golden ? "Golden food! +" : food.type == FoodType.Apple ? "Yummy! +"
                    : food.type == FoodType.Berry ? "Berries! +" : food.type == FoodType.Mushroom ? "Mushroom! +"
                    : food.type == FoodType.Corn ? "Corn! +" : "Crunch! +";
                Message?.Invoke(praise + Mathf.RoundToInt(FoodValue), 2f);
                if (food.type == FoodType.Corn) AteCorn();
                QuestAte(food);
                if (foods.Count < MinFood && !Bushes) SpawnFood(1);
            }
        }
    }
}
