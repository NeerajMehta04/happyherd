using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A place on the road a new life can begin from, for the buttons at the end of a life and the "Where to?" page.</summary>
    public class StartChoice
    {
        public int place;
        public string name;
        /// <summary>Her age as a life begins there.</summary>
        public int age;
        /// <summary>The pigs still waiting on that stretch of the road.</summary>
        public List<string> waiting = new List<string>();
        /// <summary>Where the last life got to: chosen unless she picks another.</summary>
        public bool picked;

        /// <summary>How many more of its pigs open the road on from here; 0 once it is open.</summary>
        public int toGo;
        /// <summary>The road is open as far as here, so a life can begin here.</summary>
        public bool reached = true;
        /// <summary>Every pig of this stretch of the road, and whether she is free.</summary>
        public List<(string name, bool free)> pigs = new List<(string name, bool free)>();

        public string WaitingLine => waiting.Count == 0 ? "All free" : $"{waiting.Count} waiting";
    }

    /// <summary>
    /// No life has to begin all over again: a new one can start in any place on the road whose gate has opened,
    /// at that place's age, in a season of its own and with a freed friend come to greet her.
    /// </summary>
    public static class FreshStart
    {
        /// <summary>The places on the road that are open to her: the Farm always, and each next one once the gate before it is open.</summary>
        public static List<int> Reached(GameConfig config, IReadOnlyList<Quest> quests, Progress progress)
        {
            var reached = new List<int>();
            for (int p = config.PlaceIndexAt(0f); p < config.PlaceCount; p = config.NextOnRoad(p))
            {
                reached.Add(p);
                if (!Gate.IsOpen(config, quests, progress, p)) break;
            }
            return reached;
        }

        /// <summary>Where the next life begins if she picks nothing: where the last one got to.</summary>
        public static int Usual(GameConfig config, IReadOnlyList<Quest> quests, Progress progress)
        {
            var reached = Reached(config, quests, progress);
            // A save from before the choice knows only where its last life ended.
            int place = progress.startPlace > 0 ? progress.startPlace : progress.lastPlace;
            return reached.Contains(place) ? place : reached[0];
        }

        /// <summary>The first place on the road where a pig still waits (after a life that reached the Sanctuary), or the Farm.</summary>
        public static int FirstWaiting(GameConfig config, IReadOnlyList<Quest> quests, Progress progress)
        {
            foreach (int place in Reached(config, quests, progress))
                if (Waiting(config, quests, progress, place).Count > 0) return place;
            return config.PlaceIndexAt(0f);
        }

        /// <summary>The pigs still waiting in a place; the Shed's count with the Farm's, where she gets to them from.</summary>
        public static List<string> Waiting(GameConfig config, IReadOnlyList<Quest> quests, Progress progress, int place)
        {
            var names = new List<string>();
            foreach (var quest in quests)
                if (Gate.Home(config, quest) == place && !progress.freedPigs.Exists(p => p.name == quest.pigName)) names.Add(quest.pigName);
            return names;
        }

        public static List<StartChoice> Choices(GameConfig config, IReadOnlyList<Quest> quests, Progress progress)
        {
            int usual = Usual(config, quests, progress);
            return Reached(config, quests, progress).ConvertAll(p => new StartChoice
            {
                place = p, name = config.Place(p).name, age = Mathf.RoundToInt(config.Place(p).startAge),
                waiting = Waiting(config, quests, progress, p), picked = p == usual, toGo = Gate.ToGo(config, quests, progress, p),
            });
        }

        /// <summary>Every place on the road, for the map: those she has reached as in <see cref="Choices"/>, and those still ahead.</summary>
        public static List<StartChoice> Road(GameConfig config, IReadOnlyList<Quest> quests, Progress progress)
        {
            var road = Choices(config, quests, progress);
            for (int p = config.NextOnRoad(road[road.Count - 1].place); p < config.PlaceCount; p = config.NextOnRoad(p))
                road.Add(new StartChoice
                {
                    place = p, name = config.Place(p).name, age = Mathf.RoundToInt(config.Place(p).startAge),
                    waiting = Waiting(config, quests, progress, p), reached = false, toGo = Gate.ToGo(config, quests, progress, p),
                });
            foreach (var stop in road)
            {
                // The freed ones first, so the row fills up from the left.
                foreach (var quest in quests)
                    if (Gate.Home(config, quest) == stop.place && !stop.waiting.Contains(quest.pigName)) stop.pigs.Add((quest.pigName, true));
                foreach (var name in stop.waiting) stop.pigs.Add((name, false));
            }
            return road;
        }

        /// <summary>One of <paramref name="count"/>, but not the last one again when there is another. <paramref name="roll"/> is 0 to 1.</summary>
        public static int Other(int count, int last, float roll)
        {
            if (count <= 1) return 0;
            if (last < 0 || last >= count) return Mathf.Min(count - 1, (int)(roll * count));
            int pick = Mathf.Min(count - 2, (int)(roll * (count - 1)));
            return pick >= last ? pick + 1 : pick;
        }
    }

    public partial class HerdSim
    {
        /// <summary>The place this life begins in; the Farm unless set before <see cref="Start"/>.</summary>
        public int StartPlace { get; set; } = -1;
        /// <summary>The season this life begins in; set before <see cref="Start"/>.</summary>
        public Season FirstSeason { get; private set; }
        /// <summary>The freed pig who comes to greet her as this life begins; null for none.</summary>
        public Quest Greeter { get; set; }

        public void BeginIn(Season season) => FirstSeason = Season = season;

        bool BeginsLater => StartPlace > 0 && StartPlace < config.PlaceCount && !config.Place(StartPlace).captive
            && StartPlace != config.PlaceIndexAt(0f);

        /// <summary>
        /// A life that begins further along the road: she is as old as that place asks, and arrives there as she would
        /// have on foot. The Town begins with the Getaway while the filmmaker's pig still waits: that is where she is freed.
        /// </summary>
        void BeginAt(int place)
        {
            Age = config.Place(place).startAge;
            int before = PlaceIndex;
            while (config.NextOnRoad(before) < place) before = config.NextOnRoad(before);
            bool filmerWaits = book != null && book.quests.Exists(q => q.action == QuestAction.Getaway && !Progress.completedQuests.Contains(q.id));
            if (config.Place(before).getaway && filmerWaits)
            {
                PlaceIndex = before;
                leavingFor = place;
                StartGetaway();
                return;
            }
            Arrive(place);
        }

        /// <summary>A freed friend is there as the life begins, a few steps away; she stays till they meet.</summary>
        void Greet()
        {
            if (Greeter == null) return;
            var quest = Greeter;
            Greeter = null;
            if (friends.Exists(f => f.name == quest.pigName)) return;
            var at = Map.NearestOpen(PlayerPosition + new Vector2(Next() < 0.5f ? -95f : 95f, 20f), Body);
            var friend = new Friend { name = quest.pigName, color = quest.cardColor, position = at, target = at, pause = 3f };
            friend.facing = Mathf.Sign(PlayerPosition.x - at.x);
            friends.Add(friend);
            FriendArrived?.Invoke(friend);
            Message?.Invoke($"{quest.pigName} came to greet her! Meet her for a super Oink.", 3.5f);
        }
    }
}
