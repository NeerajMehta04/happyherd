using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    public enum HunterState { Chasing, Grabbing, Fleeing, Done }

    public class Hunter
    {
        public Vector2 position;
        public HunterState state = HunterState.Chasing;
        public float cooldown;
        public float time;
        public Vector2 fleeVelocity;
    }

    public class Butcher : Hunter { }

    public class Farmer : Hunter
    {
        public float grabTime;
        public bool blasted;
    }

    public class TakenBaby
    {
        public float timer;
    }

    /// <summary>Butchers, farmers, taken babies and the Oink Blast, ported from GameScene.js.</summary>
    public partial class HerdSim
    {
        readonly List<Butcher> butchers = new List<Butcher>();
        readonly List<Farmer> farmers = new List<Farmer>();
        readonly List<TakenBaby> takenBabies = new List<TakenBaby>();
        float butcherTimer, farmerTimer;

        public IReadOnlyList<Butcher> Butchers => butchers;
        public IReadOnlyList<Farmer> Farmers => farmers;
        public IReadOnlyList<TakenBaby> TakenBabies => takenBabies;
        /// <summary>Turned off by tests that are about something else.</summary>
        public bool HuntersEnabled { get; set; } = true;
        public int BabiesTaken { get; private set; }
        public float BlastCooldown { get; private set; }

        public Difficulty Difficulty { get; set; }
        GameConfig.DifficultySettings Level => config.For(Difficulty);
        public float BlastRecharge => Level.blastCooldown * (1f - Perks[PerkKind.BlastRecharge]);
        public float BlastReach => config.blastRange * (1f + Perks[PerkKind.BlastRange]) * (IsSuper ? config.superRange : 1f);
        public float BabyDuration => config.babySeconds * (1f + Perks[PerkKind.BabyTime]);

        /// <summary>Damage dealt and the angle of the blow (radians, y down).</summary>
        public event Action<float, float> Struck;
        public event Action BabyGrabbed;
        public event Action BabyLost;
        public event Action Blasted;
        public event Action<Hunter> ScaredOff;

        void ResetHunterTimers()
        {
            butcherTimer = config.butcherMinAge * config.daysPerYear * config.dayLength + config.firstButcherDelay;
            farmerTimer = 2f + Next() * 3f;
        }

        public Butcher AddButcher(Vector2 position)
        {
            var butcher = new Butcher { position = position };
            butchers.Add(butcher);
            return butcher;
        }

        public Farmer AddFarmer(Vector2 position)
        {
            var farmer = new Farmer { position = position };
            farmers.Add(farmer);
            return farmer;
        }

        /// <summary>A spot on the fence where a hunter can stand (tries again if a wall is there).</summary>
        Vector2 RandomEdgePoint()
        {
            var point = EdgePoint();
            for (int tries = 0; tries < 12 && !Map.Fits(point, Body); tries++) point = EdgePoint();
            return Map.NearestOpen(point, Body);
        }

        Vector2 EdgePoint()
        {
            float m = config.fenceMargin, size = config.fieldSize, along = m + Next() * (size - m * 2f);
            switch ((int)(Next() * 4f) % 4)
            {
                case 0: return new Vector2(along, m);
                case 1: return new Vector2(size - m, along);
                case 2: return new Vector2(along, size - m);
                default: return new Vector2(m, along);
            }
        }

        public int MaxButchers =>
            Difficulty == Difficulty.Medium && Age >= 15f ? 2 :
            Difficulty == Difficulty.Hard && Age >= 10f ? 2 : 1;

        public float HunterSpeed => (15f + Age * 18f) * Level.speedMultiplier * SeasonRules.hunterSpeed;

        void UpdateFarmers(float dt)
        {
            // The sow can't conceive from farmerMaxAge on, so farmers only come before it.
            if (HuntersEnabled && Place.farmers && Age >= config.farmerMinAge && Age < config.farmerMaxAge)
            {
                farmerTimer -= dt * SeasonRules.hunterRate;
                if (farmers.Count < Level.maxFarmers && farmerTimer <= 0f)
                {
                    AddFarmer(RandomEdgePoint());
                    if (Next() < Level.raidChance && Place.butchers)
                    {
                        AddButcher(RandomEdgePoint());
                        SpawnHay();
                        Message?.Invoke("Raiding party!", 2f);
                    }
                    farmerTimer = Level.respawn * 0.9f;
                }
            }

            for (int i = farmers.Count - 1; i >= 0; i--)
            {
                var farmer = farmers[i];
                farmer.time += dt;
                if (farmer.state == HunterState.Chasing && Age >= config.farmerMaxAge) GiveUp(farmer);
                else if (farmer.state == HunterState.Chasing) Chase(farmer, dt);
                else if (farmer.state == HunterState.Grabbing)
                {
                    farmer.grabTime -= dt;
                    if (farmer.grabTime <= 0f) farmer.state = HunterState.Fleeing;
                }
                else if (farmer.state == HunterState.Fleeing) Flee(farmer, dt);
                else { farmers.RemoveAt(i); continue; }
                KeepNearField(farmer);
            }
        }

        /// <summary>
        /// While she hides in the hay a hunter loses her and slowly walks away. When the hay
        /// is gone (or she steps out) the chase carries on. Returns true while she is hidden.
        /// </summary>
        bool BackAway(Hunter hunter, float dt)
        {
            if (!Hidden) return false;
            var away = hunter.position - PlayerPosition;
            away = away.sqrMagnitude > 1f ? away.normalized : new Vector2(Next() - 0.5f, Next() - 0.5f).normalized;
            Walk(hunter, away * (config.hideLeaveSpeed * dt));
            return true;
        }

        void GiveUp(Farmer farmer)
        {
            var away = farmer.position - PlayerPosition;
            away = away.sqrMagnitude > 0f ? away.normalized : Vector2.right;
            farmer.state = HunterState.Fleeing;
            farmer.fleeVelocity = away * 95f;
        }

        void Chase(Farmer farmer, float dt)
        {
            if (BackAway(farmer, dt)) return;
            var toPig = PlayerPosition - farmer.position;
            float distance = toPig.magnitude;
            if (distance > 2f) Walk(farmer, Map.Toward(farmer.position, PlayerPosition) * (HunterSpeed * dt));
            if (distance >= config.hunterRadius + config.playerRadius) return;
            // One crate at a time: a farmer who finds her already locked in gives up.
            if (CrateStage != CrateStage.None) { GiveUp(farmer); return; }

            takenBabies.Add(new TakenBaby { timer = BabyDuration });
            BabiesTaken++;
            farmer.state = HunterState.Grabbing;
            farmer.grabTime = 0.65f;
            var away = farmer.position - PlayerPosition;
            away = away.sqrMagnitude > 0f ? away.normalized : Vector2.right;
            farmer.fleeVelocity = away * 95f + new Vector2(Next() - 0.5f, Next() - 0.5f) * 25f;
            BabyGrabbed?.Invoke();
            CloseCrate();
        }

        void UpdateButchers(float dt)
        {
            if (HuntersEnabled && Place.butchers && Age >= config.butcherMinAge)
            {
                butcherTimer -= dt * SeasonRules.hunterRate;
                if (butchers.Count < MaxButchers && butcherTimer <= 0f)
                {
                    bool lone = Age >= config.farmerMaxAge;
                    if (lone || Next() < 0.2f)
                    {
                        AddButcher(RandomEdgePoint());
                        SpawnHay();
                    }
                    butcherTimer = Level.respawn * (lone ? 1f : 3f);
                }
            }

            for (int i = butchers.Count - 1; i >= 0; i--)
            {
                var butcher = butchers[i];
                butcher.time += dt;
                if (butcher.state == HunterState.Chasing) Chase(butcher, dt);
                else if (butcher.state == HunterState.Fleeing) Flee(butcher, dt);
                else { butchers.RemoveAt(i); continue; }
                KeepNearField(butcher);
            }
        }

        void Chase(Butcher butcher, float dt)
        {
            var toPig = PlayerPosition - butcher.position;
            float distance = toPig.magnitude;
            var heading = distance > 0f ? toPig / distance : Vector2.zero;
            if (BackAway(butcher, dt))
            {
                butcher.cooldown = Mathf.Max(0f, butcher.cooldown - dt);
                return;
            }
            if (butcher.cooldown > 0f)
            {
                butcher.cooldown -= dt;
                Walk(butcher, -heading * (18f * dt));
                return;
            }
            if (distance > 2f) Walk(butcher, Map.Toward(butcher.position, PlayerPosition) * (HunterSpeed * dt));
            if (distance >= config.hunterRadius + config.playerRadius) return;

            float damage = Level.damage * (1f - Perks[PerkKind.ThickSkin]);
            Life = Mathf.Max(0f, Life - damage);
            butcher.cooldown = 2.5f;
            QuestHit();
            Struck?.Invoke(damage, Mathf.Atan2(toPig.y, toPig.x));
            Message?.Invoke($"Strike! -{damage:0.#} life", 2f);
            if (Life <= 0f) EndLife(Phase.GameOver, LifeEnd.Struck);
        }

        /// <summary>Moves a hunter, stopping at walls and sliding along them. Returns how far he got.</summary>
        float Walk(Hunter hunter, Vector2 move)
        {
            var from = hunter.position;
            hunter.position = Map.Slide(from, from + move, Body);
            return (hunter.position - from).magnitude;
        }

        void Flee(Hunter hunter, float dt)
        {
            var move = hunter.fleeVelocity * dt;
            // Running into a wall, he gives up and slips away rather than standing there.
            if (Walk(hunter, move) < move.magnitude * 0.2f) { hunter.state = HunterState.Done; return; }
            float min = config.fenceMargin - 50f, max = config.fieldSize - config.fenceMargin + 50f;
            var p = hunter.position;
            if (p.x < min || p.x > max || p.y < min || p.y > max) hunter.state = HunterState.Done;
        }

        void KeepNearField(Hunter hunter)
        {
            float min = config.fenceMargin - 60f, max = config.fieldSize - config.fenceMargin + 60f;
            hunter.position = new Vector2(
                Mathf.Clamp(hunter.position.x, min, max), Mathf.Clamp(hunter.position.y, min, max));
        }

        void UpdateTakenBabies(float dt)
        {
            for (int i = takenBabies.Count - 1; i >= 0; i--)
            {
                takenBabies[i].timer -= dt;
                if (takenBabies[i].timer > 0f) continue;
                takenBabies.RemoveAt(i);
                MaxLife = Mathf.Max(config.minMaxLife, MaxLife - config.babyLifeLoss);
                MaxHappy = Mathf.Max(config.minMaxHappy, MaxHappy - config.babyHappyLoss);
                Life = Mathf.Min(Life, MaxLife);
                Happy = Mathf.Min(Happy, MaxHappy);
                BabyLost?.Invoke();
                Message?.Invoke("Baby lost. Max life & joy reduced forever.", 4.5f);
            }
        }

        /// <summary>Oink Blast: scares off every chasing hunter in range.</summary>
        public bool Blast()
        {
            if (BlastCooldown > 0f || Phase != Phase.Playing) return false;
            if (CrateStage == CrateStage.Nursing)
            {
                Message?.Invoke("The crate is locked while she nurses.", 1.8f);
                return false;
            }
            bool breaksCrate = CrateStage == CrateStage.Weaned;
            BlastCooldown = IsSuper ? config.superCooldown : BlastRecharge;
            Blasted?.Invoke();
            QuestBlast();

            int scaredButchers = 0, scaredFarmers = 0;
            foreach (var butcher in butchers)
                if (Scare(butcher)) scaredButchers++;
            foreach (var farmer in farmers)
                if (Scare(farmer)) { farmer.blasted = true; scaredFarmers++; }

            if (scaredButchers + scaredFarmers == 0) Message?.Invoke(BlastName + "! No one in range.", 1.8f);
            else if (scaredFarmers > 0 && scaredButchers > 0) Message?.Invoke(BlastName + "! Farmer and butcher ran away!", 3f);
            else if (scaredFarmers > 0) Message?.Invoke(BlastName + "! Farmer got dizzy and ran away!", 3f);
            else Message?.Invoke($"{BlastName}! {scaredButchers} butcher{(scaredButchers > 1 ? "s" : "")} fled!", 3f);
            if (breaksCrate) BreakCrate();
            return true;
        }

        bool Scare(Hunter hunter)
        {
            var away = hunter.position - PlayerPosition;
            if (hunter.state != HunterState.Chasing || away.magnitude >= BlastReach) return false;
            hunter.state = HunterState.Fleeing;
            away = away.sqrMagnitude > 0f ? away.normalized : Vector2.right;
            hunter.fleeVelocity = away * 185f + new Vector2(Next() - 0.5f, Next() - 0.5f) * 40f;
            ScaredOff?.Invoke(hunter);
            return true;
        }
    }
}
