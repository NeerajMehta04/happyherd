using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    [Serializable]
    public class FreedPig
    {
        public string name;
        public string story;
        public int life;
        public float age;
    }

    /// <summary>What carries over from one life to the next.</summary>
    [Serializable]
    public class Progress
    {
        public List<FreedPig> freedPigs = new List<FreedPig>();
        public List<string> completedQuests = new List<string>();
        public int livesLived;
        /// <summary>The oldest any sow has lived, in years.</summary>
        public float bestAge;
        /// <summary>The furthest place any sow has reached (0 is the Shed, 1 the Farm, where every life begins).</summary>
        public int furthestPlace;
        /// <summary>Where the last life ended, at what age and how.</summary>
        public int lastPlace;
        /// <summary>The place the next life begins in, picked or where the last one got to; 0 when not known yet.</summary>
        public int startPlace;
        public float lastAge;
        public LifeEnd lastEnd;
        /// <summary>A sow has got to the Sanctuary at the end of the road.</summary>
        public bool reachedSanctuary;
        /// <summary>The friends who were home the last time someone was at the Sanctuary; the others arrive at the next visit.</summary>
        public List<string> welcomed = new List<string>();
        /// <summary>The rows of the page "What pigs eat" that have been found out at dinner time.</summary>
        public List<int> foods = new List<int>();
        /// <summary>The rows of the page "Healthy feet" that have been found out as the vet.</summary>
        public List<int> feet = new List<int>();
        /// <summary>The tips already shown, one entry each time, so each is shown only the first few times.</summary>
        public List<string> tips = new List<string>();
        /// <summary>A sow has been inside the Shed. Until then nothing speaks of captivity.</summary>
        public bool seenShed;
        /// <summary>She knows about the crates: she has been in the Shed (or, in an older save, freed a pig there).</summary>
        public bool KnowsShed => seenShed || completedQuests.Exists(id => Array.IndexOf(QuestBook.InTheShed, id) >= 0);
    }

    public class Visitor
    {
        public Quest quest;
        public Vector2 position;
        /// <summary>Where they wait: away from the door when they come in by one, else where they appear.</summary>
        public Vector2 target;
        public bool Arrived => (target - position).sqrMagnitude < 1f;
        public float timer;
        public float duration = 15f;
        /// <summary>Seconds since they arrived, during the arrival moment (the wait starts after it).</summary>
        public float intro;
        public float holdTime, surviveTime, age, leavingTime;
        public bool leaving, wasHit, blastUsed;
        public int nextOrb = 1;
        /// <summary>In a game: how many parts are done, the papers she carries, and the ring's clock and whether its Oink is used.</summary>
        public int count, carrying;
        public float cue;
        public bool cueSpent;
        /// <summary>
        /// Tag: how they run now (px/s), seconds they still stand still (just caught, or giggling), seconds left of
        /// their dash away, how long this chase has lasted, and whether they have just been caught.
        /// </summary>
        public Vector2 run;
        public float pause, dash, chased;
        /// <summary>The butcher's eyes (0 shut, 1 fluttering, 2 open) and for how long yet; how warm the scent was when last told.</summary>
        public int eyes, band;
        public float eyesFor;
        public bool safe;
        public readonly HashSet<int> spins = new HashSet<int>();
    }

    public class Orb
    {
        public Vector2 position;
        public int step;
        public bool collected;
    }

    /// <summary>Visitors and their quests, ported from GameScene.js.</summary>
    public partial class HerdSim
    {
        public const float OrbRadius = 11f;

        class Planned { public Quest quest; public bool done; /* in the Shed: has had their turn */ public bool triggered; }

        readonly QuestBook book;
        readonly List<Planned> lifeQuests = new List<Planned>();
        readonly List<Orb> orbs = new List<Orb>();

        public Progress Progress { get; }
        public Visitor Visitor { get; private set; }
        public IReadOnlyList<Orb> Orbs => orbs;
        /// <summary>The quests that can turn up in this life, in the order their visitors come, place by place.</summary>
        public IEnumerable<Quest> LifeQuests
        {
            get { foreach (var planned in lifeQuests) yield return planned.quest; }
        }

        public event Action<Visitor> VisitorArrived;
        public event Action<Visitor> QuestCompleted;
        public event Action<FreedPig> PigFreed;
        public event Action<Orb> OrbCollected;

        void SelectLifeQuests()
        {
            if (book == null) return;
            // Everyone who still waits can turn up, the road's places first and the Shed last.
            var byPlace = new List<Quest>[config.PlaceCount];
            for (int p = 0; p < byPlace.Length; p++) byPlace[p] = new List<Quest>();
            foreach (var quest in book.quests)
                // The filmmaker's quest happens on the road, in the Getaway, not as a visitor.
                if (!Progress.completedQuests.Contains(quest.id) && Progress.livesLived >= quest.minLives && quest.action != QuestAction.Getaway)
                    byPlace[config.PlaceOf(quest)].Add(quest);

            var chosen = new List<Quest>();
            for (int p = 0; p < byPlace.Length; p++)
            {
                if (config.Place(p).captive) continue;
                var pool = byPlace[p];
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = Mathf.Min(i, (int)(Next() * (i + 1)));
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }
                // The child's game of tag opens the road, in every life until their pig is free.
                int tag = pool.FindIndex(q => q.action == QuestAction.Tag);
                if (tag > 0) (pool[0], pool[tag]) = (pool[tag], pool[0]);
                chosen.AddRange(pool);
            }
            if (config.CaptivePlace >= 0)
            {
                // One for each crate, in the order of the crates.
                var shed = byPlace[config.CaptivePlace];
                shed.Sort((a, b) => a.age.CompareTo(b.age));
                chosen.AddRange(shed);
            }
            foreach (var quest in chosen) lifeQuests.Add(new Planned { quest = quest });
        }

        void UpdateQuests(float dt, Vector2 direction)
        {
            CheckSpin(direction);
            if (Place.captive) UpdateInside(dt);
            else UpdateCallers(dt);
            UpdateVisitor(dt, direction);
            CollectOrbs();
        }

        void SendVisitor(Quest quest)
        {
            if (Entrance is Vector2 door) Visit(quest, door, VisitorSpot(door));
            else
            {
                // Not in front of the barn door or at the way out, where coming close would take her away.
                var spot = Map.NearestOpen(RandomVisitorPoint(), Body);
                for (int tries = 0; tries < 24 && (OnTheWay(spot, 110f, 100f) || AtTheFence(spot) || OutOfSight(spot) || IsWater(spot)); tries++) spot = Map.NearestOpen(RandomVisitorPoint(), Body);
                Visit(quest, spot);
            }
        }

        /// <summary>A spot <c>visitorWalkIn</c> from the door, towards the middle of the room.</summary>
        Vector2 VisitorSpot(Vector2 door)
        {
            var middle = Vector2.one * (config.fieldSize / 2f);
            var inward = middle - door;
            inward = inward.sqrMagnitude > 0f ? inward.normalized : Vector2.up;
            return Map.NearestOpen(door + inward * config.visitorWalkIn, Body);
        }

        /// <summary>Squeezed against the fence, where a snowy rock can push someone and leave them no way out.</summary>
        bool AtTheFence(Vector2 point)
        {
            float min = config.fenceMargin + 6f, max = config.fieldSize - min;
            return point.x < min || point.x > max || point.y < min || point.y > max;
        }

        /// <summary>Where a visitor would be lost to the eye in the Town: among the customers at a counter, in the lanes behind the shops, or behind a tall planter; and in the Forest behind a fern.</summary>
        public bool OutOfSight(Vector2 spot)
        {
            foreach (var shop in Shops)
                if (spot.x > shop.corner.x - 20f && spot.x < shop.corner.x + shop.width + 20f && spot.y > shop.corner.y - 30f && spot.y < shop.front + 44f) return true;
            foreach (var square in Map.SquaresOf(MapGrid.Hide))
            {
                var off = Map.Centre(square) - spot;
                if (Mathf.Abs(off.x) < 32f && off.y > -14f && off.y < 52f) return true;
            }
            return false;
        }

        public Vector2 RandomVisitorPoint()
        {
            const float m = 58f;
            float size = config.fieldSize, along = m + Next() * (size - m * 2f);
            switch ((int)(Next() * 4f) % 4)
            {
                case 0: return new Vector2(along, m);
                case 1: return new Vector2(size - m, along);
                case 2: return new Vector2(along, size - m);
                default: return new Vector2(m, along);
            }
        }

        Vector2 Inside(Vector2 p, float extra)
        {
            float min = Edge + extra, max = config.fieldSize - min;
            return Map.NearestOpen(new Vector2(Mathf.Clamp(p.x, min, max), Mathf.Clamp(p.y, min, max)), Body);
        }

        /// <param name="waitAt">Where they walk to and wait; where they appear when left out.</param>
        public Visitor Visit(Quest quest, Vector2 position, Vector2? waitAt = null)
        {
            float wait = 15f;
            // In the web game a 15 or 20 second dodge had to fit in a 15 second wait, so it could never be finished.
            if (quest.action == QuestAction.Survive) wait = Mathf.Max(wait, quest.seconds + config.surviveSpareSeconds);
            if (IsGame(quest.action)) wait = quest.action == QuestAction.Tag ? config.tagSeconds : IsTownGame(quest.action) ? config.townGameSeconds : IsFarmGame(quest.action) ? config.farmGameSeconds : IsForestGame(quest.action) ? config.forestGameSeconds : config.questGameSeconds;
            wait *= 1f + Perks[PerkKind.Patience];
            Visitor = new Visitor { quest = quest, position = position, target = waitAt ?? position, duration = wait, timer = quest.action == QuestAction.Alive ? 1f : wait };
            // The orbs and the golden food lie round where they will wait.
            position = Visitor.target;
            orbs.Clear();
            SetUpGame(quest, position);
            if (quest.action == QuestAction.Sequence)
                for (int i = 0; i < 3; i++)
                {
                    float angle = i / 3f * Mathf.PI * 2f, distance = 85f + Next() * 35f;
                    var at = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                    orbs.Add(new Orb { position = Inside(at, 12f), step = i + 1 });
                }
            else if (quest.action == QuestAction.EatGolden)
            {
                float angle = Next() * Mathf.PI * 2f;
                var at = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 70f;
                AddFood(new Food { position = Inside(at, 10f), type = FoodType.Golden });
            }
            VisitorArrived?.Invoke(Visitor);
            Message?.Invoke($"{quest.label} is here!", 3f);
            return Visitor;
        }

        bool Waiting => Visitor != null && !Visitor.leaving;

        /// <summary>A visitor has just arrived: the world slows while their task is shown, and their wait has not begun.</summary>
        public bool Introducing => Waiting && Visitor.Arrived && Visitor.intro < config.questIntroSeconds;

        /// <summary>How close she must be for a task that needs her near (px); 0 for the rest.</summary>
        public static float Reach(QuestAction action) => action switch
        {
            QuestAction.Approach or QuestAction.ApproachButcher => 65f,
            QuestAction.Blast => 170f,
            QuestAction.EatNear => 160f,
            QuestAction.Spin => 90f,
            QuestAction.OinkOnCue => 170f,
            QuestAction.Fetch => 65f,
            QuestAction.Recipe => 58f,
            QuestAction.WalkAlong => 72f,
            QuestAction.Creep => 150f,
            QuestAction.Guide => 58f,
            _ => 0f,
        };

        public float QuestIntroSeconds => config.questIntroSeconds;
        public float QuestWarnSeconds => config.questWarnSeconds;
        public float PoseSeconds => config.poseSeconds;
        public float FrameHalf => config.frameHalf;

        /// <summary>She is close enough to the waiting visitor for their task.</summary>
        public bool InReach => Waiting && Reach(Visitor.quest.action) > 0f && DistanceTo(Visitor) < Reach(Visitor.quest.action);
        float DistanceTo(Visitor visitor) => Vector2.Distance(PlayerPosition, visitor.position);

        void CheckSpin(Vector2 direction)
        {
            if (!Waiting || Visitor.quest.action != QuestAction.Spin || DistanceTo(Visitor) >= Reach(QuestAction.Spin)) return;
            // Clearly that way: the stick is never quite straight.
            const float clear = 0.5f;
            if (direction.x < -clear) Visitor.spins.Add(0);
            if (direction.x > clear) Visitor.spins.Add(1);
            if (direction.y < -clear) Visitor.spins.Add(2);
            if (direction.y > clear) Visitor.spins.Add(3);
            if (Visitor.spins.Count >= 4) Succeed();
        }

        void UpdateVisitor(float dt, Vector2 direction)
        {
            var v = Visitor;
            if (v == null) return;
            if (v.leaving)
            {
                v.leavingTime += dt;
                if (v.leavingTime > 1.2f) Visitor = null;
                return;
            }

            v.age += dt;
            if (v.quest.action == QuestAction.Alive && v.age >= 0.5f) { Succeed(); return; }

            if (!v.Arrived)
            {
                // Walking in from the door, round any walls; the wait starts once they stop.
                float step = config.visitorWalkSpeed * dt;
                v.position = (v.target - v.position).magnitude <= step
                    ? v.target
                    : Map.Slide(v.position, v.position + Map.Toward(v.position, v.target) * step, Body);
            }
            else if (v.intro >= config.questIntroSeconds) v.timer -= dt;
            if (v.timer <= 0f)
            {
                Fail();
                return;
            }

            switch (v.quest.action)
            {
                case QuestAction.Approach:
                case QuestAction.ApproachButcher:
                    if (v.blastUsed) { Fail(); return; }
                    if (DistanceTo(v) < Reach(v.quest.action))
                    {
                        v.holdTime += dt;
                        if (v.holdTime >= v.quest.seconds) Succeed();
                    }
                    else v.holdTime = Mathf.Max(0f, v.holdTime - dt * 0.5f);
                    break;
                case QuestAction.LeadCamera:
                case QuestAction.OinkOnCue:
                case QuestAction.Fetch:
                case QuestAction.Tag:
                case QuestAction.Race:
                case QuestAction.Sniff:
                case QuestAction.Votes:
                case QuestAction.WalkAlong:
                case QuestAction.Posters:
                case QuestAction.Creep:
                case QuestAction.Photos:
                case QuestAction.Recipe:
                case QuestAction.Buckets:
                case QuestAction.Guide:
                case QuestAction.Samples:
                case QuestAction.Lights:
                case QuestAction.Drawing:
                    UpdateGame(v, dt, direction);
                    break;
                case QuestAction.SurviveAttack:
                    if (v.wasHit) Succeed();
                    break;
                case QuestAction.Survive:
                    v.surviveTime += dt;
                    if (v.surviveTime >= v.quest.seconds) Succeed();
                    break;
            }
        }

        void CollectOrbs()
        {
            if (!Waiting || Visitor.quest.action != QuestAction.Sequence) return;
            foreach (var orb in orbs)
            {
                if (orb.collected) continue;
                // Only the next orb in order can be picked up.
                if (orb.step == Visitor.nextOrb && Vector2.Distance(PlayerPosition, orb.position) < config.playerRadius + OrbRadius)
                {
                    orb.collected = true;
                    OrbCollected?.Invoke(orb);
                    Visitor.nextOrb++;
                    if (Visitor.nextOrb > 3) Succeed();
                }
                break;
            }
        }

        void Succeed()
        {
            if (!Waiting) return;
            var visitor = Visitor;
            var quest = visitor.quest;
            visitor.leaving = true;
            orbs.Clear();
            foreach (var planned in lifeQuests)
                if (planned.quest == quest) planned.done = true;
            QuestCompleted?.Invoke(visitor);
            // A pig waiting in one of this place's crates steps out of her own gate.
            var crate = CrateOf(quest);
            if (Free(quest)) AddFriend(quest.pigName, quest.cardColor, crate != null ? crate.gate : visitor.position);
        }

        /// <summary>Marks a quest done and frees its pig. False if she was already free.</summary>
        bool Free(Quest quest)
        {
            if (!Progress.completedQuests.Contains(quest.id)) Progress.completedQuests.Add(quest.id);
            if (Progress.freedPigs.Exists(p => p.name == quest.pigName)) return false;
            var pig = new FreedPig { name = quest.pigName, story = quest.pigStory, life = Progress.livesLived + 1, age = Age };
            Progress.freedPigs.Add(pig);
            FreedThisLife++;
            PigFreed?.Invoke(pig);
            int left = PigsToGo;
            if (left > 0 && Getaway == null) Message?.Invoke($"{Gate.More(left)} open{(left == 1 ? "s" : "")} the road to the {RoadLeadsTo}.", 3.5f);
            Tip("alert", "Word gets round: hunters are more alert with each pig she frees.", 3.5f);
            return true;
        }

        void Fail()
        {
            if (!Waiting) return;
            Visitor.leaving = true;
            orbs.Clear();
            // In the Shed each has one turn; outside they come again when the others have been.
            if (!Place.captive) BackOfTheLine(Visitor.quest);
            Message?.Invoke(Place.captive ? "They couldn't wait. They'll come back next life." : "They couldn't wait. They'll be back a little later.", 3f);
        }

        void QuestBlast()
        {
            if (!Waiting) return;
            if (Visitor.quest.action == QuestAction.Blast && DistanceTo(Visitor) < Reach(QuestAction.Blast)) Succeed();
            else if (Visitor.quest.action == QuestAction.Tag) Giggle(Visitor);
            else if (Visitor.quest.action == QuestAction.Guide) Hearten();
            else if (Visitor.quest.action == QuestAction.ApproachButcher || Visitor.quest.action == QuestAction.Creep) { Visitor.blastUsed = true; Fail(); }
        }

        void QuestAte(Food food)
        {
            if (!Waiting) return;
            var action = Visitor.quest.action;
            if (action == QuestAction.EatNear && Vector2.Distance(food.position, Visitor.position) < Reach(QuestAction.EatNear)) Succeed();
            if (action == QuestAction.EatGolden && food.type == FoodType.Golden) Succeed();
        }

        void QuestHit()
        {
            if (!Waiting) return;
            if (Visitor.quest.action == QuestAction.SurviveAttack) Visitor.wasHit = true;
            if (Visitor.quest.action == QuestAction.Survive)
            {
                Visitor.surviveTime = 0f;
                Shout("Start again!", PopKind.Bad);
            }
        }
    }
}
