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

        /// <summary>Half the length and depth of the Shed's flat crate.</summary>
        static readonly Vector2 CrateHalf = new Vector2(44f, 18f);

        /// <summary>Whether the Shed's flat crate stands clear of walls, posts and the other crates here.</summary>
        public bool CrateFits(Vector2 centre)
        {
            for (int x = -4; x <= 4; x++)
                for (int y = -1; y <= 1; y++)
                    if (!Map.Fits(centre + new Vector2(CrateHalf.x * x / 4f, CrateHalf.y * y), 1f)) return false;
            return true;
        }

        /// <summary>The spot closest to her with room for the flat crate.</summary>
        Vector2 RoomForCrate(Vector2 near)
        {
            if (CrateFits(near)) return near;
            const float step = 6f;
            Vector2 best = near;
            float closest = float.MaxValue;
            for (float x = CrateHalf.x; x <= config.fieldSize - CrateHalf.x; x += step)
                for (float y = CrateHalf.y; y <= config.fieldSize - CrateHalf.y; y += step)
                {
                    var at = new Vector2(x, y);
                    float away = (at - near).sqrMagnitude;
                    if (away < closest && CrateFits(at)) { best = at; closest = away; }
                }
            return best;
        }

        void CloseCrate()
        {
            float margin = config.crateMargin, size = config.fieldSize;
            // On open floor: in a walled place, a square clear of walls all round.
            CratePosition = Place.captive ? RoomForCrate(PlayerPosition) : Map.NearestOpen(new Vector2(Mathf.Clamp(PlayerPosition.x, margin, size - margin),
                Mathf.Clamp(PlayerPosition.y, margin, size - margin)), Map.cell);
            PlayerPosition = CratePosition;
            CrateStage = CrateStage.Nursing;
            NursingLeft = config.farrowSeconds;
            CrateClosed?.Invoke();
            Message?.Invoke("Locked in a farrowing crate while her piglet nurses.", 4f);
        }

        void UpdateCrate(float dt)
        {
            if (CrateStage != CrateStage.Nursing) return;
            NursingLeft -= dt;
            if (NursingLeft > 0f) return;
            NursingLeft = 0f;
            CrateStage = CrateStage.Weaned;
            CrateWeaned?.Invoke();
            Message?.Invoke("The piglet is weaned. Oink to break out of the crate!", 5f);
        }

        void BreakCrate()
        {
            CrateStage = CrateStage.None;
            CrateBroken?.Invoke();
            Shout("CRASH! She broke out!", PopKind.Good);
        }
    }
}
