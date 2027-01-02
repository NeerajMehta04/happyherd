using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    /// <summary>Looking after the pigs at the Sanctuary, and what it teaches about food.</summary>
    public class CareTests
    {
        QuestBook quests;
        SanctuaryBook book;
        FoodGuide guide;

        [SetUp]
        public void SetUp()
        {
            quests = ScriptableObject.CreateInstance<QuestBook>();
            book = ScriptableObject.CreateInstance<SanctuaryBook>();
            book.ApplyDefaults();
            guide = ScriptableObject.CreateInstance<FoodGuide>();
            guide.ApplyDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(quests);
            Object.DestroyImmediate(book);
            Object.DestroyImmediate(guide);
        }

        Sanctuary With(int freed, float chance = 0.5f) => new Sanctuary(book, quests.quests.Take(freed).Select(q => (q.pigName, q.size)).ToList(), null, quests.quests.Count, () => chance, guide);

        static void Run(Sanctuary land, float seconds, Vector2 push = default)
        {
            for (float t = 0f; t < seconds; t += 0.05f) land.Step(0.05f, push);
        }

        static void CarerAt(Sanctuary land, Vector2 spot)
        {
            land.Be(Role.Carer);
            land.GoTo(new Sanctuary.Place { name = "?", spot = spot });
            land.Step(0.02f, Vector2.zero);
        }

        Sanctuary AtDinner(string pig = "Zoe")
        {
            var land = With(20);
            CarerAt(land, land.Friends.Find(f => f.name == pig).at + new Vector2(80f, 10f));
            Assert.AreEqual(Deed.Feed, land.Offer);
            land.Act();
            Assert.IsTrue(land.Choosing);
            Assert.AreEqual(pig, land.Meal.diner.name);
            return land;
        }

        DinnerFood Food(int row) => guide.foods.First(f => f.row == row);

        [Test]
        public void EveryFoodHasAPictureAndShortWords()
        {
            Assert.AreEqual(5, guide.rows.Count);
            foreach (var row in guide.rows)
            {
                Assert.LessOrEqual(row.text.Length, 72, row.title);
                Assert.LessOrEqual(row.details.Length, 175, row.title);
                foreach (string picture in row.pictures) Assert.IsNotNull(Resources.Load<Texture2D>(picture), picture);
            }
            foreach (var food in guide.foods)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>(food.picture), food.picture);
                Assert.LessOrEqual(food.said.Length, 72, food.name);
            }
            foreach (string name in new[] { "Food/dinner", "Places/dinner-bowl", "Places/dinner-bowl-front", "Characters/carer-stand", "Characters/carer-walk-1", "Characters/carer-walk-2", "Characters/carer-kneel" }) Assert.IsNotNull(Resources.Load<Texture2D>(name), name);
        }

        [Test]
        public void EveryDinnerCanBeMadeAndHasSomethingThatIsNotForPigs()
        {
            var seen = new HashSet<string>();
            for (int dinner = 0; dinner < 12; dinner++)
            {
                var plates = guide.Plates(dinner);
                Assert.AreEqual(6, plates.Count);
                Assert.AreEqual(6, plates.Distinct().Count());
                for (int row = 0; row < guide.rows.Count; row++) Assert.IsTrue(plates.Exists(f => f.row == row), $"dinner {dinner} has row {row}");
                seen.UnionWith(plates.Select(p => p.name));
            }
            Assert.AreEqual(guide.foods.Count, seen.Count, "everything comes up sooner or later");
        }

        [Test]
        public void TheStickLeadsWhoeverThePlayerIs()
        {
            var land = With(6);
            Vector2 her = land.Her, care = land.Care.at;
            Run(land, 0.5f, Vector2.right);
            Assert.Greater(land.Her.x, her.x + 40f);
            land.Be(Role.Carer);
            Assert.AreEqual(land.Care.at, land.You);
            care = land.Care.at;
            her = land.Her;
            Run(land, 0.5f, Vector2.right);
            Assert.Greater(land.Care.at.x, care.x + 40f);
            Assert.Less((land.Her - her).magnitude, 20f, "she comes to a gentle stop and does not follow the stick now");
            land.Be(Role.Pig);
            Assert.AreEqual(land.Her, land.You);
        }

        [Test]
        public void SheGetsWhatSheNeedsAndThePageFillsUp()
        {
            var land = AtDinner();
            var learned = new List<int>();
            land.LearnedRow += learned.Add;
            Sanctuary.Friend fed = null;
            land.Fed += f => fed = f;
            Assert.AreEqual(Taken.In, land.Offers(Food(FoodGuide.Pellets)));
            Assert.AreEqual(Taken.Already, land.Offers(Food(FoodGuide.Pellets)));
            land.Act();
            Assert.IsTrue(land.Choosing, "not without hay and vegetables");
            Assert.AreEqual(Taken.In, land.Offers(Food(FoodGuide.Hay)));
            Assert.AreEqual(Taken.In, land.Offers(Food(FoodGuide.Vegetables)));
            Assert.IsTrue(land.Ready);
            land.Act();
            Assert.IsFalse(land.Choosing);
            var diner = land.Meal.diner;
            Run(land, Sanctuary.EatSeconds + 0.2f);
            Assert.AreEqual(diner, fed);
            Assert.Greater(diner.fed, 0f);
            CollectionAssert.AreEqual(new[] { FoodGuide.Pellets, FoodGuide.Hay, FoodGuide.Vegetables }, learned);
            Run(land, 2f);
            Assert.IsNull(land.Meal);
            Assert.AreEqual(Deed.Rub, land.Offer, "she is full now");
        }

        [Test]
        public void OneTreatIsEnoughAndBreadNeverGetsIn()
        {
            var land = AtDinner();
            var fruit = guide.foods.Where(f => f.row == FoodGuide.Fruit).ToList();
            Assert.AreEqual(Taken.In, land.Offers(fruit[0]));
            Assert.AreEqual(Taken.Enough, land.Offers(fruit[1]));
            foreach (var food in guide.foods.Where(f => f.row == FoodGuide.NotForPigs)) Assert.AreEqual(Taken.NotForPigs, land.Offers(food));
            Assert.AreEqual(1, land.Meal.full.Count);
            Assert.IsTrue(land.Learned.Contains(FoodGuide.NotForPigs), "one learns from what is not for her too");
        }

        [Test]
        public void ThePlatesCanBeClearedAwayAndDinnerCanWait()
        {
            var land = AtDinner();
            land.LayDown();
            Assert.IsNull(land.Meal);
            land.Step(0.02f, Vector2.zero);
            Assert.AreEqual(Deed.Feed, land.Offer);
            land.Act();
            land.Be(Role.Pig);
            Assert.IsNull(land.Meal, "nobody is left standing at the bowl");
        }

        [Test]
        public void TheBowlStandsWhereItCanBeSeen()
        {
            var land = With(20);
            Assert.IsFalse(land.Hidden(land.Care.at), "she is in sight from the start");
            var grace = land.Friends.Find(f => f.name == "Grace");
            CarerAt(land, grace.at + new Vector2(-80f, 6f));
            Assert.AreEqual(grace, land.Near);
            land.Act();
            Assert.IsFalse(land.Hidden(land.Meal.bowl), "not behind the Friendship Tree");
            Run(land, 3f);
            Assert.Greater(land.Care.at.x, grace.at.x, "she walks round to it");
            land.LayDown();
            foreach (var friend in land.Friends)
            {
                if (Sanctuary.IsWater(friend.at)) continue;
                CarerAt(land, friend.at + new Vector2(50f, 4f));
                friend.fed = land.Self.fed = 0f;
                if (land.Offer != Deed.Feed) continue;
                land.Act();
                Run(land, 2.5f);
                Assert.IsFalse(land.Hidden(land.Care.at), $"she is in sight beside {land.Meal.diner.name}");
                land.LayDown();
            }
        }

        [Test]
        public void TheSowCanBeFedAndRubbedToo()
        {
            var land = With(0);
            CarerAt(land, land.Her + new Vector2(70f, 10f));
            Assert.AreEqual(land.Self, land.Near);
            land.Act();
            foreach (int row in new[] { FoodGuide.Pellets, FoodGuide.Hay, FoodGuide.Vegetables }) land.Offers(Food(row));
            land.Act();
            Assert.AreEqual(Deed.Eat, land.Doing);
            Run(land, Sanctuary.EatSeconds + 2f);
            Assert.AreEqual(Deed.Rub, land.Offer);
            land.Act();
            Assert.AreEqual(Deed.Roll, land.Doing);
        }

        [Test]
        public void ABellyRubAndACallWork()
        {
            var land = With(20);
            var zoe = land.Friends.Find(f => f.name == "Zoe");
            zoe.fed = 100f;
            CarerAt(land, zoe.at + new Vector2(70f, 0f));
            Assert.AreEqual(Deed.Rub, land.Offer);
            land.Act();
            Assert.Greater(zoe.rubbed, 0f);
            Run(land, 1f);
            Assert.IsTrue(land.Care.Kneels, "she kneels down");
            Assert.Greater(Mathf.Abs(land.Care.at.x - zoe.at.x), 55f, "beside her, not on her");
            Assert.AreEqual(Mathf.Sign(zoe.at.x - land.Care.at.x), land.Care.side, "looking at her");
            Run(land, Sanctuary.RubSeconds - 0.7f);
            Assert.IsFalse(land.Care.Kneels);
            Assert.LessOrEqual(zoe.rubbed, 0f);

            // Those who swim come out to her, as she stays dry.
            CarerAt(land, land.Friends.Find(f => f.name == "Kate").at);
            Assert.IsFalse(Sanctuary.IsWater(land.Care.at));
            Assert.AreEqual(Deed.Call, land.Offer);
            land.Act();
            Run(land, 6f);
            Assert.IsNotNull(land.Near, "someone came");
            Assert.AreEqual(Deed.Feed, land.Offer);
        }

        [Test]
        public void TheCarerStaysOutOfTheWaterAndCrossesTheBridge()
        {
            var land = With(20);
            CarerAt(land, new Vector2(1090f, 2170f));
            Run(land, 4f, Vector2.left);
            Assert.Less(land.Care.at.x, 830f, "over the bridge");
            foreach (var way in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right, new Vector2(-1f, -1f) })
                for (int i = 0; i < 120; i++)
                {
                    land.Step(0.05f, way);
                    Assert.IsFalse(Sanctuary.IsWater(land.Care.at), $"wet boots at {land.Care.at}");
                }
        }

        [Test]
        public void TheOthersGoOnByThemselves()
        {
            // The founder feeds someone while the player is the pig, and says nothing about it.
            var dice = new System.Random(5);
            var land = new Sanctuary(book, quests.quests.Select(q => (q.pigName, q.size)).ToList(), null, quests.quests.Count, () => (float)dice.NextDouble(), guide);
            int lines = 0, bowls = 0, rubs = 0;
            // Only that someone waits for the vet is told, once.
            land.Said += line => { if (!line.Contains(" vet ")) lines++; };
            Vector2 start = land.Care.at;
            float far = 0f;
            bool bowl = false;
            for (float t = 0f; t < 240f; t += 0.05f)
            {
                land.Step(0.05f, Vector2.zero);
                far = Mathf.Max(far, (land.Care.at - start).magnitude);
                if (land.Meal != null && !bowl) bowls++;
                bowl = land.Meal != null;
                Assert.IsFalse(land.Choosing);
                if (land.Friends.Exists(f => f.rubbed > 3.5f)) rubs++;
                Assert.IsFalse(Sanctuary.IsWater(land.Care.at));
            }
            Assert.Greater(far, 100f);
            Assert.Greater(bowls, 1);
            Assert.Greater(rubs, 0);
            Assert.AreEqual(0, lines);

            // And the sow walks about while the player is the carer.
            land.Be(Role.Carer);
            lines = 0;
            var her = land.Her;
            far = 0f;
            for (float t = 0f; t < 120f; t += 0.05f) { land.Step(0.05f, Vector2.zero); far = Mathf.Max(far, (land.Her - her).magnitude); }
            Assert.Greater(far, 150f);
            Assert.AreEqual(0, lines);
        }
    }
}
