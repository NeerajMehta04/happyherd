using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>The markings painted over a freed pig's coat.</summary>
    public enum CoatPattern
    {
        /// <summary>One colour all over.</summary>
        Plain,
        /// <summary>Round spots here and there (Gloucestershire Old Spots).</summary>
        Spots,
        /// <summary>A few big patches (Kunekune).</summary>
        Patches,
        /// <summary>Many small flecks (Ossabaw Island Hog).</summary>
        Speckled,
        /// <summary>A band over the shoulders and front legs (British Saddleback, Hampshire).</summary>
        Band,
        /// <summary>White feet, snout and tail tip (Berkshire).</summary>
        Points,
        /// <summary>A face of the other colour (Hereford, Poland China).</summary>
        Face,
    }

    /// <summary>
    /// Each of the 20 pigs is a real breed, so she looks like herself in her crate, on the field and in the
    /// Sanctuary, and the journal can say a line about her kind. Never the sow's pink.
    /// </summary>
    public static class Breeds
    {
        const string Black = "#3A3A42", White = "#F6F1E7";

        /// <summary>By quest id: breed, a line about it, coat, pattern, marking colour and size.</summary>
        public static readonly IReadOnlyDictionary<string, (string breed, string note, string coat, CoatPattern pattern, string marks, float size)> Defaults =
            new Dictionary<string, (string, string, string, CoatPattern, string, float)>
            {
                ["child-bond"] = ("Red Wattle", "Red Wattles have a little tassel of skin, a wattle, on each side of the neck.", "#B5553F", CoatPattern.Plain, White, 1f),
                ["photographer"] = ("Berkshire", "One of the oldest English breeds: black, with white feet, snout and tail tip.", Black, CoatPattern.Points, White, 1f),
                ["investigator"] = ("Gloucestershire Old Spots", "Once called the orchard pig: they grazed under apple trees and ate the windfalls.", "#F3E9DC", CoatPattern.Spots, Black, 1f),
                ["scientist"] = ("Vietnamese Pot-bellied", "Small and round, with a dipped back and a big belly.", "#6E7280", CoatPattern.Plain, White, 0.9f),
                ["journalist"] = ("British Saddleback", "Black with a white band over the shoulders and front legs. A rare breed.", Black, CoatPattern.Band, White, 1f),
                ["kind-vet"] = ("Tamworth", "The ginger pig: one of the oldest breeds, and good at finding food in woods.", "#D9823F", CoatPattern.Plain, White, 1f),
                ["chef"] = ("Mangalica", "Grows a thick curly coat, like a sheep's.", "#E9D3A0", CoatPattern.Plain, White, 1f),
                ["filmmaker"] = ("Hereford", "Red with a white face, like Hereford cattle.", "#A8492F", CoatPattern.Face, White, 1f),
                ["tech-founder"] = ("Göttingen Minipig", "A small breed, about the size of a big dog.", "#F2C9A8", CoatPattern.Plain, White, 0.85f),
                ["whistleblower"] = ("Duroc", "Deep red, with ears that tip forward. Known for being calm and gentle.", "#8E3B26", CoatPattern.Plain, White, 1f),
                ["schoolteacher"] = ("Kunekune", "From New Zealand: its name means fat and round. Loves to graze grass.", "#EFDDBE", CoatPattern.Patches, Black, 0.9f),
                ["lawyer"] = ("Ossabaw Island Hog", "Lived wild on an island off Georgia, in America, for hundreds of years.", "#4B4541", CoatPattern.Speckled, "#B8A385", 1f),
                ["ballot-organizer"] = ("Large White", "A big white pig with ears that stand up.", "#F7F3EC", CoatPattern.Plain, White, 1f),
                ["sanctuary-founder"] = ("British Landrace", "White and long, with ears that flop over its eyes.", "#F0E8DC", CoatPattern.Plain, White, 1f),
                ["env-lawyer"] = ("Meishan", "From China, with deep wrinkles and huge floppy ears.", "#5A5A62", CoatPattern.Plain, White, 1f),
                ["author"] = ("Hampshire", "Black with a white belt round its shoulders and front legs.", Black, CoatPattern.Band, White, 1f),
                ["corp-ethics"] = ("Poland China", "Black with white markings on the face, feet and tail.", Black, CoatPattern.Face, White, 1f),
                ["politician"] = ("Guinea Hog", "A small black pig once kept on farms in the American South.", "#2F2F35", CoatPattern.Plain, White, 0.85f),
                ["butcher-redemption"] = ("Large Black", "Britain's only all-black pig, with long ears over its eyes. A rare breed.", Black, CoatPattern.Plain, White, 1f),
                ["news-crew"] = ("Chester White", "A white breed from Chester County, Pennsylvania.", "#F5F0E6", CoatPattern.Plain, White, 1f),
            };

        /// <summary>Gives a quest its default breed, if it has none yet (a quest book saved before breeds).</summary>
        public static void Apply(Quest quest, bool overwrite = false)
        {
            if (!overwrite && !string.IsNullOrEmpty(quest.breed)) return;
            if (!Defaults.TryGetValue(quest.id, out var b)) return;
            quest.breed = b.breed;
            quest.breedNote = b.note;
            quest.coat = Painter.Hex(b.coat);
            quest.pattern = b.pattern;
            quest.marks = Painter.Hex(b.marks);
            quest.size = b.size;
        }
    }

    /// <summary>
    /// Finds each freed pig's breed by name, for the views that only know her name (the field, the Sanctuary).
    /// The game hands it the quest book; without one, a pig gets a plain cream coat.
    /// </summary>
    public static class PigCoats
    {
        static readonly Dictionary<string, Quest> byName = new Dictionary<string, Quest>();
        static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        static readonly Quest Unknown = new Quest { coat = Painter.Hex("#FFF2D8"), marks = Color.white, size = 1f };

        public static void Use(QuestBook book)
        {
            byName.Clear();
            pictures.Clear();
            if (book == null) return;
            foreach (var quest in book.quests)
                if (!string.IsNullOrEmpty(quest.pigName)) byName[quest.pigName] = quest;
        }

        /// <summary>The quest that frees the pig called <paramref name="name"/> (her coat, pattern and breed).</summary>
        public static Quest Of(string name) => name != null && byName.TryGetValue(name, out var quest) ? quest : Unknown;

        /// <summary>Her drawn standing picture in her breed's coat (cached), or null when the sow's picture is missing.</summary>
        public static Sprite Standing(string name, float height, float feet)
        {
            var quest = Of(name);
            height *= quest.size > 0f ? quest.size : 1f;
            string key = name + "@" + height + "/" + feet;
            if (pictures.TryGetValue(key, out var sprite)) return sprite;
            var texture = CharacterArt.Recoat(Resources.Load<Texture2D>("Characters/sow-calm"), quest, PigLayout.Standing, name);
            sprite = texture == null ? null : CharacterArt.Sized(texture, height, feet);
            pictures[key] = sprite;
            return sprite;
        }
    }

    /// <summary>
    /// Where the parts of a drawn pig picture are, from its top-left corner as fractions (y down; distances are
    /// fractions of the picture's height), so a pattern lands on her face, shoulders or feet.
    /// </summary>
    public struct PigLayout
    {
        public Vector2 face; public float faceRadius;
        public Vector2 snout; public float snoutRadius;
        /// <summary>Below this line are her feet.</summary>
        public float feet;
        /// <summary>The band over the shoulders and front legs.</summary>
        public Rect band;
        public Vector2 tail; public float tailRadius;

        /// <summary><c>sow-calm</c>: facing us, a big head over a small body, the tail on the right.</summary>
        public static readonly PigLayout Standing = new PigLayout
        {
            face = new Vector2(0.43f, 0.40f), faceRadius = 0.27f,
            snout = new Vector2(0.38f, 0.47f), snoutRadius = 0.1f,
            feet = 0.88f,
            band = new Rect(0.28f, 0.66f, 0.36f, 0.34f),
            tail = new Vector2(0.83f, 0.64f), tailRadius = 0.05f,
        };

        /// <summary><c>shed-crate-sow</c>: lying on her side in the crate, head on the left.</summary>
        public static readonly PigLayout Lying = new PigLayout
        {
            face = new Vector2(0.31f, 0.50f), faceRadius = 0.25f,
            snout = new Vector2(0.30f, 0.60f), snoutRadius = 0.09f,
            feet = 0.86f,
            band = new Rect(0.40f, 0.15f, 0.12f, 0.75f),
            tail = new Vector2(0.80f, 0.33f), tailRadius = 0.05f,
        };
    }
}
