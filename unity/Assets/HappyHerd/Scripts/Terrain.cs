using System;
using UnityEngine;

namespace HappyHerd
{
    public class HayPile
    {
        public Vector2 position;
        /// <summary>Until the last straw is gone; it hides her while more than <see cref="thin"/> is left.</summary>
        public float timeLeft;
        public float thin, whole, age;
        /// <summary>The way the wind blows: 1 to the right, -1 to the left.</summary>
        public float wind = 1f;

        public bool Hides => timeLeft > thin;
        /// <summary>How much is left, 1 to 0.</summary>
        public float Left => whole > 0f ? Mathf.Clamp01(timeLeft / whole) : 0f;
        /// <summary>
        /// The pile's height and width as shares of the whole one: it settles slowly while it hides her, then goes
        /// quickly, so it shows when it no longer does.
        /// </summary>
        public float Height => Hides
            ? Mathf.Lerp(0.62f, 1f, (timeLeft - thin) / Mathf.Max(0.01f, whole - thin))
            : Mathf.Lerp(0.08f, 0.62f, Mathf.Pow(Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, thin)), 2.2f));
        public float Width => Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(Left));
    }

    /// <summary>
    /// Places on the field that matter. Mud wallows are fixed: standing in one makes her happy, but slows her.
    /// A pile of hay appears when a butcher arrives; hiding in it makes butchers lose her, but the wind takes it: soon
    /// it is too thin to hide in, and then it is gone.
    /// </summary>
    public partial class HerdSim
    {
        public HayPile Hay { get; private set; }
        public bool InMud { get; private set; }
        public bool Hidden { get; private set; }
        public event Action HayAppeared, HayGone;

        bool toldAboutMud;

        public bool IsMud(Vector2 point)
        {
            if (!Place.mud) return false;
            foreach (var spot in config.mudSpots)
                if ((point - spot).sqrMagnitude <= config.mudRadius * config.mudRadius) return true;
            return false;
        }

        float TerrainSpeed => InMud ? config.mudSpeed : InWater ? config.waterSpeed : 1f;

        /// <summary>In a hedge (H on the map): a hiding place that never runs out.</summary>
        public bool InHedge => CrateStage == CrateStage.None && Map.KindAt(PlayerPosition) == MapGrid.Hide;

        public void AddHay(Vector2 position)
        {
            float whole = config.haySeconds + config.hayThinSeconds;
            // It blows across the open field, where it shows.
            Hay = new HayPile { position = position, timeLeft = whole, whole = whole, thin = config.hayThinSeconds, wind = position.x < config.fieldSize / 2f ? 1f : -1f };
            HayAppeared?.Invoke();
        }

        /// <summary>A hay pile at a random spot away from the pig, unless one is already there.</summary>
        void SpawnHay()
        {
            if (Hay != null || !Place.hay) return;
            float margin = config.foodSpawnMargin, span = config.fieldSize - margin * 2f;
            var spot = Vector2.zero;
            for (int tries = 0; tries < 12; tries++)
            {
                spot = Map.RandomPoint(Next, margin, margin + span, Body);
                if ((spot - PlayerPosition).magnitude >= 90f) break;
            }
            AddHay(spot);
            Tip("hay", "A pile of hay appeared! Hide in it from the butcher.", 3.5f, "A pile of hay appeared!");
        }

        void UpdateTerrain(float dt)
        {
            InMud = CrateStage == CrateStage.None && IsMud(PlayerPosition);
            if (InMud)
            {
                Happy = Mathf.Min(MaxHappy, Happy + config.mudHappyPerSecond * dt);
                if (!toldAboutMud)
                {
                    toldAboutMud = true;
                    Shout("Mud bath!", PopKind.Good);
                    Tip("mud", "Mud cheers her up, but she moves slowly in it.", 3f);
                }
            }

            if (Hay != null)
            {
                Hay.age += dt;
                Hay.timeLeft -= dt;
                if (Hay.timeLeft <= 0f) { Hay = null; HayGone?.Invoke(); }
            }

            bool inHay = Hay != null && Hay.Hides && (PlayerPosition - Hay.position).magnitude <= config.hayRadius;
            bool hidden = inHay || InHedge;
            bool hunted = butchers.Count > 0 || farmers.Count > 0 || standHunters.Count > 0;
            if (hidden && !Hidden && hunted)
            {
                Shout("Hidden!", PopKind.Good);
                if (standHunters.Count > 0) Tip("ferns", "The hunters can't see her in the ferns.", 2.5f);
                else Tip("hidden", $"They lose her in the {(inHay ? "hay" : "hedge")} and slowly walk away.", 2.5f);
            }
            else if (!hidden && Hidden && hunted && Hay != null && !Hay.Hides && (PlayerPosition - Hay.position).magnitude <= config.hayRadius)
                Shout("The hay blew away!", PopKind.Bad);
            Hidden = hidden;
            LeaveRocks(dt);
        }

        /// <summary>Winter has come: what lay where a rock shows now lies beside it.</summary>
        void ClearRocks()
        {
            foreach (var food in foods) food.position = Map.BesideRocks(food.position, Body);
            if (Visitor != null) Visitor.target = Map.BesideRocks(Visitor.target, Body);
        }

        /// <summary>Whoever stands where a rock comes up is eased off it.</summary>
        void LeaveRocks(float dt)
        {
            if (CrateStage != CrateStage.None) return;
            PlayerPosition = Vector2.MoveTowards(PlayerPosition, Map.BesideRocks(PlayerPosition, Body), 60f * dt);
        }
    }
}
