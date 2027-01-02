using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What a visitor asks for. Getaway is done on the road: bales pushed off while the filmmaker films.</summary>
    public enum QuestAction { Approach, ApproachButcher, EatNear, EatGolden, Blast, Sequence, SurviveAttack, Survive, Spin, Alive, Getaway, LeadCamera, OinkOnCue, Fetch, Tag, Race, Sniff, Votes, WalkAlong, Posters, Creep, Photos, Recipe, Buckets, Guide, Samples, Lights, Drawing }

    [Serializable]
    public class Quest
    {
        public string id;
        public float age;
        [Tooltip("Comes to the Shed while she is locked in there, one after another by age, not at this age.")]
        public bool captive;
        public string label;
        public string hint;
        public QuestAction action;
        /// <summary>How long to stay close (approach) or stay unhurt (survive).</summary>
        public float seconds;
        public int minLives;
        public Color bodyColor;
        public Color cardColor;
        public string pigName;
        public string pigStory;
        /// <summary>What this pig does for the herd once it is free; the amount is a fraction (0.05 is 5%).</summary>
        public PerkKind perk;
        public float perkAmount;

        [Tooltip("What the visitor says as their task is done: what their deed will change.")]
        public string thanks;

        [Header("Her breed")]
        [Tooltip("The real breed she is, shown in the journal.")]
        public string breed;
        [Tooltip("One line about her breed, for the journal.")]
        [TextArea(1, 3)]
        public string breedNote;
        [Tooltip("Her coat colour (never the sow's pink).")]
        public Color coat = Color.white;
        [Tooltip("The markings on her coat.")]
        public CoatPattern pattern;
        [Tooltip("The colour of her markings.")]
        public Color marks = Color.white;
        [Tooltip("A second marking colour, taking turns with the first (clear: none).")]
        public Color marks2 = Color.clear;
        [Tooltip("The parts of her that have a colour of their own.")]
        public PigParts parts;
        [Tooltip("The colour of those parts.")]
        public Color partColour = Color.white;
        [Tooltip("The bare skin that shows at her snout, inner ears and cheeks; its alpha is how strongly (clear: not at all).")]
        public Color skin = Color.clear;
        [Tooltip("How big she is beside the others (1: as big as the sow; small breeds less).")]
        public float size = 1f;
    }

    /// <summary>The visitors and the pigs they free, ported from events.js.</summary>
    [CreateAssetMenu(menuName = "Happy Herd/Quest Book")]
    public class QuestBook : ScriptableObject
    {
        public List<Quest> quests = Defaults();

        /// <summary>Gives every pig its default perk, for a quest book saved before perks existed.</summary>
        /// <summary>Gives every pig her default breed, for a quest book saved before breeds existed.</summary>
        public void ApplyDefaultBreeds(bool overwrite = false)
        {
            foreach (var quest in quests) Breeds.Apply(quest, overwrite);
        }

        /// <summary>Gives every visitor their default task and hint, for a quest book saved before the tasks changed.</summary>
        public void ApplyDefaultTasks()
        {
            var story = Story();
            foreach (var quest in quests)
            {
                var now = story.Find(q => q.id == quest.id);
                if (now != null) (quest.action, quest.hint, quest.seconds) = (now.action, now.hint, now.seconds);
            }
        }

        /// <summary>Gives every visitor their default thank-you line, for a quest book saved before lines existed.</summary>
        public void ApplyDefaultLines(bool overwrite = false)
        {
            foreach (var quest in quests) QuestCues.Apply(quest, overwrite);
        }

        public void ApplyDefaultPerks()
        {
            foreach (var quest in quests)
                if (PerkTotals.Defaults.TryGetValue(quest.id, out var perk))
                    (quest.perk, quest.perkAmount) = perk;
        }

        static Quest Q(string id, float age, string label, string hint, QuestAction action, float seconds,
            string bodyHex, string cardHex, string pigName, string pigStory, int minLives = 0) => new Quest
        {
            id = id, age = age, label = label, hint = hint, action = action, seconds = seconds, minLives = minLives,
            bodyColor = Painter.Hex(bodyHex), cardColor = Painter.Hex(cardHex), pigName = pigName, pigStory = pigStory,
        };

        const string Cream = "#FFF8E7";

        /// <summary>The four who come to the Shed while she is locked in, in this order (by age).</summary>
        public static readonly string[] InTheShed = { "investigator", "kind-vet", "journalist", "whistleblower" };

        static List<Quest> Defaults()
        {
            var quests = Story();
            foreach (var quest in quests)
            {
                if (PerkTotals.Defaults.TryGetValue(quest.id, out var perk))
                    (quest.perk, quest.perkAmount) = perk;
                Breeds.Apply(quest);
                QuestCues.Apply(quest);
                quest.captive = System.Array.IndexOf(InTheShed, quest.id) >= 0;
            }
            return quests;
        }

        static List<Quest> Story() => new List<Quest>
        {
            Q("child-bond", 0.25f, "A child", "Run after them and touch them. An Oink makes them stop and giggle!", QuestAction.Tag, 0,
                "#60A5FA", "#60A5FA", "Bella", "A game of tag grew into a lifelong friendship"),
            Q("photographer", 2.4f, "A photographer", "Stay inside the photo frame until it clicks. It wanders off!", QuestAction.Photos, 0,
                "#F472B6", "#F472B6", "Nina", "A viral photo reached millions of hearts"),
            Q("investigator", 0.6f, "An investigator", "They follow you: lead their camera to 3 crates, out of the farmer's sight!", QuestAction.LeadCamera, 0,
                Cream, "#F87171", "Maya", "Undercover footage from a farrowing crate changed everything"),
            Q("scientist", 16.3f, "A scientist", "Watch the stones light up, then step on them in the same order!", QuestAction.Lights, 0,
                "#A78BFA", "#A78BFA", "Jane", "A cognition paper changed how science saw pigs"),
            Q("journalist", 2.3f, "A journalist", "Oink just as their camera ring turns gold, 3 times!", QuestAction.OinkOnCue, 0,
                "#FCD34D", "#FCD34D", "Rosie", "Hidden-camera footage exposed factory conditions"),
            Q("kind-vet", 1.4f, "A caring vet", "Walk close and stay near them for 4 seconds!", QuestAction.Approach, 4,
                Cream, "#34D399", "Hazel", "A vet's refusal to dock tails sparked an industry debate"),
            Q("chef", 5.4f, "A plant-based chef", "Bring the chef what the card shows, one by one and in order!", QuestAction.Recipe, 0,
                "#86EFAC", "#86EFAC", "Dolly", "A chef's plant-based menu changed 10,000 meals"),
            Q("filmmaker", 8f, "A documentary filmmaker", "Push 3 bales off the getaway truck while she films!", QuestAction.Getaway, 0,
                Cream, "#C084FC", "Ruby", "A documentary seen by 50 million revealed pigs feel grief"),
            Q("tech-founder", 9.2f, "A tech founder", "Touch the robot to start, then run past the 4 flags before it does!", QuestAction.Race, 0,
                "#67E8F9", "#67E8F9", "Tina", "Lab-grown meat startup launched after witnessing survival"),
            Q("whistleblower", 3.2f, "A whistleblower", "Pick up the 3 papers they dropped and bring them back!", QuestAction.Fetch, 0,
                Cream, "#FB923C", "Clara", "A whistleblower's testimony led to the first criminal farm case"),
            Q("schoolteacher", 7.2f, "A school teacher", "Watch the apple, then stand at the bucket it is under!", QuestAction.Buckets, 0,
                Cream, "#60A5FA", "Lola", "A generation grew up learning pigs score higher than dogs in IQ tests"),
            Q("lawyer", 10, "A lawyer", "Follow your nose to 3 hidden files: blue is cold, red is hot!", QuestAction.Sniff, 0,
                "#C4B5FD", "#C4B5FD", "Sara", "Animal personhood lawsuit filed and won"),
            Q("ballot-organizer", 10.8f, "A ballot organizer", "Walk up to people on the street. Everyone you meet votes for the pigs!", QuestAction.Votes, 0,
                Cream, "#FBBF24", "Pearl", "The ballot measure passed - gestation crates banned statewide"),
            Q("sanctuary-founder", 14.7f, "A sanctuary founder", "A piglet is lost: find her and lead her to them, over the log!", QuestAction.Guide, 0,
                "#86EFAC", "#86EFAC", "Grace", "A sanctuary opened after one pig's story moved a nation"),
            Q("env-lawyer", 15.5f, "An env. lawyer", "Wade to the murky water from the farm and stay in it, 3 times!", QuestAction.Samples, 0,
                Cream, "#4ADE80", "Asha", "An environmental lawsuit shut down the state's largest hog farm"),
            Q("author", 17.7f, "A children's author", "Walk along the dotted line, all the way round!", QuestAction.Drawing, 0,
                "#FCA5A5", "#FCA5A5", "Zoe", "Millions of children grew up knowing pigs have feelings"),
            Q("corp-ethics", 11.6f, "A corporate exec", "Stay in the circle beside them and show them 3 shops!", QuestAction.WalkAlong, 0,
                Cream, "#94A3B8", "Eva", "A retailer pledge to go crate-free shifted 10 million purchases", 1),
            Q("politician", 12.3f, "A politician", "Stand at each hunters' poster until it comes off!", QuestAction.Posters, 0,
                "#60A5FA", "#60A5FA", "Amy", "A national welfare law passed - first of its kind"),
            Q("butcher-redemption", 13, "The butcher (hesitating)", "Creep closer while his eyes are shut. Let go when they open, and no Oink!", QuestAction.Creep, 0,
                "#EF4444", "#EF4444", "Kate", "A butcher who'd seen thousands - this one had a story", 2),
            Q("news-crew", 18.8f, "A global news crew", "Simply be alive - survival IS the story!", QuestAction.Alive, 0,
                "#FCD34D", "#FCD34D", "Lucy", "An international treaty signed as the world watched"),
        };
    }
}
