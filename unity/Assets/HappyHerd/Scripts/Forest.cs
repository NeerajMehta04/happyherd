using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Forest, ages 14 to 20: food only on bushes that regrow slowly, a river that is slow to wade (with a
    /// log to cross it), long dark nights and a butcher with a lantern who only comes at night.
    /// </summary>
    public partial class HerdSim
    {
        /// <summary>Food grows only on the bushes here.</summary>
        public bool Bushes => Place.regrowSeconds > 0f;

        /// <summary>Wading in the river (not on the log).</summary>
        public bool InWater => CrateStage == CrateStage.None && Map.KindAt(PlayerPosition) == MapGrid.Water;

        float NightShare => Place.nightShare > 0f ? Place.nightShare : config.nightShare;

        /// <summary>How far into the night the day is, 0 (day) to 1 (the darkest, at the end of the day).</summary>
        public float NightAmount => Mathf.Clamp01((DayTime / config.dayLength - (1f - NightShare)) / Mathf.Max(0.01f, NightShare));

        /// <summary>
        /// How dark the night overlay is now, 0 to 1: the usual dusk deepens slowly to the end of the day; a place
        /// with its own long nights gets properly dark early in the night and stays dark.
        /// </summary>
        public float NightShade
        {
            get
            {
                float amount = NightAmount;
                if (Place.nightShare <= 0f) return amount * amount * config.nightDarkness;
                return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(amount * 2.5f)) * (Place.nightDarkness > 0f ? Place.nightDarkness : config.nightDarkness);
            }
        }

        /// <summary>Night has fallen: the later part of the day.</summary>
        public bool IsNight => NightAmount > 0f;

        public event Action NightFell, DawnBroke;

        readonly Dictionary<Vector2Int, float> bushGrowth = new Dictionary<Vector2Int, float>();
        bool wasNight, toldAboutWater;

        void UpdateForest(float dt)
        {
            if (Bushes) RegrowBushes(dt);

            if (InWater && !toldAboutWater)
            {
                toldAboutWater = true;
                Message?.Invoke("The river is slow to wade. Cross on the log!", 3f);
            }

            bool night = IsNight;
            if (night == wasNight) return;
            wasNight = night;
            if (night)
            {
                NightFell?.Invoke();
                if (Place.nightButchers && Place.butchers && HuntersEnabled)
                {
                    butcherTimer = Mathf.Min(butcherTimer, config.nightButcherDelay);
                    Message?.Invoke("Night falls. A butcher with a lantern is out: hide in the ferns!", 3.5f);
                }
                return;
            }
            DawnBroke?.Invoke();
            if (!Place.nightButchers) return;
            // At first light the lantern butcher goes home.
            bool left = false;
            foreach (var butcher in butchers)
            {
                if (butcher.state != HunterState.Chasing) continue;
                var away = butcher.position - PlayerPosition;
                butcher.state = HunterState.Fleeing;
                butcher.fleeVelocity = (away.sqrMagnitude > 0f ? away.normalized : Vector2.right) * 95f;
                left = true;
            }
            if (left) Message?.Invoke("Dawn! The lantern butcher heads home.", 3f);
        }

        /// <summary>Whether a berry or mushroom is growing on this bush now.</summary>
        bool BushHasFood(Vector2Int bush)
        {
            var centre = Map.Centre(bush);
            float near = Map.cell * 0.6f;
            foreach (var food in foods)
                if ((food.position - centre).sqrMagnitude <= near * near) return true;
            return false;
        }

        /// <summary>Each bare bush grows a new berry or mushroom after a while: slower when food is scarce.</summary>
        void RegrowBushes(float dt)
        {
            float time = Place.regrowSeconds / Mathf.Max(0.1f, SeasonRules.foodPlenty);
            foreach (var bush in Map.SquaresOf(MapGrid.Trough))
            {
                if (BushHasFood(bush)) { bushGrowth[bush] = 0f; continue; }
                bushGrowth.TryGetValue(bush, out float grown);
                grown += dt;
                if (grown >= time) { GrowOn(bush); grown = 0f; }
                bushGrowth[bush] = grown;
            }
        }

        /// <summary>Food on up to this many bare bushes at once (on arriving).</summary>
        void GrowBushes(int count)
        {
            var bare = new List<Vector2Int>();
            foreach (var bush in Map.SquaresOf(MapGrid.Trough))
                if (!BushHasFood(bush)) bare.Add(bush);
            for (int i = 0; i < count && bare.Count > 0; i++)
            {
                int pick = Mathf.Min(bare.Count - 1, (int)(Next() * bare.Count));
                GrowOn(bare[pick]);
                bare.RemoveAt(pick);
            }
        }

        void GrowOn(Vector2Int bush)
        {
            AddFood(new Food
            {
                position = Map.Centre(bush) + new Vector2(0f, -3f),
                type = Next() > 0.5f ? FoodType.Berry : FoodType.Mushroom,
                bobPhase = Next() * Mathf.PI * 2f,
            });
        }
    }
}
