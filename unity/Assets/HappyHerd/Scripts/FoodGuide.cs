using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>How often a pig should get something.</summary>
    public enum FoodKind { EveryDay, ALittle, Never }

    /// <summary>One line of the page "What pigs eat".</summary>
    [Serializable]
    public class FoodRow
    {
        public string title;
        public FoodKind kind;
        [Tooltip("How often, in two words.")]
        public string when;
        [Tooltip("For a child: about 60 letters.")]
        public string text;
        [Tooltip("For grown-ups: the details.")]
        [TextArea] public string details;
        [Tooltip("How much pigs like it, 1 to 5; 0 is not shown.")]
        public int liked;
        public List<string> pictures = new List<string>();
    }

    /// <summary>Something that can go into a bowl at dinner time.</summary>
    [Serializable]
    public class DinnerFood
    {
        public string name, picture;
        [Tooltip("Which row of the page it belongs to, from 0.")]
        public int row;
        [Tooltip("What the founder says when it is picked.")]
        public string said;
    }

    /// <summary>
    /// What the Sanctuary teaches about food. Its facts come from the Open Sanctuary Project's pages on what pigs eat and
    /// what is toxic to them, and from Mattilsynet for Norway; look there before changing one.
    /// </summary>
    [CreateAssetMenu(menuName = "Happy Herd/Food Guide")]
    public class FoodGuide : ScriptableObject
    {
        public const int Pellets = 0, Hay = 1, Vegetables = 2, Fruit = 3, NotForPigs = 4;
        /// <summary>The rows of the page "Healthy feet".</summary>
        public const int Calm = 0, Clean = 1, Trim = 2, Smooth = 3, Medicine = 4;

        public List<FoodRow> rows = new List<FoodRow>();
        public List<DinnerFood> foods = new List<DinnerFood>();
        [Tooltip("Treats in one bowl.")]
        public int mostTreats = 1;
        [TextArea] public string sources;
        [Tooltip("The page \"Healthy feet\".")]
        public List<FoodRow> feet = new List<FoodRow>();
        [TextArea] public string feetSources;

        static FoodGuide loaded;
        public static FoodGuide Load()
        {
            if (loaded == null) loaded = Resources.Load<FoodGuide>("FoodGuide");
            if (loaded == null) loaded = CreateInstance<FoodGuide>();
            return loaded;
        }

        void Reset() => ApplyDefaults();
        void OnEnable() { if (rows.Count == 0) ApplyDefaults(); else if (feet.Count == 0) ApplyFeet(); }

        [ContextMenu("Apply the default foods")]
        public void ApplyDefaults()
        {
            rows.Clear();
            foods.Clear();
            mostTreats = 1;
            void Row(string title, FoodKind kind, string when, int liked, string text, string details, params string[] pictures) =>
                rows.Add(new FoodRow { title = title, kind = kind, when = when, liked = liked, text = text, details = details, pictures = new List<string>(pictures) });
            Row("Pig pellets", FoodKind.EveryDay, "Every day", 3, "One measured scoop. Food for farm pigs makes them grow too fast.",
                "A maintenance or mini pig food with 12 to 14% protein and lots of fiber, measured. Farm feed is made to fatten pigs quickly.", "Food/pellets");
            Row("Grass and hay", FoodKind.EveryDay, "All day", 2, "Something to chew all day. It keeps her busy and full.",
                "Grass hay such as timothy, not alfalfa, which has more calories, protein and calcium. Take away hay that is wet or dirty.", "Places/farm-hay");
            Row("Vegetables", FoodKind.EveryDay, "Every day", 4, "Leafy greens, cucumber and pumpkin. Lots of crunch!",
                "High in fiber and low in calories. Sweet potatoes and other starchy ones only now and then. Tinned ones often have too much salt.", "Food/lettuce", "Food/pumpkin");
            Row("Fruit", FoodKind.ALittle, "A little", 5, "So sweet! A small treat, and good for hiding medicine.",
                "Apple, berries, melon or banana in small pieces, as fruit has a lot of sugar. Handy for medicine and as a thank-you at a hoof trim.", "Food/apple", "Food/berries");
            Row("Not for pigs", FoodKind.Never, "Never", 0, "Bread, chocolate, green potatoes and leftovers.",
                "Salty, sweet and greasy food makes pigs ill, and leftovers can carry disease. In Norway it is forbidden to feed food scraps to pigs.", "Food/bread", "Food/chocolate");
            void Food(string name, string picture, int row, string said) => foods.Add(new DinnerFood { name = name, picture = picture, row = row, said = said });
            Food("Pellets", "Food/pellets", Pellets, "Pellets made for pigs. One scoop is enough!");
            Food("Hay", "Places/farm-hay", Hay, "Hay to chew all day. It keeps her busy and full.");
            Food("Lettuce", "Food/lettuce", Vegetables, "Crunchy greens! They fill her up with very little sugar.");
            Food("Pumpkin", "Food/pumpkin", Vegetables, "Pumpkin! It fills her up, and she loves it.");
            Food("Carrot", "Food/carrot", Vegetables, "A carrot is a good crunch. It is a little sweet, so just one.");
            Food("Apple", "Food/apple", Fruit, "One sweet treat. That is just right!");
            Food("Berries", "Food/berries", Fruit, "A few berries for a treat. Pigs love them!");
            Food("Bread", "Food/bread", NotForPigs, "No bread, dear. It is salty and makes her much too heavy.");
            Food("Green potato", "Food/green-potato", NotForPigs, "Oh no, not that! Green potatoes can poison a pig.");
            Food("Chocolate", "Food/chocolate", NotForPigs, "No chocolate! It can make a pig very ill.");
            sources = "From the Open Sanctuary Project and Mattilsynet. For your own pig, ask a vet.";
            ApplyFeet();
        }

        /// <summary>From the Open Sanctuary Project's pages on hoof care, health checks and giving medicine.</summary>
        void ApplyFeet()
        {
            feet.Clear();
            void Row(string title, FoodKind kind, string when, string text, string details, string picture) =>
                feet.Add(new FoodRow { title = title, kind = kind, when = when, text = text, details = details, pictures = new List<string> { picture } });
            Row("A calm pig", FoodKind.EveryDay, "Always", "A belly rub keeps her calm. Nobody has to hold her down.",
                "Many sanctuaries trim during a belly rub: one rubs while the other trims, a little each time. Stop when she has had enough.", "Characters/pig-rolling");
            Row("Clean first", FoodKind.EveryDay, "Step 1", "Under the mud you may find a stone, or a crack.",
                "Look for heat, swelling, cracks and sores where the hoof begins. With a limp, a swelling or a deep crack, call the vet right away.", "Icons/vet-brush");
            Row("Only the tip", FoodKind.EveryDay, "Step 2", "Hooves grow like nails. Cut a little at a time.",
                "Inside is living tissue that must not be cut. Learn it from a vet or a farrier first. Hooves left too long make a pig lame.", "Icons/vet-trimmer");
            Row("Smooth it", FoodKind.EveryDay, "Step 3", "Then she stands well, and no edge can catch.",
                "A file or rasp shapes the hoof so that her weight is even. How often depends on the pig and on the ground she walks on.", "Icons/vet-file");
            Row("Medicine", FoodKind.ALittle, "Vet only", "Hidden in an apple. Every day, until the vet says stop.",
                "The vet decides which one and how much. Finish the whole course and skip no dose, even when she seems well again.", "Food/apple-medicine");
            feetSources = "From the Open Sanctuary Project. For your own pig, ask a vet.";
        }

        List<DinnerFood> Of(int row) => foods.FindAll(f => f.row == row);

        /// <summary>The six plates of a dinner: each time other vegetables, another treat and something else that is not for pigs.</summary>
        public List<DinnerFood> Plates(int dinner)
        {
            var plates = new List<DinnerFood>();
            void Add(int row, int which)
            {
                var all = Of(row);
                if (all.Count > 0 && !plates.Contains(all[which % all.Count])) plates.Add(all[which % all.Count]);
            }
            Add(Pellets, 0);
            Add(Hay, 0);
            Add(Vegetables, dinner);
            Add(Fruit, dinner);
            Add(NotForPigs, dinner);
            if (dinner % 2 == 0) Add(Fruit, dinner + 1); else Add(Vegetables, dinner + 1);
            // Never in the same order, so that one has to look.
            var mixed = new List<DinnerFood>();
            for (int i = 0, at = dinner * 2; plates.Count > 0; i++)
            {
                at = (at + 1 + i * 3) % plates.Count;
                mixed.Add(plates[at]);
                plates.RemoveAt(at);
            }
            return mixed;
        }
    }
}
