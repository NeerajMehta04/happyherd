using System;
using UnityEngine;

namespace HappyHerd
{
    public class HayPile
    {
        public Vector2 position;
        public float timeLeft;
        public float age;
    }

    /// <summary>
    /// Places on the field that matter. Mud wallows are fixed: standing in one makes her happy, but slows her.
    /// A pile of hay appears for a short while when a butcher arrives; hiding in it makes butchers lose her.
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
            Hay = new HayPile { position = position, timeLeft = config.haySeconds };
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

            bool inHay = Hay != null && (PlayerPosition - Hay.position).magnitude <= config.hayRadius;
            bool hidden = inHay || InHedge;
            if (hidden && !Hidden && (butchers.Count > 0 || farmers.Count > 0 || standHunters.Count > 0))
            {
                Shout("Hidden!", PopKind.Good);
                if (standHunters.Count > 0) Tip("ferns", "The hunters can't see her in the ferns.", 2.5f);
                else Tip("hidden", $"They lose her in the {(inHay ? "hay" : "hedge")} and slowly walk away.", 2.5f);
            }
            Hidden = hidden;
        }
    }
}
