using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Nobody reaches the Sanctuary alone: the road out of a place opens once enough of its pigs are free. They are
    /// counted over all her lives, so a gate that has opened stays open. The Shed's pigs count with the Farm's.
    /// </summary>
    public static class Gate
    {
        /// <summary>The place on the road a pig belongs to: the Shed's belong to the Farm, where she gets to them from.</summary>
        public static int Home(GameConfig config, Quest quest)
        {
            int at = config.PlaceOf(quest);
            return config.Place(at).captive ? config.PlaceIndexAt(0f) : at;
        }

        /// <summary>How many more pigs of a place must be freed before the road goes on from there; 0 once it is open.</summary>
        public static int ToGo(GameConfig config, IReadOnlyList<Quest> quests, Progress progress, int place)
        {
            if (config.Place(place).captive) place = config.PlaceIndexAt(0f);
            // A sow has been further already (also in a save from before the gates).
            if (progress.furthestPlace > place || progress.reachedSanctuary) return 0;
            int free = 0;
            for (int i = 0; quests != null && i < quests.Count; i++)
            {
                if (Home(config, quests[i]) != place) continue;
                if (progress.completedQuests.Contains(quests[i].id) || progress.freedPigs.Exists(p => p.name == quests[i].pigName)) free++;
            }
            return Mathf.Max(0, Needed(config, quests, place) - free);
        }

        /// <summary>How many pigs of a place still wait for help (the Shed's with the Farm's).</summary>
        public static int StillWaiting(GameConfig config, IReadOnlyList<Quest> quests, Progress progress, int place)
        {
            int waiting = 0;
            for (int i = 0; quests != null && i < quests.Count; i++)
                if (Home(config, quests[i]) == place && !progress.completedQuests.Contains(quests[i].id) && !progress.freedPigs.Exists(p => p.name == quests[i].pigName)) waiting++;
            return waiting;
        }

        /// <summary>How many of a place's pigs open the road from there.</summary>
        public static int Needed(GameConfig config, IReadOnlyList<Quest> quests, int place)
        {
            int pigs = 0;
            for (int i = 0; quests != null && i < quests.Count; i++) if (Home(config, quests[i]) == place) pigs++;
            return Mathf.Min(config.Place(place).gatePigs, pigs);
        }

        public static bool IsOpen(GameConfig config, IReadOnlyList<Quest> quests, Progress progress, int place) =>
            ToGo(config, quests, progress, place) == 0;

        /// <summary>"1 more friend", "3 more friends": said so, as nothing speaks of captivity before she has seen the Shed.</summary>
        public static string More(int pigs) => $"{pigs} more friend{(pigs == 1 ? "" : "s")}";
    }

    /// <summary>
    /// The visitors of a place come one after another, and one she could not help comes again later. Once the gate is
    /// open a way out stands on the field (on the Farm the rescuer's truck): she leaves when she likes, or stays and
    /// frees more.
    /// </summary>
    public partial class HerdSim
    {
        /// <summary>Where she is on her way to while she leaves; -1 while she stays.</summary>
        int leavingFor = -1;
        float nextVisit, timeHere, atRoadOut;
        bool roadShown, toldToWait, stays;

        IReadOnlyList<Quest> AllQuests => book != null ? book.quests : null;

        /// <summary>The friends freed so far who open the road from here (no more than are needed), and how many it takes.</summary>
        public List<string> GateFriends(out int needed)
        {
            int home = Place.captive ? config.PlaceIndexAt(0f) : PlaceIndex;
            needed = Gate.Needed(config, AllQuests, home);
            var friends = new List<string>();
            for (int i = 0; AllQuests != null && i < AllQuests.Count && friends.Count < needed; i++)
            {
                var quest = AllQuests[i];
                if (Gate.Home(config, quest) == home && (Progress.completedQuests.Contains(quest.id) || Progress.freedPigs.Exists(p => p.name == quest.pigName))) friends.Add(quest.pigName);
            }
            return friends;
        }

        /// <summary>How many more pigs must be freed before she can go on from here.</summary>
        public int PigsToGo => Gate.ToGo(config, AllQuests, Progress, PlaceIndex);

        /// <summary>The way out stands open on the field.</summary>
        public bool RoadOpen => roadShown && !Place.captive && Getaway == null;
        /// <summary>Where she stands to leave.</summary>
        public Vector2 RoadOut => Place.roadOut;
        /// <summary>Where the road leads: "Town", or the Sanctuary at its end.</summary>
        public string RoadLeadsTo => Journey.Next(config, PlaceIndex);
        /// <summary>How far she is on her way out, 0 to 1.</summary>
        public float LeavingShare => config.leaveSeconds > 0f ? Mathf.Clamp01(atRoadOut / config.leaveSeconds) : 0f;
        /// <summary>She stands at the way out and is asked whether to go: answer with <see cref="Leave"/> or <see cref="Stay"/>. With no one to ask her, she goes.</summary>
        public event Action AskedToLeave;
        public int StillWaitingHere => Gate.StillWaiting(config, AllQuests, Progress, PlaceIndex);
        /// <summary>The way out has just opened up on the field.</summary>
        public event Action RoadOpened;

        bool NearRoadOut(Vector2 point, float within) => roadShown && Place.roadOut != Vector2.zero && (point - Place.roadOut).magnitude < within;

        /// <summary>A spot where standing takes her somewhere: the barn's doorstep, or the way out.</summary>
        bool OnTheWay(Vector2 point, float barn, float road) =>
            NearBarnDoor(point, barn) || Place.roadOut != Vector2.zero && (point - Place.roadOut).magnitude < road;

        void ResetRoad()
        {
            roadShown = stays = false;
            timeHere = atRoadOut = 0f;
            leavingFor = -1;
            nextVisit = CameBack || NextCaller()?.quest.action == QuestAction.Tag ? config.childFirstSeconds : config.visitorFirstSeconds;
        }

        /// <summary>The road opens a moment after she comes or the last pig is freed; standing at it, she leaves.</summary>
        void UpdateRoad(float dt)
        {
            if (Place.captive || leavingFor >= 0 || Place.roadOut == Vector2.zero) { atRoadOut = 0f; return; }
            timeHere += dt;
            if (!roadShown)
            {
                if (timeHere < config.roadOpenSeconds || Waiting || PigsToGo > 0) return;
                roadShown = true;
                ClearRocks();   // nothing is left lying under the truck
                RoadOpened?.Invoke();
                Message?.Invoke(OpenNews, 5f);
            }
            bool there = CrateStage == CrateStage.None && NearRoadOut(PlayerPosition, config.leaveReach);
            // Not while a visitor needs her, so no one is left behind by a wrong step.
            if (there && Waiting)
            {
                if (!toldToWait) Shout("Someone needs her!");
                toldToWait = true;
                there = false;
            }
            else if (!there) toldToWait = false;
            // She said she would stay: she is asked again only once she has been away from it.
            if (stays && !NearRoadOut(PlayerPosition, config.leaveReach + 12f)) stays = false;
            if (stays) there = false;
            atRoadOut = there ? atRoadOut + dt : Mathf.Max(0f, atRoadOut - dt * 2f);
            if (atRoadOut < config.leaveSeconds) return;
            atRoadOut = 0f;
            if (AskedToLeave == null) Leave();
            else AskedToLeave();
        }

        /// <summary>On along the road.</summary>
        public void Leave()
        {
            if (RoadOpen) leavingFor = config.NextOnRoad(PlaceIndex);
        }

        /// <summary>Not yet: the way out goes on waiting.</summary>
        public void Stay() => stays = true;

        string OpenNews
        {
            get
            {
                string where = $"the {RoadLeadsTo}", way = Place.getaway ? "The truck is here" : $"The way to {where} is open";
                if (NextCaller() == null) return way + "! Everyone here has been helped.";
                return $"{way}! Stand in the gold circle to go.";
            }
        }

        /// <summary>The next visitor of the place she is in: those she could not help are at the back of the line.</summary>
        Planned NextCaller()
        {
            foreach (var planned in lifeQuests)
                if (!planned.done && config.PlaceOf(planned.quest) == PlaceIndex) return planned;
            return null;
        }

        /// <summary>Outside the Shed the visitors come one after another, about one a minute, counted from when the last one came.</summary>
        void UpdateCallers(float dt)
        {
            nextVisit -= dt;
            if (Visitor != null) { nextVisit = Mathf.Max(nextVisit, config.visitorGapSeconds); return; }
            if (nextVisit > 0f || !(NextCaller() is Planned next)) return;
            nextVisit = config.visitorEverySeconds;
            SendVisitor(next.quest);
        }

        /// <summary>A visitor she could not help goes to the back of the line.</summary>
        void BackOfTheLine(Quest quest)
        {
            int at = lifeQuests.FindIndex(p => p.quest == quest);
            if (at < 0) return;
            var planned = lifeQuests[at];
            lifeQuests.RemoveAt(at);
            lifeQuests.Add(planned);
        }

        static readonly Vector3[] NoRocks = new Vector3[0];
        Vector3[] winterAndTruck;
        int rocksOf = -1;

        /// <summary>What stands in the way here just now: the Farm's rocks in the snow, and the truck while it waits.</summary>
        Vector3[] RocksHere(PlaceSettings place)
        {
            var winter = Season == Season.Winter && place.winterRocks != null ? place.winterRocks : NoRocks;
            if (!RoadOpen || !place.getaway || place.roadOut == Vector2.zero) return winter;
            int key = PlaceIndex * 2 + (winter.Length > 0 ? 1 : 0);
            if (rocksOf == key) return winterAndTruck;
            rocksOf = key;
            winterAndTruck = new Vector3[winter.Length + 1];
            winter.CopyTo(winterAndTruck, 0);
            winterAndTruck[winter.Length] = new Vector3(place.roadOut.x, place.roadOut.y - 32f, 24f);
            return winterAndTruck;
        }
    }
}
