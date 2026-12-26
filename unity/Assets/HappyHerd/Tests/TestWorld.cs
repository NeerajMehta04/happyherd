using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    static class TestWorld
    {
        /// <summary>
        /// The farm's rules on an open field for her whole life, for tests about something other than the
        /// places (nothing takes her away: caught, she is crated where she stands).
        /// </summary>
        public static GameConfig OpenField()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.places = new[] { new PlaceSettings("Farm", 0f) };
            // No arrival moment: it has its own test in QuestTests.
            config.questIntroSeconds = 0f;
            return config;
        }

        /// <summary>
        /// Gets her into the Shed as in play: a farmer catches her on the Farm, she wakes in the crate there, nurses,
        /// and breaks out with an Oink. She is left standing beside it, with her Oink charged again.
        /// </summary>
        public static HerdSim LockIn(HerdSim sim)
        {
            sim.AddFarmer(sim.PlayerPosition);
            for (int i = 0; i < 2000 && sim.CrateStage != CrateStage.Weaned; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.Place.captive, "she is in the Shed");
            Assert.AreEqual(CrateStage.Weaned, sim.CrateStage);
            for (int i = 0; i < 2000 && sim.BlastCooldown > 0f; i++) sim.Step(0.05f, Vector2.zero);
            Assert.IsTrue(sim.Blast());
            Assert.AreEqual(CrateStage.None, sim.CrateStage, "out of the crate");
            for (int i = 0; i < 2000 && sim.BlastCooldown > 0f; i++) sim.Step(0.05f, Vector2.zero);
            return sim;
        }

        /// <summary>Frees pigs of a place (the Shed's count with the Farm's) until its gate is open.</summary>
        public static void OpenGate(GameConfig config, QuestBook book, Progress progress, int place)
        {
            foreach (var quest in book.quests)
            {
                if (Gate.IsOpen(config, book.quests, progress, place)) return;
                if (Gate.Home(config, quest) != place || progress.completedQuests.Contains(quest.id)) continue;
                progress.completedQuests.Add(quest.id);
                progress.freedPigs.Add(new FreedPig { name = quest.pigName });
            }
            Assert.IsTrue(Gate.IsOpen(config, book.quests, progress, place));
        }

        /// <summary>
        /// She walks out by the open road and waits at it until she is in the next place, or at the Sanctuary (the
        /// Getaway, if there is one, runs its course). Without a quest book every gate is open.
        /// </summary>
        public static HerdSim GoOn(HerdSim sim, float atMost = 120f)
        {
            int from = sim.PlaceIndex;
            for (float t = 0f; t < atMost && sim.PlaceIndex == from && sim.Phase == Phase.Playing; t += 0.05f)
            {
                if (sim.RoadOpen && (sim.PlayerPosition - sim.RoadOut).magnitude > 5f) sim.PlayerPosition = sim.RoadOut;
                sim.Step(0.05f, Vector2.zero);
            }
            Assert.IsTrue(sim.PlaceIndex != from || sim.Phase != Phase.Playing, "she got away from place " + from);
            return sim;
        }
    }
}
