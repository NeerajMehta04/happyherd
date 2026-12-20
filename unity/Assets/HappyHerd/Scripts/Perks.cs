using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What a freed pig does for the herd in later lives.</summary>
    public enum PerkKind
    {
        None, BlastRecharge, BlastRange, SlowHunger, Speed, FoodValue, HappyGain, ThickSkin, BabyTime, Patience,
    }

    /// <summary>The combined help of every freed pig, as fractions (0.05 is 5%).</summary>
    public class PerkTotals
    {
        readonly float[] amounts = new float[Enum.GetValues(typeof(PerkKind)).Length];

        public float this[PerkKind kind]
        {
            get => amounts[(int)kind];
            private set => amounts[(int)kind] = value;
        }

        public static readonly PerkTotals None = new PerkTotals();

        /// <summary>Adds up the perks of the pigs that are free. Pigs whose quest is gone are ignored.</summary>
        public static PerkTotals Of(Progress progress, QuestBook book)
        {
            var totals = new PerkTotals();
            if (progress == null || book == null) return totals;
            foreach (var pig in progress.freedPigs)
            {
                var quest = book.quests.Find(q => q.pigName == pig.name);
                if (quest != null && quest.perk != PerkKind.None) totals[quest.perk] += quest.perkAmount;
            }
            return totals;
        }

        public static string Describe(PerkKind kind, float amount)
        {
            int percent = Mathf.RoundToInt(amount * 100f);
            switch (kind)
            {
                case PerkKind.BlastRecharge: return $"Oink recharges {percent}% faster";
                case PerkKind.BlastRange: return $"Oink reaches {percent}% further";
                case PerkKind.SlowHunger: return $"Hunger comes {percent}% slower";
                case PerkKind.Speed: return $"Runs {percent}% faster";
                case PerkKind.FoodValue: return $"Food fills {percent}% more";
                case PerkKind.HappyGain: return $"Joy recovers {percent}% faster";
                case PerkKind.ThickSkin: return $"Strikes hurt {percent}% less";
                case PerkKind.BabyTime: return $"Babies reach market {percent}% later";
                case PerkKind.Patience: return $"Visitors wait {percent}% longer";
                default: return "";
            }
        }

        public static string Describe(Quest quest) => Describe(quest.perk, quest.perkAmount);

        /// <summary>One perk per pig, chosen to fit its story; the amounts can be changed in the Inspector.</summary>
        public static readonly Dictionary<string, (PerkKind kind, float amount)> Defaults = new()
        {
            ["child-bond"] = (PerkKind.HappyGain, 0.08f),            // Bella: a child's bond
            ["photographer"] = (PerkKind.FoodValue, 0.05f),          // Oink: everyone shares snacks
            ["investigator"] = (PerkKind.BlastRange, 0.05f),         // Maya: sees danger from afar
            ["scientist"] = (PerkKind.SlowHunger, 0.04f),            // Milo: clever with his food
            ["journalist"] = (PerkKind.BlastRecharge, 0.05f),        // Rosie: a voice that carries
            ["kind-vet"] = (PerkKind.ThickSkin, 0.04f),              // Hazel: patches up wounds
            ["chef"] = (PerkKind.FoodValue, 0.05f),                  // Clover: makes food go further
            ["filmmaker"] = (PerkKind.HappyGain, 0.08f),             // River: knows how grief heals
            ["tech-founder"] = (PerkKind.Speed, 0.03f),              // Pip: quick thinker, quick feet
            ["whistleblower"] = (PerkKind.Patience, 0.05f),          // Cedar: waits for the truth
            ["schoolteacher"] = (PerkKind.BabyTime, 0.06f),          // Willow: teaches hope
            ["lawyer"] = (PerkKind.ThickSkin, 0.04f),                // Sage: stands her ground
            ["ballot-organizer"] = (PerkKind.BabyTime, 0.06f),       // Pearl: never gives up on a vote
            ["sanctuary-founder"] = (PerkKind.SlowHunger, 0.04f),    // Fern: a safe place to graze
            ["env-lawyer"] = (PerkKind.BlastRange, 0.05f),           // Ash: far-reaching case
            ["author"] = (PerkKind.HappyGain, 0.08f),                // Bramble: stories that cheer
            ["corp-ethics"] = (PerkKind.FoodValue, 0.05f),           // Bruno: better supply
            ["politician"] = (PerkKind.BlastRecharge, 0.05f),        // Acorn: speaks up again and again
            ["butcher-redemption"] = (PerkKind.ThickSkin, 0.04f),    // Storm: knows where blows land
            ["news-crew"] = (PerkKind.Speed, 0.03f),                 // Nova: always on the move
        };
    }
}
