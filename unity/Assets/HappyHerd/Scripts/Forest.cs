using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A hunter up in a tree stand at dawn or dusk, watching the corn below; or one who climbed down to look for her.</summary>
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
        /// <summary>Seconds until he turns to look the other way; he does not turn when only trees are there.</summary>
        public float turnIn;
        public bool turns;
        /// <summary>Seconds he can't aim: her Oink made him jump.</summary>
        public float startled;
        /// <summary>He climbed down and follows her tracks: he walks to where she was when he last looked at them.</summary>
        public bool onFoot;
        public Vector2 tracks;
        public float tracksIn;
        /// <summary>Seconds left of running home, scared off by an Oink (0: he isn't).</summary>
        public float fleeing;
        public Vector2 away;
        /// <summary>How long he runs before he is out of sight.</summary>
        public const float FleeSeconds = 1.6f;
    }

    public enum DeerState { Grazing, Alert, Running }

    public class Deer
    {
        public Vector2 position, target, run;
        public DeerState state;
        public float timer;
    }

    /// <summary>
    /// The Forest, the last place on the road: food only on bushes that regrow slowly, a river that is slow to wade (with a
    /// log to cross it) and ferns to hide in. At dawn and dusk hunters sit in tree stands over piles of corn: a
    /// hunter who keeps her in sight shoots. They look one way and then the other, and when none has seen her for a
    /// while one climbs down and follows her tracks until night, so no hiding place is safe for ever. An Oink spoils
    /// the aim of a hunter in his tree and sends one on foot home. Jays scold near a hunter and deer bolt from him, so she can tell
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
        /// How dark the night is now, 0 to 1. It comes in quickly as the gold of the sunset goes and then stays; a place
        /// with its own long nights can have them darker.
        /// </summary>
        public float NightShade => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(NightAmount * 2.5f)) * (Place.nightDarkness > 0f ? Place.nightDarkness : config.nightDarkness);

        /// <summary>How low the sun stands in a place without hunters' hours, 0 to 1: a short dawn, and a sunset before the night.</summary>
        public float LowSun
        {
            get
            {
                if (Place.treeStands) return 0f;
                float dawn = Mathf.Clamp01(1f - DayFraction / 0.07f) * 0.6f, sunset = (DayFraction - (1f - NightShare - 0.08f)) / (NightShare * 0.55f + 0.08f);
                return Mathf.Max(Day > 1 ? dawn : 0f, sunset > 0f && sunset < 1f ? Mathf.Sin(Mathf.PI * sunset) * 0.85f : 0f);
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
        /// <summary>Her Oink made him jump up in his stand, or sent him home if he was on foot.</summary>
        public event Action<StandHunter> Startled;
        /// <summary>He climbed down from his stand to look for her on foot.</summary>
        public event Action<StandHunter> ClimbedDown;

        readonly List<StandHunter> standHunters = new List<StandHunter>();
        readonly List<Deer> deer = new List<Deer>();
        public IReadOnlyList<StandHunter> StandHunters => standHunters;
        public IReadOnlyList<Deer> Herd => deer;

        readonly Dictionary<Vector2Int, float> bushGrowth = new Dictionary<Vector2Int, float>();
        bool toldAboutWater, toldAboutCorn, forestReady;
        int mannedWindow = -1;
        float standCalm;
        /// <summary>How long no hunter has seen her (below 0: they wait after one was sent home).</summary>
        float unseen;

        /// <summary>A new place: no one in the stands yet, and the deer graze where they like.</summary>
        void ArriveInForest()
        {
            standHunters.Clear();
            deer.Clear();
            bushGrowth.Clear();
            forestReady = false;
            mannedWindow = -1;
            standCalm = config.arrivalCalmSeconds;
            unseen = 0f;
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
                // The stands empty; one who is on foot already looks for her until night falls.
                bool looking = HuntersEnabled && !IsNight;
                if (standHunters.RemoveAll(h => !(looking && h.onFoot)) > 0)
                {
                    HuntersWentHome?.Invoke();
                    Message?.Invoke(standHunters.Count > 0 ? "The stands are empty, but one hunter is still looking."
                        : IsNight ? "Night falls. The hunters went home: safe till dawn." : "The hunters went home.", 3f);
                }
            }
            else if (mannedWindow != HuntingWindow && standCalm <= 0f) ClimbUp();
            if (standHunters.Count == 0) return;

            bool seen = false;
            for (int i = standHunters.Count - 1; i >= 0; i--)
            {
                var hunter = standHunters[i];
                if (hunter.onFoot) Track(hunter, dt);
                else Watch(hunter, dt);
                seen |= hunter.sees;
                if (hunter.onFoot && hunter.away != Vector2.zero && hunter.fleeing <= 0f) standHunters.RemoveAt(i);
            }
            unseen = seen ? 0f : unseen + dt;
            if (config.standSearchSeconds > 0f && unseen >= config.standSearchSeconds && HuntingHours) ClimbDown();
        }

        /// <summary>The nearest hunter leaves his stand to look for her on foot; only one does at a time.</summary>
        void ClimbDown()
        {
            StandHunter nearest = null;
            foreach (var hunter in standHunters)
            {
                if (hunter.onFoot) return;
                if (nearest == null || (hunter.position - PlayerPosition).sqrMagnitude < (nearest.position - PlayerPosition).sqrMagnitude) nearest = hunter;
            }
            if (nearest != null) SendOnFoot(nearest);
        }

        /// <summary>He climbs down and follows her tracks.</summary>
        public void SendOnFoot(StandHunter hunter)
        {
            hunter.onFoot = true;
            hunter.aim = hunter.startled = 0f;
            hunter.position = Map.NearestOpen(hunter.position, Body);
            hunter.tracks = PlayerPosition;
            hunter.tracksIn = config.trackerTrackSeconds;
            ClimbedDown?.Invoke(hunter);
            Alarm(hunter.position);
            Tip("tracker", "A hunter climbed down to look for her. Oink to scare him off!", 3.5f, "A hunter climbed down to look for her.");
        }

        /// <summary>
        /// On foot he walks to where her tracks were last, looks again, and so on: she can slip away, but can't sit in
        /// one place. When he sees her he stops and aims.
        /// </summary>
        void Track(StandHunter hunter, float dt)
        {
            hunter.time += dt;
            if (hunter.fleeing > 0f)
            {
                hunter.fleeing -= dt;
                hunter.sees = false;
                hunter.position = Map.Slide(hunter.position, hunter.position + hunter.away * (130f * dt), Body);
                return;
            }
            bool before = hunter.sees;
            var to = PlayerPosition - hunter.position;
            hunter.sees = CrateStage == CrateStage.None && to.magnitude <= (Hidden ? config.trackerFindRange : config.trackerRange)
                && Map.Clear(hunter.position, PlayerPosition);
            if (hunter.sees && Mathf.Abs(to.x) > 1f) hunter.facing = to.normalized;
            if (hunter.reload > 0f) { hunter.reload -= dt; hunter.aim = 0f; return; }
            Aim(hunter, before, dt);
            if (hunter.sees || CalmLeft > 0f) return;
            hunter.tracksIn -= dt;
            if (hunter.tracksIn <= 0f) { hunter.tracks = PlayerPosition; hunter.tracksIn = config.trackerTrackSeconds; }
            var left = hunter.tracks - hunter.position;
            if (left.magnitude < 6f) return;
            var way = Map.Toward(hunter.position, hunter.tracks);
            float speed = config.trackerSpeed * SeasonRules.hunterSpeed * AlertSpeed * (Map.KindAt(hunter.position) == MapGrid.Water ? config.hunterWaterSpeed : 1f);
            hunter.position = Map.Slide(hunter.position, hunter.position + way * Mathf.Min(left.magnitude, speed * dt), Body);
            if (Mathf.Abs(way.x) > 0.1f) hunter.facing = way;
        }

        /// <summary>
        /// Her Oink among the Forest's hunters: one on foot runs home, one up in his stand jumps and can't aim for a
        /// while. Returns how many of each.
        /// </summary>
        (int trackers, int startled) ScareForestHunters()
        {
            int trackers = 0, startled = 0;
            foreach (var hunter in standHunters)
            {
                var away = hunter.position - PlayerPosition;
                if (away.magnitude >= BlastReach || hunter.fleeing > 0f) continue;
                hunter.aim = 0f;
                hunter.sees = false;
                if (hunter.onFoot)
                {
                    trackers++;
                    hunter.fleeing = StandHunter.FleeSeconds;
                    hunter.away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.right;
                    hunter.facing = hunter.away;
                    unseen = -config.trackerRestSeconds;
                }
                else { startled++; hunter.startled = config.standStartleSeconds; }
                Startled?.Invoke(hunter);
            }
            return (trackers, startled);
        }

        /// <summary>Hunters take some of the stands, more in a busy season, each looking at his corn.</summary>
        void ClimbUp()
        {
            mannedWindow = HuntingWindow;
            unseen = 0f;
            var stands = new List<Vector2Int>(Map.SquaresOf(MapGrid.Stand));
            if (stands.Count == 0) return;
            // One who is still on foot since dawn counts too.
            int count = Mathf.Clamp(Mathf.RoundToInt(config.huntersInStands * SeasonRules.hunterRate) - standHunters.Count, 1, stands.Count);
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
            var hunter = new StandHunter { square = square, position = at, facing = facing, turnIn = config.standTurnSeconds };
            hunter.turns = LooksOver(hunter, new Vector2(-facing.x, facing.y)) >= 6;
            return hunter;
        }

        /// <summary>How many open squares he would look over, facing this way.</summary>
        int LooksOver(StandHunter hunter, Vector2 facing)
        {
            var was = hunter.facing;
            hunter.facing = facing;
            int count = 0;
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                    if (!Map.SolidAt(x, y) && StandCovers(hunter, Map.Centre(new Vector2Int(x, y)))) count++;
            hunter.facing = was;
            return count;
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

        float AimSeconds => config.standAimSeconds / Mathf.Max(0.1f, Level.speedMultiplier * SeasonRules.hunterSpeed * AlertSpeed);

        /// <summary>While she stays in his sight his aim steadies (the red line fills); out of it, it slips back.</summary>
        void Watch(StandHunter hunter, float dt)
        {
            hunter.time += dt;
            if (hunter.startled > 0f)
            {
                hunter.startled -= dt;
                hunter.aim = 0f;
                hunter.sees = false;
                return;
            }
            bool before = hunter.sees;
            hunter.sees = StandSees(hunter);
            if (hunter.reload > 0f)
            {
                hunter.reload -= dt;
                hunter.aim = 0f;
                return;
            }
            // Nothing to aim at: now and then he turns to look the other way.
            if (hunter.turns && !hunter.sees && hunter.aim <= 0f)
            {
                hunter.turnIn -= dt;
                if (hunter.turnIn <= 0f)
                {
                    hunter.facing.x = -hunter.facing.x;
                    hunter.turnIn = config.standTurnSeconds;
                }
            }
            Aim(hunter, before, dt);
        }

        /// <summary>The red line fills while he sees her, and slips back when he does not.</summary>
        void Aim(StandHunter hunter, bool before, float dt)
        {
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
