using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Nursing: locked in and slow. Weaned: the piglet has grown, the crate waits for an Oink Blast.</summary>
    public enum CrateStage { None, Nursing, Weaned }

    /// <summary>
    /// The farrowing crate: when a farmer takes a baby, the sow is locked in to nurse it.
    /// The world slows and the Oink Blast is locked until the piglet is weaned, then an Oink
    /// Blast breaks the crate open.
    /// </summary>
    public partial class HerdSim
    {
        public CrateStage CrateStage { get; private set; }
        public Vector2 CratePosition { get; private set; }
        public float NursingLeft { get; private set; }
        public float FarrowSeconds => config.farrowSeconds;

        /// <summary>How fast the world runs: slow while she nurses, normal otherwise.</summary>
        public float TimeScale => CrateStage == CrateStage.Nursing ? config.crateTimeScale : 1f;

        public event Action CrateClosed, CrateWeaned, CrateBroken;

        /// <summary>Where the first, second and last third of a taken baby's time fall.</summary>
        public static string BabyPhase(float timeLeft, float total)
        {
            float done = total > 0f ? 1f - timeLeft / total : 1f;
            return done < 4f / 24f ? "Nursing" : done < 10f / 24f ? "Weaner" : "Finisher";
        }

        void CloseCrate()
        {
            float margin = config.crateMargin, size = config.fieldSize;
            // On open floor: in a walled place, a square clear of walls all round.
            CratePosition = Map.NearestOpen(new Vector2(Mathf.Clamp(PlayerPosition.x, margin, size - margin),
                Mathf.Clamp(PlayerPosition.y, margin, size - margin)), Map.cell);
            PlayerPosition = CratePosition;
            CrateStage = CrateStage.Nursing;
            NursingLeft = config.farrowSeconds;
            CrateClosed?.Invoke();
            Message?.Invoke("Locked in a farrowing crate. She can't move while her piglet nurses.", 4f);
        }

        void UpdateCrate(float dt)
        {
            if (CrateStage != CrateStage.Nursing) return;
            NursingLeft -= dt;
            if (NursingLeft > 0f) return;
            NursingLeft = 0f;
            CrateStage = CrateStage.Weaned;
            CrateWeaned?.Invoke();
            Message?.Invoke("The piglet is weaned. Oink Blast to break out of the crate!", 5f);
        }

        void BreakCrate()
        {
            CrateStage = CrateStage.None;
            CrateBroken?.Invoke();
            Message?.Invoke("CRASH! She broke out of the crate!", 3f);
        }
    }
}
