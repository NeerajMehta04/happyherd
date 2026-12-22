using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A crate (a run of C squares on the map) and the pig shut in it, waiting for her rescuer.</summary>
    public class CratedSow
    {
        /// <summary>The quest that frees her; null for a crate with nobody in it.</summary>
        public Quest quest;
        /// <summary>The middle of the crate, in field pixels.</summary>
        public Vector2 centre;
        /// <summary>How long the crate is, in field pixels.</summary>
        public float length;
        /// <summary>Just outside its gate (the left end), where she steps out when she is freed.</summary>
        public Vector2 gate;
    }

    /// <summary>
    /// The pigs who wait in a place sit in its crates, youngest quest first in reading order, so the player can see
    /// who each visitor is coming for. A freed one's crate stands open, in this life and every later one.
    /// </summary>
    public partial class HerdSim
    {
        readonly List<CratedSow> crated = new List<CratedSow>();
        MapGrid cratedFor;

        /// <summary>The crates of the place she is in, each with the pig waiting in it (if any).</summary>
        public IReadOnlyList<CratedSow> CratedSows
        {
            get
            {
                if (cratedFor != Map) FillCrates();
                return crated;
            }
        }

        /// <summary>Her crate stands open: she was freed (or nobody was in it).</summary>
        public bool IsFree(CratedSow sow) => sow.quest == null || Progress.completedQuests.Contains(sow.quest.id);

        /// <summary>The crate the pig freed by <paramref name="quest"/> waits in here, or null.</summary>
        public CratedSow CrateOf(Quest quest)
        {
            foreach (var sow in CratedSows)
                if (sow.quest == quest) return sow;
            return null;
        }

        void FillCrates()
        {
            cratedFor = Map;
            crated.Clear();
            if (Map == null || Map.empty) return;
            var waiting = new List<Quest>();
            if (book != null)
                foreach (var quest in book.quests)
                    if (quest.action != QuestAction.Getaway && config.PlaceIndexAt(quest.age) == PlaceIndex) waiting.Add(quest);
            waiting.Sort((a, b) => a.age.CompareTo(b.age));

            float c = Map.cell;
            for (int y = 0; y < MapGrid.Squares; y++)
                for (int x = 0; x < MapGrid.Squares; x++)
                {
                    if (Map.At(x, y) != MapGrid.Crate || Map.At(x - 1, y) == MapGrid.Crate) continue;
                    int length = 1;
                    while (Map.At(x + length, y) == MapGrid.Crate) length++;
                    var centre = new Vector2((x + length / 2f) * c, (y + 0.5f) * c);
                    crated.Add(new CratedSow
                    {
                        quest = crated.Count < waiting.Count ? waiting[crated.Count] : null,
                        centre = centre,
                        length = length * c,
                        gate = Map.NearestOpen(centre - new Vector2(length * c / 2f + c * 0.6f, 0f), Body),
                    });
                }
        }
    }
}
