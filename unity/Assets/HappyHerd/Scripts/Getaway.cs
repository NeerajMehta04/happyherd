using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Getaway, a short chase between the Farm and the Town: a rescuer drives her away in a pickup with
    /// straw bales on the back, and the farmer's pickup closes in. She walks along the truck bed; an Oink at
    /// the back pushes a bale off, and the farmer falls behind when he hits it. If he catches up she loses
    /// some life and a bale, and the chase goes on. When the time is up he is lost.
    /// A filmmaker may drive alongside: push enough bales off while she films and her pig goes free.
    /// </summary>
    public class Getaway
    {
        readonly GameConfig config;

        /// <summary>Seconds since it began.</summary>
        public float Time { get; private set; }
        public float Seconds => config.getawaySeconds;
        public bool Done => Time >= config.getawaySeconds;
        public int Bales { get; private set; }
        /// <summary>How far behind the farmer is: 1 far back, 0 caught up.</summary>
        public float Gap { get; private set; }
        /// <summary>Where she stands on the truck bed: 0 at the back (by the bales), 1 at the cab.</summary>
        public float SowX { get; private set; } = 0.7f;
        public float BlastCooldown { get; private set; }
        public int TimesCaught { get; private set; }

        /// <summary>The filmmaker driving alongside, or null when there is none this time.</summary>
        public Quest Filmer { get; }
        /// <summary>Bales pushed off while she films.</summary>
        public int Filmed { get; private set; }
        public bool FilmerDone { get; private set; }
        public bool Filming => Filmer != null && !FilmerDone && Time >= config.getawayFilmStart && Time < config.getawayFilmStart + config.getawayFilmSeconds;

        /// <summary>She is close enough to the bales to push one.</summary>
        public bool AtBack => SowX <= config.getawayReach;

        /// <summary>A bale went off the back; whether the filmmaker saw it.</summary>
        public event Action<bool> BalePushed;
        /// <summary>The farmer ran into a bale and fell behind.</summary>
        public event Action BaleHit;
        /// <summary>He caught up: damage dealt.</summary>
        public event Action<float> Caught;
        /// <summary>Enough bales went off while she filmed: her pig goes free.</summary>
        public event Action<Quest> FilmerFreed;
        public event Action<string, float> Message;

        /// <summary>A bale rolling back along the road towards the farmer.</summary>
        public class RoadBale
        {
            /// <summary>How far it had to go when it fell, and how far is left (in the units of the gap).</summary>
            public float start, left;
        }

        /// <summary>Bales on the road behind the truck.</summary>
        public readonly System.Collections.Generic.List<RoadBale> OnRoad = new System.Collections.Generic.List<RoadBale>();

        public Getaway(GameConfig config, Quest filmer = null)
        {
            this.config = config;
            Bales = config.getawayBales;
            Gap = config.getawayFarmerStart;
            Filmer = filmer;
        }

        /// <param name="direction">Left and right walk her along the bed (x: -1 to the back, 1 to the cab).</param>
        public void Step(float dt, Vector2 direction, float damage)
        {
            if (Done) return;
            Time += dt;
            BlastCooldown = Mathf.Max(0f, BlastCooldown - dt);
            SowX = Mathf.Clamp01(SowX + direction.x * config.getawayWalkSpeed * dt);

            // He closes in; a bale on the road is reached once the gap it has to cover is used up.
            Gap -= config.getawayCloseRate * dt;
            for (int i = OnRoad.Count - 1; i >= 0; i--)
            {
                OnRoad[i].left -= config.getawayBaleSpeed * dt;
                if (OnRoad[i].left > 0f) continue;
                OnRoad.RemoveAt(i);
                Gap = Mathf.Min(1f, Gap + config.getawayBaleKnockback);
                BaleHit?.Invoke();
                Message?.Invoke("He hit the bale! The farmer falls behind.", 2f);
            }
            if (Gap <= 0f)
            {
                TimesCaught++;
                if (Bales > 0) Bales--;
                Gap = config.getawayCatchKnockback;
                Caught?.Invoke(damage);
                Message?.Invoke($"He caught up! -{damage:0.#} life. Push the bales off!", 2.5f);
            }
            if (Filmer != null && !FilmerDone && Filmed < config.getawayFilmBales && Time >= config.getawayFilmStart + config.getawayFilmSeconds)
                FilmerDone = true;   // she drove off without the shot; the filmmaker waits for another life
            if (Done) Message?.Invoke("We lost him! On to the Town.", 3f);
        }

        /// <summary>An Oink: at the back of the truck it pushes a bale off. Returns whether it was used.</summary>
        public bool Blast()
        {
            if (Done || BlastCooldown > 0f) return false;
            BlastCooldown = config.getawayBlastCooldown;
            if (Bales == 0) { Message?.Invoke("No bales left! Hold on!", 1.8f); return true; }
            if (!AtBack) { Message?.Invoke("Get to the back of the truck to push a bale off!", 2f); return true; }
            Bales--;
            OnRoad.Add(new RoadBale { start = Gap, left = Gap });   // it has as far to go as he is behind
            bool seen = Filming;
            BalePushed?.Invoke(seen);
            if (seen && ++Filmed >= config.getawayFilmBales)
            {
                FilmerDone = true;
                FilmerFreed?.Invoke(Filmer);
            }
            else Message?.Invoke(seen ? $"The filmmaker got it! {Filmed} of {config.getawayFilmBales}" : "A bale tumbles onto the road!", 2f);
            return true;
        }
    }

    /// <summary>The Getaway in the game's rules: it starts when she leaves a place with <c>getaway</c> on.</summary>
    public partial class HerdSim
    {
        /// <summary>The chase on the road, or null while she is on foot.</summary>
        public Getaway Getaway { get; private set; }
        public event Action<Getaway> GetawayStarted;
        public event Action GetawayEnded;
        bool tookGetaway;
        Quest filmedOnTheRoad;

        void StartGetaway()
        {
            Quest filmer = null;
            if (book != null)
                foreach (var quest in book.quests)
                    if (quest.action == QuestAction.Getaway && !Progress.completedQuests.Contains(quest.id) && Progress.livesLived >= quest.minLives)
                    {
                        filmer = quest;
                        break;
                    }
            Getaway = new Getaway(config, filmer);
            farmers.Clear();
            butchers.Clear();
            Hay = null;
            Hidden = false;
            Getaway.Message += (text, seconds) => Message?.Invoke(text, seconds);
            Getaway.Caught += damage =>
            {
                Life = Mathf.Max(0f, Life - damage);
                if (Life <= 0f) EndLife(Phase.GameOver, LifeEnd.Struck);
            };
            Getaway.FilmerFreed += quest =>
            {
                filmedOnTheRoad = quest;
                Free(quest);
            };
            GetawayStarted?.Invoke(Getaway);
            Message?.Invoke("A rescuer smashed the gate and drives her away! The farmer is right behind: Oink at the back to push bales off.", 5f);
        }

        /// <summary>The chase instead of the field. Her age and needs wait; only being caught costs life.</summary>
        void StepGetaway(float dt, Vector2 direction)
        {
            Getaway.Step(dt, direction, config.getawayCatchDamage * (1f - Perks[PerkKind.ThickSkin]));
            if (Phase != Phase.Playing || !Getaway.Done) return;
            Getaway = null;
            tookGetaway = true;
            GetawayEnded?.Invoke();
        }

        /// <summary>After the road, the pig the filmmaker freed joins her in the new place.</summary>
        void WelcomeFilmedFriend()
        {
            if (filmedOnTheRoad == null) return;
            AddFriend(filmedOnTheRoad.pigName, filmedOnTheRoad.cardColor, Map.NearestOpen(PlayerPosition + new Vector2(70f, 0f), Body));
            filmedOnTheRoad = null;
        }
    }
}
