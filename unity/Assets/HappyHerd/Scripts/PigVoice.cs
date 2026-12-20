using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The moments that make the pig, or the herd, call out.</summary>
    public enum Call { Hit, Taken, Danger, Hungry, Eat, Joy, Reunion, Calm }

    /// <summary>Full plays every call; Gentle swaps screams for soft, quiet ones; Off is silent.</summary>
    public enum SoundMode { Full, Gentle, Off }

    /// <summary>
    /// Real pig calls: short low grunts for good moments, long high squeals for bad ones.
    /// Clips are in Resources/Sounds/Pig, named after the call and a number (hit_1, taken_2...).
    /// </summary>
    public class PigVoice : MonoBehaviour
    {
        public const string ModeKey = "hh_sound";

        // How loud each call is, and how much it matters when two want to play at once.
        static readonly Dictionary<Call, (float volume, int priority)> Traits = new()
        {
            [Call.Hit] = (1f, 5), [Call.Taken] = (0.9f, 4), [Call.Danger] = (0.7f, 3), [Call.Hungry] = (0.6f, 2),
            [Call.Eat] = (0.8f, 1), [Call.Joy] = (0.9f, 3), [Call.Reunion] = (1f, 3), [Call.Calm] = (0.6f, 2),
        };

        // Seconds between calls that repeat while a situation goes on.
        const float HungryEvery = 6f, DangerEvery = 4f, CalmEvery = 3.5f, EatEvery = 1.5f, CrateEvery = 4f;
        const float HungerBelow = 25f, DangerRange = 130f;

        readonly Dictionary<Call, AudioClip[]> clips = new();
        readonly Dictionary<Call, int> lastPlayed = new();
        AudioSource source;
        int playingPriority;
        float hungryTimer, dangerTimer, calmTimer, eatTimer, crateTimer;

        public SoundMode Mode { get; private set; }

        /// <summary>What to play for a call in a mode, and how loud, or null for silence.</summary>
        public static (Call call, float volume)? Resolve(Call call, SoundMode mode)
        {
            if (mode == SoundMode.Off) return null;
            float volume = Traits[call].volume;
            if (mode == SoundMode.Full) return (call, volume);
            switch (call)
            {
                case Call.Hit: return (Call.Danger, 0.35f);     // a short surprised squeak, not a scream
                case Call.Taken: return (Call.Hungry, 0.35f);   // a plaintive call, not a squeal
                case Call.Danger:
                case Call.Hungry: return (Call.Hungry, 0.3f);
                default: return (call, volume);
            }
        }

        public static SoundMode Next(SoundMode mode) => (SoundMode)(((int)mode + 1) % 3);

        public static string Label(SoundMode mode) => "Sound: " + mode;

        public static SoundMode LoadMode(string key = ModeKey) =>
            (SoundMode)Mathf.Clamp(PlayerPrefs.GetInt(key, (int)SoundMode.Full), 0, 2);

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            foreach (Call call in System.Enum.GetValues(typeof(Call)))
                clips[call] = Resources.LoadAll<AudioClip>("Sounds/Pig")
                    .Where(c => c.name.StartsWith(call.ToString().ToLowerInvariant() + "_"))
                    .OrderBy(c => c.name).ToArray();
            Mode = LoadMode();
        }

        public int ClipCount(Call call) => clips[call].Length;

        public void Cycle(string key = ModeKey)
        {
            Mode = Next(Mode);
            PlayerPrefs.SetInt(key, (int)Mode);
            PlayerPrefs.Save();
            if (Mode == SoundMode.Off) Stop();
        }

        public void Stop()
        {
            source.Stop();
            playingPriority = 0;
            hungryTimer = dangerTimer = calmTimer = eatTimer = crateTimer = 0f;
        }

        public void Play(Call call)
        {
            var resolved = Resolve(call, Mode);
            if (resolved == null) return;
            var (actual, volume) = resolved.Value;
            if (call == Call.Eat && eatTimer > 0f) return;
            int priority = Traits[call].priority;
            if (source.isPlaying && priority < playingPriority) return;

            var options = clips[actual];
            if (options.Length == 0) return;
            if (call == Call.Eat) eatTimer = EatEvery;
            // Never the same clip twice in a row.
            int pick = Random.Range(0, options.Length);
            if (options.Length > 1 && lastPlayed.TryGetValue(actual, out var last) && pick == last)
                pick = (pick + 1 + Random.Range(0, options.Length - 1)) % options.Length;
            lastPlayed[actual] = pick;

            source.Stop();
            source.clip = options[pick];
            source.volume = volume;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.Play();
            playingPriority = priority;
        }

        /// <summary>Calls that repeat while a situation lasts: starving, hunters close by, nirvana.</summary>
        public void Tick(HerdSim sim, float dt)
        {
            if (sim.Phase == Phase.GameOver) return;
            eatTimer -= dt;
            hungryTimer -= dt;
            dangerTimer -= dt;
            calmTimer -= dt;

            crateTimer -= dt;
            if (sim.CrateStage == CrateStage.Nursing && crateTimer <= 0f)
            {
                Play(Call.Taken);
                crateTimer = CrateEvery;
            }

            if (sim.Phase == Phase.Nirvana)
            {
                if (calmTimer <= 0f) { Play(Call.Calm); calmTimer = CalmEvery; }
                return;
            }
            if (sim.Phase != Phase.Playing) return;

            if (sim.Hunger < HungerBelow && hungryTimer <= 0f)
            {
                Play(Call.Hungry);
                hungryTimer = HungryEvery;
            }
            if (sim.InMud && calmTimer <= 0f)
            {
                Play(Call.Calm);
                calmTimer = CalmEvery;
            }
            if (dangerTimer <= 0f && HuntersNear(sim) >= 2)
            {
                Play(Call.Danger);
                dangerTimer = DangerEvery;
            }
        }

        static int HuntersNear(HerdSim sim)
        {
            int near = 0;
            foreach (var farmer in sim.Farmers)
                if (farmer.state != HunterState.Fleeing && Close(sim, farmer)) near++;
            foreach (var butcher in sim.Butchers)
                if (butcher.state != HunterState.Fleeing && Close(sim, butcher)) near++;
            return near;
        }

        static bool Close(HerdSim sim, Hunter hunter) =>
            (hunter.position - sim.PlayerPosition).sqrMagnitude < DangerRange * DangerRange;
    }
}
