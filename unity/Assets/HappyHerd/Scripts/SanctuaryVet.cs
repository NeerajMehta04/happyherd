using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What the vet takes out of the bag, in the order it is needed.</summary>
    public enum Tool { Brush, Trimmer, File, Treat }

    /// <summary>
    /// The Sanctuary's third role. One of the friends waits for the vet: the first time Clara, who limps, later someone
    /// whose hooves have grown long. The carer rubs her belly, which keeps her calm with nobody holding her down, while
    /// the vet cleans the foot, trims the tips, files them smooth and gives her something good. It is done at the
    /// player's own pace: the wrong tool only gets a word, and there is nothing to lose.
    /// </summary>
    public partial class Sanctuary
    {
        public class Trim
        {
            public Friend patient;
            /// <summary>She limps: there is a stone in her foot, and she gets medicine. Otherwise it is only a trim.</summary>
            public bool sore;
            /// <summary>The tool that is needed now; <see cref="Steps"/> when all is done.</summary>
            public int step;
            /// <summary>The one in the vet's hand; null for none.</summary>
            public Tool? held;
            public float mud = 1f, rough = 1f;
            public bool stone;
            /// <summary>How much too long each hoof still is, 1 to 0.</summary>
            public readonly float[] extra = { 1f, 1f };
            /// <summary>Seconds since the last step was done.</summary>
            public float done;
            internal Vector2 vet, rubber;
            public bool Done => step >= Steps;
        }

        public const int Steps = 4;
        /// <summary>With so little of the mud left it counts as clean.</summary>
        public const float CleanEnough = 0.3f;
        const float AllDoneSeconds = 2.4f;
        /// <summary>How far to each side she limps while she waits.</summary>
        const float LimpAway = 40f;

        /// <summary>The vet, who has walked over from the truck.</summary>
        public Keeper Doctor { get; } = new Keeper();
        /// <summary>The friend who waits for the vet; null for none.</summary>
        public Friend Patient { get; private set; }
        /// <summary>The foot that is being looked after; null for none.</summary>
        public Trim Foot { get; private set; }
        /// <summary>The rows of the page "Healthy feet" that have been found out.</summary>
        public HashSet<int> LearnedFeet { get; } = new HashSet<int>();
        /// <summary>The player has something laid out before them: the plates or the vet's tools.</summary>
        public bool AtWork => Choosing || Foot != null;
        /// <summary>The one of the two people who is led, if it is one of them.</summary>
        Keeper Led => Role == Role.Vet ? Doctor : Care;

        public event Action<int> LearnedFoot;
        /// <summary>A tool was taken up (or was not the right one yet).</summary>
        public event Action<Tool, bool> Took;
        /// <summary>A piece of the work is done: the stone is out, a hoof is shorter, a step is finished.</summary>
        public event Action<string> Worked;
        /// <summary>She is well again, or trimmed.</summary>
        public event Action<Friend> Healed;

        bool picked, toldOfPatient;
        float patientFor;
        int checks;

        /// <summary>Once everyone is home, someone needs the vet: the first time Clara with her sore foot.</summary>
        void SeekPatient(float dt)
        {
            if (Patient != null)
            {
                patientFor += dt;
                if (!toldOfPatient && patientFor > 9f && !AtWork && Role != Role.Vet && Growing == null)
                {
                    toldOfPatient = true;
                    Said?.Invoke(Patient.sore ? $"Oh dear, {Patient.name} is limping. Can our vet help her?" : $"{Patient.name}'s hooves have grown long. Time for the vet!");
                }
                return;
            }
            if (picked || coming.Count > 0 || Growing != null || clock < 2f) return;
            picked = true;
            var all = Friends.FindAll(f => f.home.life != HomeLife.Swim && f.home.life != HomeLife.Mud);
            if (all.Count == 0) return;
            bool sore = !LearnedFeet.Contains(FoodGuide.Medicine);
            Patient = (sore ? all.Find(f => f.name == "Clara") : null) ?? all[Mathf.Min(all.Count - 1, (int)(random() * all.Count))];
            Patient.sore = sore;
            Patient.waits = Open(Patient.home.spot);
            // Out of sight she is there already; nobody sees her step out of a tree's shade.
            if ((Patient.at - You).magnitude > 420f && (Patient.waits.Value - You).magnitude > 420f) Patient.at = Patient.waits.Value;
        }

        /// <summary>Somewhere near on open grass, where everyone can see her and there is room on both sides.</summary>
        Vector2 Open(Vector2 near)
        {
            foreach (float far in new[] { 120f, 170f, 220f, 70f, 270f, 320f })
                for (int i = 0; i < 20; i++)
                {
                    // Rather before her home than behind it.
                    float angle = (0.5f + (i % 2 == 0 ? 1f : -1f) * 0.05f * ((i + 1) / 2)) * Mathf.PI;
                    var p = near + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.9f) * far;
                    bool good = true;
                    foreach (float side in new[] { 0f, -KneelAway, KneelAway, -KneelAway - LimpAway, KneelAway + LimpAway })
                    {
                        var q = p + new Vector2(side, side == 0f ? 0f : 8f);
                        good &= !Wet(q, 20f) && !IsMud(q) && !Hidden(q) && (Free(q) - q).sqrMagnitude < 1f && LogUnder(q, out _) == null;
                    }
                    if (good) return p;
                }
            return near;
        }

        Deed VetOffer()
        {
            if (Near != null) return Near == Patient ? Deed.Treat : Deed.Listen;
            return Deed.Call;
        }

        static readonly string[] Well = { "Bright eyes and a wet snout. She is well!", "She eats up all her dinner. That is a good sign!", "No cracks in her hooves. Good!", "A calm, strong heart. She feels safe here." };

        void VetAct()
        {
            if (Foot != null || Doctor.busy > 0f) return;
            Doctor.goal = null;
            switch (Offer)
            {
                case Deed.Treat: Treat(Near); return;
                case Deed.Listen:
                    Kneel(Doctor, Near.at, 2.2f);
                    Near.hop = 0f;
                    Said?.Invoke(Well[checks++ % Well.Length]);
                    Did?.Invoke(Deed.Listen);
                    return;
                default: CallAll(Doctor); return;
            }
        }

        /// <summary>Down on the knees beside her, for so many seconds.</summary>
        void Kneel(Keeper who, Vector2 pig, float seconds)
        {
            who.busy = seconds;
            who.side = pig.x > who.at.x ? 1f : -1f;
            who.kneel = Beside(pig, -who.side) ?? Beside(pig, who.side) ?? who.at;
            who.kneelSide = pig.x > who.kneel.Value.x ? 1f : -1f;
        }

        /// <summary>The bag is opened: the carer comes over for the belly rub, and the foot is looked at.</summary>
        void Treat(Friend patient)
        {
            if (Meal != null) Meal = null;
            float way = Doctor.at.x >= patient.at.x ? 1f : -1f;
            if (Beside(patient.at, way) == null && Beside(patient.at, -way) != null) way = -way;
            Foot = new Trim { patient = patient, sore = patient.sore, stone = patient.sore };
            Foot.vet = Beside(patient.at, way) ?? patient.at + new Vector2(way * KneelAway, 8f);
            Foot.rubber = Beside(patient.at, -way) ?? patient.at + new Vector2(-way * KneelAway, 8f);
            patient.side = -way;   // her feet are on the vet's side
            patient.called = 0f;
            patient.step = 0f;
            patient.apple = null;
            // If she is far away she has been on her way already.
            var to = Foot.rubber - Care.at;
            if (to.magnitude > 420f) Care.at = Dry(Free(Foot.rubber - to.normalized * 420f));
            Care.goal = null;
            Care.to = null;
            Learn(FoodGuide.Calm);
            Did?.Invoke(Deed.Treat);
            Said?.Invoke(Foot.sore ? $"The belly rub keeps {patient.name} calm. Which tool comes first?" : $"{patient.name}'s hooves are long, like nails. Which tool comes first?");
        }

        void Learn(int row) { if (LearnedFeet.Add(row)) LearnedFoot?.Invoke(row); }

        /// <summary>A tool is taken out of the bag.</summary>
        public bool Take(Tool tool)
        {
            if (Foot == null || Foot.Done) return false;
            int at = (int)tool;
            bool right = at == Foot.step;
            if (right) Foot.held = tool;
            Said?.Invoke(at < Foot.step ? "That is done already."
                : !right ? Foot.step == 0 ? "Not yet. First we clean it, or we can't see what is wrong." : Foot.step == 1 ? "Not yet. Her hooves are still too long." : "Not yet. The edges are still rough."
                : tool == Tool.Brush ? "Rub the mud off with your finger." : tool == Tool.Trimmer ? "Tap each hoof. Only the tip, a little at a time."
                : tool == Tool.File ? "Rub over the edges until they are smooth."
                : Foot.sore ? "Medicine in an apple! Every day, until I say stop." : "An apple, as she was so patient.");
            Took?.Invoke(tool, right);
            if (right && tool == Tool.Treat)
            {
                Munched?.Invoke(Foot.patient.at + new Vector2(Foot.patient.side * 50f, -30f), SanctuaryBook.Apple);
                if (Foot.sore) Learn(FoodGuide.Medicine);
                Finish("");
            }
            return right;
        }

        /// <summary>The brush goes over the mud; <paramref name="left"/> is the share of it that is still there.</summary>
        public void Brushed(float left)
        {
            if (Foot?.held != Tool.Brush) return;
            Foot.mud = Mathf.Min(Foot.mud, left);
            if (Foot.mud > CleanEnough) return;
            if (Foot.stone) { if (Foot.mud > 0f) Said?.Invoke("Something is stuck between her hooves. Rub there!"); Foot.mud = 0f; return; }
            Foot.mud = 0f;
            Learn(FoodGuide.Clean);
            Finish("All clean! Now we can see that her hooves are too long.");
        }

        /// <summary>The stone pops out.</summary>
        public void Loosen()
        {
            if (Foot?.held != Tool.Brush || !Foot.stone) return;
            Foot.stone = false;
            Said?.Invoke("Plop! A stone. No wonder she limped!");
            Worked?.Invoke("Plop!");
            if (Foot.mud > 0f) return;
            Learn(FoodGuide.Clean);
            var foot = Foot;
            Later(1.6f, () => { if (Foot == foot && foot.step == 0) Finish("It is clean now, but her hooves are too long. What next?"); });
        }

        /// <summary>A little off one hoof.</summary>
        public bool Snip(int hoof)
        {
            if (Foot?.held != Tool.Trimmer || Foot.extra[hoof] <= 0f) return false;
            Foot.extra[hoof] = Mathf.Max(0f, Foot.extra[hoof] - 0.5f);
            Worked?.Invoke("Snip!");
            if (Foot.extra[0] > 0f || Foot.extra[1] > 0f) return true;
            Learn(FoodGuide.Trim);
            Finish("Well done! It is like cutting nails. But feel how rough they are!");
            return true;
        }

        /// <summary>The file goes over the edges, by a share of all there is to do.</summary>
        public void Filed(float share)
        {
            if (Foot?.held != Tool.File) return;
            Foot.rough = Mathf.Max(0f, Foot.rough - share);
            if (Foot.rough > 0f) return;
            Learn(FoodGuide.Smooth);
            Finish(Foot.sore ? "Smooth and round! Now her medicine. How will she eat it?" : "Smooth and round! What does she get for waiting so nicely?");
        }

        void Finish(string line)
        {
            if (Foot == null || Foot.Done) return;
            Foot.step++;
            Foot.held = null;
            Foot.done = 0f;
            if (line.Length > 0) { Said?.Invoke(line); Worked?.Invoke("Good!"); }
        }

        /// <summary>The bag is packed again; she still waits.</summary>
        void LeaveFoot()
        {
            if (Foot == null) return;
            Doctor.busy = Care.busy = 0f;
            Foot.patient.rubbed = 0f;
            Foot = null;
        }

        /// <summary>The two people at work, and what the vet does alone.</summary>
        void Visit(float dt, Vector2 push)
        {
            SeekPatient(dt);
            if (Foot != null)
            {
                Foot.patient.rubbed = 0.3f;
                Foot.done += dt;
                foreach (var (who, place) in new[] { (Doctor, Foot.vet), (Care, Foot.rubber) })
                {
                    who.goal = null;
                    who.kneel = place;
                    who.kneelSide = Foot.patient.at.x > place.x ? 1f : -1f;
                    who.busy = 0.3f;
                }
                if (Foot.Done && Foot.done > AllDoneSeconds) Better();
            }
            Keep(Doctor, Role == Role.Vet, dt, push);
        }

        void Better()
        {
            var friend = Foot.patient;
            bool sore = Foot.sore;
            LeaveFoot();
            friend.sore = false;
            friend.waits = null;
            friend.hop = 1.8f;
            // Off she goes, on all four feet, and comes back home.
            friend.to = Dry(Free(friend.at + new Vector2(friend.side * 190f, 30f)));
            friend.called = 2.6f;
            Patient = null;
            Said?.Invoke(sore ? $"Look at her run! {friend.name} walks on all four feet again." : $"All done, {friend.name}! We will look at her feet again soon.");
            Popped?.Invoke(sore ? "All better!" : "So neat!", PopKind.Good, friend.at - new Vector2(0f, 90f));
            Healed?.Invoke(friend);
        }

        /// <summary>While someone else is led, the vet strolls about near the truck and the tree.</summary>
        void Stroll(float dt)
        {
            if (Doctor.goal != null || (Doctor.wait -= dt) > 0f) return;
            Doctor.wait = 6f + random() * 8f;
            var next = book.vetStart + new Vector2((random() - 0.5f) * 260f, (random() - 0.5f) * 110f);
            if (Wet(next, 20f) || Hidden(next)) return;
            Doctor.goal = Free(next);
            Doctor.goalFor = 0f;
        }
    }
}
