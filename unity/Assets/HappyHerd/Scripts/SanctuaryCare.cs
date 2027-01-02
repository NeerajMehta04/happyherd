using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Who the player is at the Sanctuary. The others go on by themselves.</summary>
    public enum Role { Pig, Carer, Vet }

    /// <summary>What became of something that was offered for the bowl.</summary>
    public enum Taken { In, Already, Enough, NotForPigs }

    /// <summary>
    /// The Sanctuary's other side: looking after the pigs. The founder is the carer. She walks about, calls, gives belly
    /// rubs and fills a bowl for whoever is hungry; whoever fills it learns what pigs eat. Nothing can go wrong: what is
    /// not for pigs never gets into the bowl, and nobody goes hungry if no one comes.
    /// </summary>
    public partial class Sanctuary
    {
        public class Keeper
        {
            public Vector2 at;
            public float side = 1f, step;
            public bool moving;
            /// <summary>Seconds she still spends on a belly rub or a call.</summary>
            public float busy;
            /// <summary>Where she kneels to rub a belly, while she does.</summary>
            public Vector2? kneel;
            public float kneelSide;
            public bool Kneels => kneel != null && busy > 0f && !moving;
            internal Vector2? goal;
            internal Vector2 pace;
            internal float goalFor, wait = 6f;
            internal Friend to;
            internal int chores;
        }

        public class Dinner
        {
            public Friend diner;
            public Vector2 bowl;
            public List<DinnerFood> plates = new List<DinnerFood>();
            /// <summary>What is in the bowl, and for how long already.</summary>
            public readonly List<(DinnerFood food, float since)> full = new List<(DinnerFood, float)>();
            public bool served;
            /// <summary>Seconds she still eats; below 0 the empty bowl stands there a little longer.</summary>
            public float left = EatSeconds;
            /// <summary>The founder brought it by herself.</summary>
            public bool alone;
            internal Vector2 stand;
            internal bool news;
            public bool Has(DinnerFood food) => full.Exists(f => f.food == food);
            public bool HasRow(int row) => full.Exists(f => f.food.row == row);
        }

        public const float EatSeconds = 3.4f, RubSeconds = 3.6f;
        const float EmptySeconds = 1.6f, InReach = 128f;

        FoodGuide foods;
        int dinners;
        float aloneFor;
        bool aloneThere;

        public Role Role { get; private set; }
        public Keeper Care { get; } = new Keeper();
        /// <summary>The sow as one of those the carer looks after.</summary>
        public Friend Self { get; } = new Friend { name = "", home = new Home { pig = "", spot = new Vector2(-9999f, -9999f) } };
        /// <summary>The bowl that stands on the grass; null for none.</summary>
        public Dinner Meal { get; private set; }
        /// <summary>The plates are out and the bowl is being filled.</summary>
        public bool Choosing => Meal != null && !Meal.served;
        /// <summary>Who the player leads, and so what the picture follows.</summary>
        public Vector2 You => Role == Role.Pig ? Her : Led.at;
        /// <summary>The rows of the food page that have been found out.</summary>
        public HashSet<int> Learned { get; } = new HashSet<int>();

        /// <summary>A row of the food page has been found out.</summary>
        public event Action<int> LearnedRow;
        /// <summary>She has eaten up what the player gave her.</summary>
        public event Action<Friend> Fed;
        /// <summary>Something fell into the bowl, or was not taken.</summary>
        public event Action<DinnerFood, Taken> Offered;

        // What the sow does by herself is nobody's business: no lines and no words over her.
        void Tell(string line) { if (Role == Role.Pig) Said?.Invoke(line); }
        void Pop(string word, PopKind kind, Vector2? where) { if (Role == Role.Pig) Popped?.Invoke(word, kind, where); }

        /// <summary>Into someone else's shoes, or back into her own trotters.</summary>
        public void Be(Role role)
        {
            if (role == Role) return;
            LayDown();
            Role = role;
            goal = null;
            zone = Deed.None;
            used = false;
            Snack = null;
            Care.goal = null;
            Care.to = null;
            Care.wait = 5f;
            Doctor.goal = null;
            Doctor.wait = 4f;
            aloneFor = 2f;
            aloneThere = true;
            Near = null;
            Offer = role == Role.Pig ? Deed.Oink : Deed.Call;
            Said?.Invoke(role == Role.Pig ? "You are the pig again. Sniff, roll and explore!" : role == Role.Carer ? "Now you are me! Look for a pig with a bowl over her head."
                : Patient == null ? "Now you are the vet! Who would like a check-up?" : Patient.sore ? $"Now you are the vet! {Patient.name} has a sore foot. Go and see her." : $"Now you are the vet! {Patient.name} needs her hooves trimmed.");
            if (role != Role.Vet || Patient == null) return;
            toldOfPatient = true;
            Look?.Invoke(Patient.at - new Vector2(0f, 40f), 2.4f, 1.05f);
        }

        /// <summary>Too near the water for her boots; the bridge is dry.</summary>
        static bool Wet(Vector2 p, float pad) => BridgeLift(p) <= 0f && IsWater(p, pad);

        /// <summary>The nearest dry ground.</summary>
        static Vector2 Dry(Vector2 p)
        {
            for (float far = 0f; far < 420f; far += 18f)
                for (int i = 0; i < 12; i++)
                {
                    var there = p + new Vector2(Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f)) * far;
                    if (!Wet(there, 8f) && there.x > 70f && there.y > 150f && there.x < Width - 70f && there.y < Height - 70f) return there;
                    if (far <= 0f) break;
                }
            return p;
        }

        // ---- What the carer does ----

        Deed CarerOffer()
        {
            if (Meal != null) return Meal.served ? Deed.Call : Deed.Serve;
            if (Near != null) return Near.fed <= 0f ? Deed.Feed : Deed.Rub;
            Vector2 d = Care.at - new Vector2(1400f, 1390f);
            return new Vector2(d.x, d.y * 1.3f).magnitude < 150f ? Deed.LookUp : Deed.Call;
        }

        void CarerAct()
        {
            if (Choosing) { Serve(); return; }
            if (Care.busy > 0f) return;
            Care.goal = null;
            switch (Offer)
            {
                case Deed.Feed: Lay(Near); return;
                case Deed.Rub: Rub(Near); Did?.Invoke(Deed.Rub); return;
                case Deed.LookUp:
                    Care.busy = 0.6f;
                    Did?.Invoke(Deed.LookUp);
                    Look?.Invoke(new Vector2(1400f, 1075f), 2.3f, 0.96f);
                    Said?.Invoke("Every friend who came home has her face on this tree.");
                    return;
                default: CallAll(Care); return;
            }
        }

        void CallAll(Keeper who)
        {
            who.busy = 0.8f;
            Did?.Invoke(Deed.Call);
            int i = 0, heard = 0;
            foreach (var friend in Friends)
            {
                i++;
                if ((friend.at - who.at).magnitude > book.oinkReach || Held(friend) || friend.sore) continue;
                heard++;
                friend.called = 9f;
                friend.to = Dry(Free(who.at + new Vector2(Mathf.Cos(i * 2.4f) * (86f + i * 6f), Mathf.Sin(i * 2.4f) * (62f + i * 4f))));
            }
            Said?.Invoke(heard > 0 ? "Pigs remember who is kind to them. Here they come!" : "No one is close enough to hear.");
        }

        /// <summary>A place to kneel at her side with room for both, if it is dry and in sight.</summary>
        Vector2? Beside(Vector2 pig, float way)
        {
            var place = Free(pig + new Vector2(way * KneelAway, 8f));
            return Mathf.Abs(place.x - pig.x) < KneelAway - 20f || Wet(place, 6f) || Hidden(place) ? (Vector2?)null : place;
        }

        const float KneelAway = 84f;

        void Rub(Friend friend)
        {
            Kneel(Care, friend.at, RubSeconds);
            // She lies with her belly towards the carer.
            if (friend == Self) { Side = Care.kneelSide; Doing = Deed.Roll; DoingLeft = RubSeconds; goal = null; }
            else { friend.side = Care.kneelSide; friend.rubbed = RubSeconds; }
            if (Role == Role.Carer) Said?.Invoke("A belly rub! Many pigs flop down for someone they trust.");
        }

        /// <summary>The side of her where a bowl stands dry and in sight; the nearer one when both will do.</summary>
        float BowlSide(Vector2 diner, float nearer)
        {
            bool Bad(float way)
            {
                foreach (float far in new[] { 74f, 142f })
                {
                    var p = diner + new Vector2(way * far, 0f);
                    if (Wet(p, 16f) || p.x < 90f || p.x > Width - 90f || Hidden(p)) return true;
                }
                return false;
            }
            return Bad(nearer) && !Bad(-nearer) ? -nearer : nearer;
        }

        /// <summary>Her own place at the bowl: across from the pig, or wherever else no bush hides her.</summary>
        Vector2 StandBy(Vector2 diner, float way)
        {
            foreach (var by in new[] { new Vector2(142f, -14f), new Vector2(146f, 26f), new Vector2(92f, -46f), new Vector2(60f, -58f), new Vector2(150f, 60f), new Vector2(22f, -68f), new Vector2(-40f, -62f) })
            {
                var p = diner + new Vector2(way * by.x, by.y);
                if (!Wet(p, 10f) && !Hidden(p) && !Hidden(p - new Vector2(0f, 14f))) return p;
            }
            return diner + new Vector2(way * 142f, -14f);
        }

        /// <summary>Behind a tree or a bush.</summary>
        public bool Hidden(Vector2 p)
        {
            foreach (var list in new[] { Things, Woods })
                foreach (var thing in list)
                    if ((thing.picture == SanctuaryBook.Oak || thing.picture == SanctuaryBook.AppleTree || thing.picture == SanctuaryBook.FriendshipTree || thing.picture == SanctuaryBook.Hedge)
                        && p.y < thing.y - 4f && p.y > thing.y - thing.height * 0.95f && Mathf.Abs(p.x - thing.x) < thing.height * 0.46f) return true;
            return false;
        }

        /// <summary>What must be seen through the leaves: whoever is led, or the bowl she fills.</summary>
        public Vector2 Shown => Foot != null ? Foot.patient.at : Role == Role.Carer && Meal != null && !Meal.alone ? Meal.bowl : You;

        /// <summary>The bowl is put down before her, and the plates are laid out.</summary>
        void Lay(Friend diner)
        {
            if (diner == null || Meal != null) return;
            float way = Care.at.x >= diner.at.x ? 1f : -1f;
            Vector2 bowl;
            way = BowlSide(diner.at, way);
            bowl = diner.at + new Vector2(way * 74f, 8f);
            Meal = new Dinner { diner = diner, bowl = bowl, stand = StandBy(diner.at, way), plates = foods.Plates(dinners) };
            diner.side = way;
            diner.called = 0f;
            diner.step = 0f;
            diner.apple = null;
            if (diner == Self) { Side = way; goal = null; Doing = Deed.None; }
            string who = diner == Self ? "She" : diner.name;
            Said?.Invoke($"{who} is hungry. What does a pig need every day?");
        }

        /// <summary>A plate is picked for the bowl.</summary>
        public Taken Offers(DinnerFood food)
        {
            if (!Choosing || food == null) return Taken.Already;
            var kind = foods.rows[food.row].kind;
            int treats = Meal.full.FindAll(f => foods.rows[f.food.row].kind == FoodKind.ALittle).Count;
            var taken = Meal.Has(food) ? Taken.Already : kind == FoodKind.Never ? Taken.NotForPigs : kind == FoodKind.ALittle && treats >= foods.mostTreats ? Taken.Enough : Taken.In;
            if (taken == Taken.In) Meal.full.Add((food, 0f));
            Said?.Invoke(taken == Taken.Already ? "That is already in her bowl." : taken == Taken.Enough ? "Yum! But one treat is enough. Fruit is full of sugar." : food.said);
            if (taken != Taken.Already && Learned.Add(food.row)) { Meal.news = true; LearnedRow?.Invoke(food.row); }
            Offered?.Invoke(food, taken);
            return taken;
        }

        /// <summary>Everything she needs each day is in the bowl.</summary>
        public bool Ready => Meal != null && Missing() < 0;

        int Missing()
        {
            for (int row = 0; row < foods.rows.Count; row++)
                if (foods.rows[row].kind == FoodKind.EveryDay && !Meal.HasRow(row)) return row;
            return -1;
        }

        public void Serve()
        {
            if (!Choosing) return;
            int missing = Missing();
            if (missing >= 0)
            {
                Said?.Invoke(missing == FoodGuide.Pellets ? "Not yet! She needs her own pig food every day." : missing == FoodGuide.Hay ? "Not yet! She needs something to chew all day long." : "Not yet! She needs something green and crunchy too.");
                return;
            }
            Meal.served = true;
            dinners++;
            if (Meal.diner == Self) { Doing = Deed.Eat; DoingLeft = EatSeconds; }
            Did?.Invoke(Deed.Serve);
            Said?.Invoke("Dinner is served!");
        }

        /// <summary>The bowl goes back to the kitchen, and the vet's things into the bag.</summary>
        public void LayDown()
        {
            if (Choosing) Meal = null;
            LeaveFoot();
        }

        // ---- Time ----

        bool Held(Friend friend) => friend.rubbed > 0f || Meal != null && Meal.diner == friend && Meal.left > 0f;

        void Tend(float dt, Vector2 push)
        {
            Self.at = Her;
            Self.side = Side;
            foreach (var friend in Friends) friend.fed = Mathf.Max(0f, friend.fed - dt);
            Self.fed = Mathf.Max(0f, Self.fed - dt);
            if (Meal != null)
            {
                for (int i = 0; i < Meal.full.Count; i++) Meal.full[i] = (Meal.full[i].food, Meal.full[i].since + dt);
                if (Meal.served) Eats(dt);
            }
            Visit(dt, Role == Role.Vet ? push : Vector2.zero);
            Keep(Care, Role == Role.Carer, dt, Role == Role.Carer ? push : Vector2.zero);
        }

        /// <summary>One of the two people: led by the player, at work on her knees, or going about alone.</summary>
        void Keep(Keeper care, bool led, float dt, Vector2 push)
        {
            care.moving = false;
            care.busy = Mathf.Max(0f, care.busy - dt);
            if (care == Care && Meal != null && Meal.left > 0f && (Choosing || Meal.alone))
            {
                // To her place on the other side of the bowl.
                var to = Meal.stand - care.at;
                if (to.magnitude > 6f) Go(care, to.normalized, dt);
                else { care.step = 0f; care.side = Meal.diner.at.x > care.at.x ? 1f : -1f; }
                return;
            }
            if (care.busy <= 0f) care.kneel = null;
            else
            {
                if (care.kneel is Vector2 place && (place - care.at).magnitude > 6f) { Go(care, (place - care.at).normalized, dt); return; }
                if (care.kneel != null) care.side = care.kneelSide;
                care.step = 0f;
                return;
            }
            if (!led) { if (care == Care) Chores(dt); else Stroll(dt); }
            else if (push.sqrMagnitude > 0.0001f) care.goal = null;
            if (care.goal is Vector2 goal)
            {
                push = goal - care.at;
                if (push.magnitude < 8f || (care.goalFor += dt) > 14f) { care.goal = null; push = Vector2.zero; }
                else push = push.normalized * (led ? 1f : 0.55f);
            }
            else if (!led) push = Vector2.zero;
            push = Vector2.ClampMagnitude(push, 1f);
            care.pace = Glide.Toward(care.pace, push.magnitude > 0.08f ? push : Vector2.zero, dt, book.startSeconds, book.stopSeconds);
            if (care.pace.magnitude > 0.05f) Go(care, care.pace, dt); else care.step = 0f;
        }

        void Go(Keeper who, Vector2 push, float dt)
        {
            var step = new Vector2(push.x, push.y * 0.85f) * (book.carerSpeed * dt);
            var before = who.at;
            // Dry boots: along the water, never into it.
            foreach (var way in new[] { step, new Vector2(step.x, 0f), new Vector2(0f, step.y) })
            {
                var next = Free(before + way);
                if (Wet(next, 6f) && !Wet(before, 6f)) continue;
                who.at = next;
                break;
            }
            if (Mathf.Abs(push.x) > 0.1f) who.side = Mathf.Sign(push.x);
            who.step += (who.at - before).magnitude / 30f * Mathf.PI;
            who.moving = (who.at - before).sqrMagnitude > 0.0001f;
            if (!who.moving) who.step = 0f;
        }

        void Eats(float dt)
        {
            bool eating = Meal.left > 0f;
            Meal.left -= dt;
            var diner = Meal.diner;
            if (eating && Meal.left <= 0f)
            {
                diner.fed = book.hungryAgain;
                diner.hop = 1.6f;
                if (!Meal.alone)
                {
                    Popped?.Invoke("Yum!", PopKind.Good, diner.at - new Vector2(0f, 90f));
                    Said?.Invoke(Meal.news ? "All gone! There is something new in the care book." : "All gone! Just what a pig needs.");
                    Fed?.Invoke(diner);
                }
            }
            if (Meal.left <= -EmptySeconds) Meal = null;
        }

        /// <summary>While the player is the pig, the founder goes about her day: a bowl for one, a belly rub for the next.</summary>
        void Chores(float dt)
        {
            var care = Care;
            if (care.to != null && care.goal == null)
            {
                var friend = care.to;
                care.to = null;
                care.wait = 5f + random() * 6f;
                if ((friend.at - care.at).magnitude > 150f || Held(friend) || Meal != null) return;
                if (care.chores++ % 2 == 1) { Rub(friend); return; }
                Lay(friend, alone: true);
                return;
            }
            if (care.goal != null || (care.wait -= dt) > 0f) return;
            care.wait = 2f;
            if (Friends.Count == 0) return;
            var next = Friends[Mathf.Min(Friends.Count - 1, (int)(random() * Friends.Count))];
            if (next.home.life == HomeLife.Swim || next.home.life == HomeLife.Mud || next.moving || next == Patient || (next.at - care.at).magnitude > 900f) return;
            var beside = Free(next.at + new Vector2(next.at.x > care.at.x ? -70f : 70f, 4f));
            for (float t = 0f; t <= 1f; t += 0.04f) if (Wet(Vector2.Lerp(care.at, beside, t), 12f)) return;
            care.to = next;
            care.goal = beside;
            care.goalFor = 0f;
        }

        void Lay(Friend diner, bool alone)
        {
            int before = dinners;
            float way = BowlSide(diner.at, Care.at.x >= diner.at.x ? 1f : -1f);
            Meal = new Dinner { diner = diner, alone = alone, served = true, bowl = diner.at + new Vector2(way * 74f, 8f), stand = StandBy(diner.at, way) };
            foreach (var food in foods.Plates(before + Care.chores)) if (foods.rows[food.row].kind == FoodKind.EveryDay && !Meal.HasRow(food.row)) Meal.full.Add((food, 0f));
            diner.side = way;
            diner.called = 0f;
            diner.step = 0f;
        }

        /// <summary>While the player is the carer, the sow lives as her friends do: she visits them, rolls, naps and nibbles.</summary>
        void Alone(float dt)
        {
            if (Doing != Deed.None) return;
            if (Near == Self || Meal != null && Meal.diner == Self) { goal = null; aloneFor = Mathf.Max(aloneFor, 1.5f); return; }
            if (goal != null || (aloneFor -= dt) > 0f) return;
            aloneFor = 3f + random() * 5f;
            if (!aloneThere)
            {
                aloneThere = true;
                if (IsMud(Her)) { Doing = Deed.Roll; DoingLeft = 5f; return; }
                if (!IsWater(Her) && random() < 0.3f) { Doing = Deed.Rest; DoingLeft = 8f; return; }
            }
            var near = Friends.FindAll(f => (f.home.spot - Her).magnitude < 800f);
            var to = near.Count == 0 ? book.start : near[Mathf.Min(near.Count - 1, (int)(random() * near.Count))].home.spot + new Vector2(64f, 34f);
            goal = Free(to);
            goalFor = 0f;
            aloneThere = false;
        }
    }
}
