using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    public enum HunterState { Chasing, Grabbing, Fleeing, Done, Patrolling }

    public class Hunter
    {
        public Vector2 position;
        public HunterState state = HunterState.Chasing;
        public float cooldown;
        public float time;
        public Vector2 fleeVelocity;
    }

    public class Butcher : Hunter
    {
        /// <summary>The shop he came out of (null: he came from beyond the fence).</summary>
        public Shop shop;
        /// <summary>How long he has been out, and how long she has been hidden from him.</summary>
        public float outFor, lostFor;
    }

    public class Farmer : Hunter
    {
        public float grabTime;
        public bool blasted;
        /// <summary>Where he looks, and so where his torch shines (y down).</summary>
        public Vector2 facing = Vector2.down;
        /// <summary>The next point of his round.</summary>
        public int waypoint;
        /// <summary>How long she has been out of his sight while he chases.</summary>
        public float lostFor;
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
        /// <summary>A farmer on his round has seen her and gives chase.</summary>
        public event Action<Farmer> Spotted;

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
            Place.maxButchers > 0 ? Place.maxButchers :
            Difficulty == Difficulty.Medium && Age >= 15f ? 2 :
            Difficulty == Difficulty.Hard && Age >= 10f ? 2 : 1;

        /// <summary>Pigs freed so far in this life.</summary>
        public int FreedThisLife { get; private set; }
        int Alert => Mathf.Min(FreedThisLife, config.alertMostPigs);
        /// <summary>How much faster hunters are, and how much sooner they come back, for the pigs she has freed in this life (1: none yet).</summary>
        public float AlertSpeed => 1f + config.alertSpeedPerPig * Alert;
        public float AlertRate => 1f + config.alertRatePerPig * Alert;

        public float HunterSpeed => (15f + Age * 18f) * Level.speedMultiplier * SeasonRules.hunterSpeed * AlertSpeed * (PostersUp ? config.postersSpeed : 1f);

        /// <summary>
        /// How fast a hunter really runs after her. Up to a point it is <see cref="HunterSpeed"/>; from there it rises ever
        /// more slowly and never reaches <c>chaseMost</c> of her own speed, so whoever keeps running gets away.
        /// </summary>
        /// <param name="own">How quick this one is (1 is normal).</param>
        public float ChaseSpeed(float own = 1f)
        {
            float speed = HunterSpeed * own, most = config.playerSpeed * (Level.chaseMost > 0f ? Level.chaseMost : 0.8f), easy = most * 0.6f;
            return speed <= easy ? speed : most - (most - easy) * Mathf.Exp(-(speed - easy) / (most - easy));
        }

        /// <summary>Seconds the posters stay up (0 when they are down).</summary>
        public float PostersLeft { get; private set; }
        public bool PostersUp => PostersLeft > 0f;
        public event Action PostersWentUp;
        float postersRest;

        /// <summary>In a place with posters: a butcher who sees her down a street puts them up for a while.</summary>
        void UpdatePosters(float dt)
        {
            if (PostersUp)
            {
                PostersLeft = Mathf.Max(0f, PostersLeft - dt);
                if (PostersUp) return;
                postersRest = config.postersRest;
                Message?.Invoke("The posters came down.", 2f);
                return;
            }
            postersRest -= dt;
            if (!Place.posters || postersRest > 0f || Hidden) return;
            foreach (var butcher in butchers)
            {
                if (butcher.state != HunterState.Chasing) continue;
                if ((butcher.position - PlayerPosition).magnitude > config.butcherSightRange || !Map.Clear(butcher.position, PlayerPosition)) continue;
                PostersLeft = config.postersSeconds;
                PostersWentUp?.Invoke();
                Alarm(butcher);
                Shout("Seen!", PopKind.Bad);
                Tip("posters", "Posters are up: hunters are faster for a while. Hide in a hedge!", 3.5f, "Posters are up: hunters are faster for a while.");
                return;
            }
        }

        void UpdateFarmers(float dt)
        {
            // The sow can't conceive from farmerMaxAge on, so farmers only come before it.
            if (HuntersEnabled && !Playing && Place.farmers && !LeftInPeace && Age >= config.farmerMinAge && Age < config.farmerMaxAge)
            {
                farmerTimer -= dt * SeasonRules.hunterRate * AlertRate;
                if (farmers.Count < (Place.maxFarmers > 0 ? Place.maxFarmers : Level.maxFarmers) && farmerTimer <= 0f)
                {
                    var farmer = AddFarmer(Entrance ?? RandomEdgePoint());
                    if (Place.patrol && Place.patrolRoute.Length > 0)
                    {
                        farmer.state = HunterState.Patrolling;
                        farmer.waypoint = NearestWaypoint(farmer.position);
                    }
                    if (Next() < Level.raidChance && Place.butchers)
                    {
                        AddButcher(Entrance ?? RandomEdgePoint());
                        Message?.Invoke("Raiding party! A farmer and a butcher.", 2.5f);
                        SpawnHay();
                    }
                    farmerTimer = Level.respawn * 0.9f;
                }
            }

            for (int i = farmers.Count - 1; i >= 0; i--)
            {
                var farmer = farmers[i];
                farmer.time += dt;
                bool hunting = farmer.state == HunterState.Chasing || farmer.state == HunterState.Patrolling;
                if (hunting && Age >= config.farmerMaxAge) GiveUp(farmer);
                else if (farmer.state == HunterState.Patrolling) Patrol(farmer, dt);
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

        int NearestWaypoint(Vector2 from)
        {
            var route = Place.patrolRoute;
            int best = 0;
            for (int i = 1; i < route.Length; i++)
                if ((route[i] - from).sqrMagnitude < (route[best] - from).sqrMagnitude) best = i;
            return best;
        }

        /// <summary>
        /// Whether a farmer sees her: close enough to hear her, or in his torch beam with no wall between.
        /// Once he is chasing he keeps her in sight a little further, and turns to follow her.
        /// </summary>
        public bool Sees(Farmer farmer, bool chasing = false)
        {
            if (CrateStage != CrateStage.None || Hidden) return false;
            var toPig = PlayerPosition - farmer.position;
            float distance = toPig.magnitude;
            if (distance <= config.hearRange) return true;
            if (distance > config.sightRange * (chasing ? 1.4f : 1f)) return false;
            if (!chasing && Vector2.Angle(farmer.facing, toPig) > config.sightAngle) return false;
            return Map.Clear(farmer.position, PlayerPosition);
        }

        /// <summary>He walks his round with his torch until he sees her.</summary>
        void Patrol(Farmer farmer, float dt)
        {
            if (Sees(farmer))
            {
                farmer.state = HunterState.Chasing;
                farmer.lostFor = 0f;
                Spotted?.Invoke(farmer);
                Alarm(farmer);
                Shout("Run!", PopKind.Bad);
                return;
            }
            var route = Place.patrolRoute;
            if (route.Length == 0) { farmer.state = HunterState.Chasing; return; }
            var target = route[farmer.waypoint % route.Length];
            if ((target - farmer.position).magnitude < 6f)
            {
                farmer.waypoint = (farmer.waypoint + 1) % route.Length;
                target = route[farmer.waypoint];
            }
            var way = Map.Toward(farmer.position, target);
            Turn(farmer, way, dt);
            Walk(farmer, way * (config.patrolSpeed * SeasonRules.hunterSpeed * dt));
        }

        static void Turn(Farmer farmer, Vector2 way, float dt)
        {
            if (way.sqrMagnitude < 0.01f) return;
            var turned = Vector2.Lerp(farmer.facing, way, Mathf.Clamp01(dt * 6f));
            farmer.facing = turned.sqrMagnitude > 0.0001f ? turned.normalized : way;
        }

        void Chase(Farmer farmer, float dt)
        {
            if (BackAway(farmer, dt)) return;
            var toPig = PlayerPosition - farmer.position;
            float distance = toPig.magnitude;
            float speed = ChaseSpeed();
            if (Place.patrol && Place.patrolRoute.Length > 0)
            {
                // Out of sight too long, he goes back to his round.
                farmer.lostFor = Sees(farmer, chasing: true) ? 0f : farmer.lostFor + dt;
                if (farmer.lostFor >= config.loseSightSeconds)
                {
                    farmer.state = HunterState.Patrolling;
                    farmer.waypoint = NearestWaypoint(farmer.position);
                    Shout("He lost her", PopKind.Good);
                    return;
                }
                speed = Mathf.Max(speed, config.patrolSpeed * config.spottedSpeedFactor * SeasonRules.hunterSpeed);
            }
            var way = Map.Toward(farmer.position, PlayerPosition);
            Turn(farmer, way, dt);
            if (distance > 2f) Walk(farmer, way * (speed * dt));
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
            DropPapers();
            Seize(farmer);
        }

        void UpdateButchers(float dt)
        {
            // On a street with shops they come out of those that have sold out (UpdateShops).
            if (HuntersEnabled && !Playing && Place.butchers && !HasShops && Age >= config.butcherMinAge)
            {
                butcherTimer -= dt * SeasonRules.hunterRate * AlertRate;
                if (butchers.Count < MaxButchers && butcherTimer <= 0f)
                {
                    bool lone = Age >= config.farmerMaxAge;
                    if (lone || Next() < 0.2f)
                    {
                        AddButcher(Entrance ?? RandomEdgePoint());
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
            UpdatePosters(dt);
        }

        void Chase(Butcher butcher, float dt)
        {
            if (TiresOut(butcher, dt)) return;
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
            if (distance > 2f) Walk(butcher, Map.Toward(butcher.position, PlayerPosition) * (ChaseSpeed(butcher.shop?.settings.speed ?? 1f) * dt));
            if (distance >= config.hunterRadius + config.playerRadius) return;

            float damage = Level.damage * (1f - Perks[PerkKind.ThickSkin]);
            Life = Mathf.Max(0f, Life - damage);
            butcher.cooldown = 2.5f;
            QuestHit();
            Struck?.Invoke(damage, Mathf.Atan2(toPig.y, toPig.x));
            Shout($"-{damage:0} life", PopKind.Bad);
            if (Life <= 0f) EndLife(Phase.GameOver, LifeEnd.Struck);
        }

        /// <summary>Moves a hunter, stopping at walls and sliding along them. Returns how far he got.</summary>
        float Walk(Hunter hunter, Vector2 move)
        {
            var from = hunter.position;
            if (Map.KindAt(from) == MapGrid.Water) move *= config.hunterWaterSpeed;   // wading
            hunter.position = Map.Slide(from, from + move, Body);
            return (hunter.position - from).magnitude;
        }

        void Flee(Hunter hunter, float dt)
        {
            if (hunter is Butcher shopkeeper && shopkeeper.shop != null) { WalkBack(shopkeeper, dt); return; }
            if (Entrance is Vector2 exit)
            {
                // Indoors he leaves the way he came in.
                Walk(hunter, Map.Toward(hunter.position, exit) * (hunter.fleeVelocity.magnitude * dt));
                if ((hunter.position - exit).magnitude < 14f) hunter.state = HunterState.Done;
                return;
            }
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
            if (Room != null) return false;   // she eats in peace
            if (Getaway != null && Phase == Phase.Playing)
            {
                // On the road an Oink pushes a bale off the back of the truck.
                bool used = Getaway.Blast();
                if (used) Blasted?.Invoke();
                return used;
            }
            if (Phase != Phase.Playing || CaughtLeft > 0f) return false;
            if (CueAsks) return OinkOnCue();
            if (BlastCooldown > 0f) return false;
            if (CrateStage == CrateStage.Nursing)
            {
                Shout("Locked while she nurses");
                return false;
            }
            bool breaksCrate = CrateStage == CrateStage.Weaned;
            BlastCooldown = IsSuper ? config.superCooldown : BlastRecharge;
            Blasted?.Invoke();
            bool asked = Waiting;
            QuestBlast();
            bool answered = asked && !Waiting;   // a visitor was waiting for it

            int minds = ChangeMinds();
            int scaredButchers = 0, scaredFarmers = 0;
            foreach (var butcher in butchers)
                if (Scare(butcher)) scaredButchers++;
            foreach (var farmer in farmers)
                if (Scare(farmer)) { farmer.blasted = true; scaredFarmers++; }

            var (trackers, startled) = ScareForestHunters();
            int scared = scaredButchers + scaredFarmers;
            if (trackers > 0) Shout("He ran away!", PopKind.Good);
            else if (scared > 0) Shout(scared > 1 ? $"{scared} ran away!" : scaredFarmers > 0 ? "The farmer ran away!" : "The butcher ran away!", PopKind.Good);
            else if (minds > 0) Shout(minds > 1 ? $"{minds} minds changed!" : "Mind changed!", PopKind.Good);
            else if (answered || breaksCrate || DoorInReach) { }   // it did something else
            else if (startled > 0)
            {
                Shout("He lost his aim!", PopKind.Good);
                Tip("startle", "An Oink spoils the aim of a hunter up a tree. Now run!", 3f);
            }
            else Shout("No one in range");
            if (breaksCrate) BreakCrate();
            OinkAtDoor();
            return true;
        }

        bool Scare(Hunter hunter)
        {
            var away = hunter.position - PlayerPosition;
            bool hunting = hunter.state == HunterState.Chasing || hunter.state == HunterState.Patrolling;
            if (!hunting || away.magnitude >= BlastReach) return false;
            hunter.state = HunterState.Fleeing;
            away = away.sqrMagnitude > 0f ? away.normalized : Vector2.right;
            hunter.fleeVelocity = away * 185f + new Vector2(Next() - 0.5f, Next() - 0.5f) * 40f;
            ScaredOff?.Invoke(hunter);
            return true;
        }
    }
}
