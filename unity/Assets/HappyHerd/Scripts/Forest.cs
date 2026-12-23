using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A hunter up in a tree stand at dawn or dusk, watching the corn below.</summary>
    public class StandHunter
    {
        public Vector2Int square;
        public Vector2 position;
        /// <summary>Where he looks: towards his corn (y down).</summary>
        public Vector2 facing = Vector2.down;
        /// <summary>How far his aim has got, 0 to 1: at 1 he shoots.</summary>
        public float aim;
        /// <summary>Seconds until he can aim again after a shot.</summary>
        public float reload;
        /// <summary>She is in his sight now.</summary>
        public bool sees;
        public float time;
    }

    public enum DeerState { Grazing, Alert, Running }

    public class Deer
    {
        public Vector2 position, target, run;
        public DeerState state;
        public float timer;
    }

    /// <summary>
    /// The Forest, ages 14 to 20: food only on bushes that regrow slowly, a river that is slow to wade (with a
    /// log to cross it) and ferns to hide in. At dawn and dusk hunters sit in tree stands over piles of corn: a
    /// hunter who keeps her in sight shoots. Jays scold near a hunter and deer bolt from him, so she can tell
    /// which stands are taken. The nights are long and dark, and safe: the hunters go home.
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

        float DayFraction => DayTime / config.dayLength;
        bool IsDawn => DayFraction < config.huntShare;
        bool IsDusk => DayFraction >= 1f - NightShare - config.huntShare && DayFraction < 1f - NightShare;

        /// <summary>Dawn or dusk in a place with tree stands: the hours hunters sit in them.</summary>
        public bool HuntingHours => Place.treeStands && (IsDawn || IsDusk);

        /// <summary>The low gold light of dawn and dusk, 0 to 1, for the tint over the field.</summary>
        public float HuntingLight
        {
            get
            {
                if (!Place.treeStands) return 0f;
                float share = Mathf.Max(0.01f, config.huntShare);
                if (IsDawn) return Mathf.Sin(Mathf.PI * DayFraction / share);
                if (IsDusk) return Mathf.Sin(Mathf.PI * (DayFraction - (1f - NightShare - share)) / share);
                return 0f;
            }
        }

        public event Action HuntersClimbedUp, HuntersWentHome;
        /// <summary>A hunter in a stand shot at her, and how much life it cost.</summary>
        public event Action<StandHunter, float> Shot;

        readonly List<StandHunter> standHunters = new List<StandHunter>();
        readonly List<Deer> deer = new List<Deer>();
        public IReadOnlyList<StandHunter> StandHunters => standHunters;
        public IReadOnlyList<Deer> Herd => deer;

        readonly Dictionary<Vector2Int, float> bushGrowth = new Dictionary<Vector2Int, float>();
        bool toldAboutWater, toldAboutCorn, forestReady;
        int mannedWindow = -1;
        float standCalm;

        /// <summary>A new place: no one in the stands yet, and the deer graze where they like.</summary>
        void ArriveInForest()
        {
            standHunters.Clear();
            deer.Clear();
            bushGrowth.Clear();
            forestReady = false;
            mannedWindow = -1;
            standCalm = config.arrivalCalmSeconds;
        }

        void UpdateForest(float dt)
        {
            if (!forestReady) SetUpForest();
            if (Bushes) RegrowBushes(dt);

            if (InWater && !toldAboutWater)
            {
                toldAboutWater = true;
                Tip("river", "The river is slow to wade. Cross on the log!", 3f);
            }
            UpdateStands(dt);
            UpdateDeer(dt);
        }

        void SetUpForest()
        {
            forestReady = true;
            for (int i = 0; i < Place.deer; i++)
            {
                var spot = PlayerPosition;
                for (int tries = 0; tries < 30; tries++)
                {
                    spot = Map.RandomPoint(Next, config.fenceMargin, config.fieldSize - config.fenceMargin, Body);
                    char kind = Map.KindAt(spot);
                    if (kind == MapGrid.Floor && (spot - PlayerPosition).magnitude > 90f) break;
                }
                deer.Add(new Deer { position = spot, target = spot, timer = Next() * 3f });
            }
        }

        // ---- The tree stands ----

        /// <summary>Which dawn or dusk it is, so each one fills the stands once.</summary>
        int HuntingWindow => Day * 2 + (IsDusk ? 1 : 0);

        void UpdateStands(float dt)
        {
            standCalm -= dt;
            if (!HuntingHours || !HuntersEnabled)
            {
                if (standHunters.Count == 0) return;
                standHunters.Clear();
                HuntersWentHome?.Invoke();
                Message?.Invoke(IsNight ? "Night falls. The hunters went home: safe till dawn." : "The hunters went home.", 3f);
                return;
            }
            if (mannedWindow != HuntingWindow && standCalm <= 0f) ClimbUp();
            foreach (var hunter in standHunters) Watch(hunter, dt);
        }

        /// <summary>Hunters take some of the stands, more in a busy season, each looking at his corn.</summary>
        void ClimbUp()
        {
            mannedWindow = HuntingWindow;
            var stands = new List<Vector2Int>(Map.SquaresOf(MapGrid.Stand));
            if (stands.Count == 0) return;
            int count = Mathf.Clamp(Mathf.RoundToInt(config.huntersInStands * SeasonRules.hunterRate), 1, stands.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Mathf.Min(stands.Count - 1, (int)(Next() * stands.Count));
                standHunters.Add(TakeStand(stands[pick]));
                stands.RemoveAt(pick);
            }
            HuntersClimbedUp?.Invoke();
            Message?.Invoke((IsDawn ? "Dawn" : "Dusk") + ": hunters are up in the tree stands.", 3f);
            Tip("stands", "The jays and the deer show where they are. Stay out of sight!", 4f);
        }

        /// <summary>A hunter up in this stand, looking towards the nearest corn.</summary>
        public StandHunter TakeStand(Vector2Int square)
        {
            var at = Map.Centre(square);
            Vector2? corn = null;
            foreach (var bait in Map.SquaresOf(MapGrid.Bait))
                if (corn == null || (Map.Centre(bait) - at).sqrMagnitude < (corn.Value - at).sqrMagnitude) corn = Map.Centre(bait);
            var facing = corn is Vector2 c && c != at ? (c - at).normalized : Vector2.down;
            return new StandHunter { square = square, position = at, facing = facing };
        }

        /// <summary>Puts a hunter in a stand now (for tests and the editor).</summary>
        public StandHunter AddStandHunter(Vector2Int square)
        {
            var hunter = TakeStand(square);
            standHunters.Add(hunter);
            mannedWindow = HuntingWindow;
            return hunter;
        }

        /// <summary>Whether a hunter in this stand would see a point: near enough, in his view, and no tree between.</summary>
        public bool StandCovers(StandHunter hunter, Vector2 point)
        {
            var to = point - hunter.position;
            float distance = to.magnitude;
            if (distance > config.standRange || distance < 1f) return false;
            if (Vector2.Angle(hunter.facing, to) > config.standAngle) return false;
            return Map.Clear(hunter.position, point, fromInside: true);
        }

        public bool StandSees(StandHunter hunter) =>
            CrateStage == CrateStage.None && !Hidden && StandCovers(hunter, PlayerPosition);

        float AimSeconds => config.standAimSeconds / Mathf.Max(0.1f, Level.speedMultiplier * SeasonRules.hunterSpeed);

        /// <summary>While she stays in his sight his aim steadies (the red line fills); out of it, it slips back.</summary>
        void Watch(StandHunter hunter, float dt)
        {
            hunter.time += dt;
            bool before = hunter.sees;
            hunter.sees = StandSees(hunter);
            if (hunter.reload > 0f)
            {
                hunter.reload -= dt;
                hunter.aim = 0f;
                return;
            }
            if (hunter.sees && !before && hunter.aim <= 0f)
            {
                Alarm(hunter.position);
                Shout("Hide!", PopKind.Bad);
                Tip("aim", "When a hunter aims, get behind a tree or into the ferns.", 2.5f);
            }
            hunter.aim = hunter.sees
                ? hunter.aim + dt / AimSeconds
                : Mathf.Max(0f, hunter.aim - dt * 2f / AimSeconds);
            if (hunter.aim >= 1f) Shoot(hunter);
        }

        void Shoot(StandHunter hunter)
        {
            if (CalmLeft > 0f) { hunter.aim = 0f; return; }   // holding back after a rescue
            hunter.aim = 0f;
            hunter.reload = config.standReload;
            float damage = Level.damage * (1f - Perks[PerkKind.ThickSkin]);
            Life = Mathf.Max(0f, Life - damage);
            QuestHit();
            Shot?.Invoke(hunter, damage);
            Shout($"BANG! -{damage:0} life", PopKind.Bad);
            foreach (var d in deer) Bolt(d, hunter.position);   // every deer in the forest runs at a shot
            if (Life <= 0f) EndLife(Phase.GameOver, LifeEnd.Struck);
        }

        /// <summary>A hunter up in a stand within reach of her Oink: it can't scare him down.</summary>
        bool StandWithinOink()
        {
            foreach (var hunter in standHunters)
                if ((hunter.position - PlayerPosition).magnitude < BlastReach) return true;
            return false;
        }

        // ---- The deer ----

        void UpdateDeer(float dt)
        {
            foreach (var d in deer)
            {
                d.timer -= dt;
                switch (d.state)
                {
                    case DeerState.Grazing:
                        if (NearHunter(d) is Vector2 hunter) { Bolt(d, hunter); break; }
                        if (d.timer <= 0f)
                        {
                            // A few steps to a fresh patch, then a while with the head down.
                            var wander = d.position + new Vector2(Next() - 0.5f, Next() - 0.5f) * 70f;
                            d.target = Map.NearestOpen(Inside(wander, 30f), Body);
                            d.timer = 2f + Next() * 3f;
                        }
                        var step = d.target - d.position;
                        if (step.magnitude > 1f) d.position = Map.Slide(d.position, d.position + step.normalized * Mathf.Min(step.magnitude, 16f * dt), Body * 0.8f);
                        break;
                    case DeerState.Alert:
                        // A stamp and a flash of the white tail, then away.
                        if (d.timer <= 0f) { d.state = DeerState.Running; d.timer = 1.6f; }
                        break;
                    case DeerState.Running:
                        float speed = config.deerRunSpeed * (Map.KindAt(d.position) == MapGrid.Water ? config.hunterWaterSpeed : 1f);
                        var from = d.position;
                        d.position = Inside(Map.Slide(from, from + d.run * (speed * dt), Body * 0.8f), 20f);
                        // Blocked by trees: try a turn.
                        if ((d.position - from).magnitude < speed * dt * 0.3f) d.run = new Vector2(-d.run.y, d.run.x);
                        if (d.timer <= 0f)
                        {
                            d.state = DeerState.Grazing;
                            d.target = d.position;
                            d.timer = 1.5f + Next() * 2f;
                        }
                        break;
                }
            }
        }

        /// <summary>A hunter in his stand close enough to frighten this deer, if any.</summary>
        Vector2? NearHunter(Deer d)
        {
            foreach (var hunter in standHunters)
                if ((hunter.position - d.position).magnitude < config.deerAlertRange) return hunter.position;
            return null;
        }

        void Bolt(Deer d, Vector2 from)
        {
            if (d.state != DeerState.Grazing) return;
            var away = d.position - from;
            d.run = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.right;
            d.state = DeerState.Alert;
            d.timer = 0.6f;
        }

        // ---- Bushes and corn ----

        /// <summary>Whether something to eat lies on this square now.</summary>
        bool HasFoodOn(Vector2Int square)
        {
            var centre = Map.Centre(square);
            float near = Map.cell * 0.6f;
            foreach (var food in foods)
                if ((food.position - centre).sqrMagnitude <= near * near) return true;
            return false;
        }

        /// <summary>
        /// Each bare bush grows a new berry or mushroom after a while (slower when food is scarce); the hunters
        /// put the corn under their stands out again much sooner.
        /// </summary>
        void RegrowBushes(float dt)
        {
            float time = Place.regrowSeconds / Mathf.Max(0.1f, SeasonRules.foodPlenty);
            Regrow(MapGrid.Trough, time, dt);
            Regrow(MapGrid.Bait, config.baitSeconds, dt);
        }

        void Regrow(char kind, float time, float dt)
        {
            foreach (var square in Map.SquaresOf(kind))
            {
                if (HasFoodOn(square)) { bushGrowth[square] = 0f; continue; }
                bushGrowth.TryGetValue(square, out float grown);
                grown += dt;
                if (grown >= time) { GrowOn(square); grown = 0f; }
                bushGrowth[square] = grown;
            }
        }

        /// <summary>Food on up to this many bare bushes at once (on arriving), and corn under every stand.</summary>
        void GrowBushes(int count)
        {
            var bare = new List<Vector2Int>();
            foreach (var bush in Map.SquaresOf(MapGrid.Trough))
                if (!HasFoodOn(bush)) bare.Add(bush);
            for (int i = 0; i < count && bare.Count > 0; i++)
            {
                int pick = Mathf.Min(bare.Count - 1, (int)(Next() * bare.Count));
                GrowOn(bare[pick]);
                bare.RemoveAt(pick);
            }
            foreach (var bait in Map.SquaresOf(MapGrid.Bait))
                if (!HasFoodOn(bait)) GrowOn(bait);
        }

        void GrowOn(Vector2Int square)
        {
            bool corn = Map.At(square.x, square.y) == MapGrid.Bait;
            AddFood(new Food
            {
                position = Map.Centre(square) + new Vector2(0f, -3f),
                type = corn ? FoodType.Corn : Next() > 0.5f ? FoodType.Berry : FoodType.Mushroom,
                bobPhase = Next() * Mathf.PI * 2f,
            });
        }

        /// <summary>The first corn she eats: it is the hunters' bait.</summary>
        void AteCorn()
        {
            if (toldAboutCorn) return;
            toldAboutCorn = true;
            Tip("corn", "Corn is the hunters' bait: eat it when the stands are empty.", 3.5f);
        }
    }
}
