using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Whenever a farmer catches her he carries her off the Farm and shuts her in the Shed. She wakes in a
    /// farrowing crate; once she has broken out of it the Shed's visitors come one after another, and when they have
    /// all had their turn the red door glows: an Oink breaks it and she is back on the Farm. Caught again, she is taken in
    /// again, for a shorter stay: one visitor whose pig still waits gets another turn. Caught while she is in the Shed,
    /// she is crated where she stands. She can also go in by herself, through the barn door on the Farm: then
    /// she keeps her piglet, there is no crate for her, and the visitors come at once.
    /// </summary>
    public partial class HerdSim
    {
        bool takenIn;
        int caughtInside;
        /// <summary>How often she has been in the Shed this life, and how many visitors have been given another turn.</summary>
        int timesInside, askedAgain;
        /// <summary>He has caught her in the Shed often enough: no more farmers look in, so helping there is never a trap.</summary>
        bool LeftInPeace => Place.captive && caughtInside >= config.insideCatches;
        int cameFrom = -1;
        float insideTime, visitTimer;
        readonly List<Friend> leftOutside = new List<Friend>();

        /// <summary>Seconds until he has carried her in: the field stands still and goes dark.</summary>
        public float CaughtLeft { get; private set; }
        /// <summary>0 as he catches her, 1 as it is quite dark.</summary>
        public float CaughtShare => CaughtLeft > 0f && GoingDark > 0f ? 1f - Mathf.Clamp01(CaughtLeft / GoingDark) : 0f;
        float GoingDark => SneakedIn ? config.sneakSeconds : config.captureSeconds;
        /// <summary>A farmer is carrying her off to the Shed.</summary>
        public event Action CarriedOff;

        /// <summary>She went into the Shed by herself, through the barn door.</summary>
        public bool SneakedIn { get; private set; }
        /// <summary>The barn door has been left open for her; and she slips through it.</summary>
        public event Action BarnOpened, SlippedIn;
        bool toldAboutBarn;
        float atBarnDoor;

        /// <summary>
        /// The barn door stands open: she has not been in the Shed yet this life, and a pig there still waits.
        /// </summary>
        public bool BarnOpen => Place.barnDoor != Vector2.zero && !takenIn && config.CaptivePlace >= 0 && Age >= config.barnOpenAge
            && NextInside() != null;

        /// <summary>How far she is through the barn door, 0 to 1.</summary>
        public float BarnShare => config.barnEnterSeconds > 0f ? Mathf.Clamp01(atBarnDoor / config.barnEnterSeconds) : 0f;

        /// <summary>The barn door she comes out of when she breaks out of the Shed; null when the place outside has none.</summary>
        public Vector2? WayOut => cameFrom >= 0 && config.Place(cameFrom).barnDoor != Vector2.zero ? config.Place(cameFrom).barnDoor : (Vector2?)null;

        /// <summary>Where she turns up in the place she has just come to.</summary>
        Vector2 ArrivesAt => CameBack && WayOut is Vector2 barn ? barn
            : Place.captive && SneakedIn && Door is Vector2 door ? door : config.playerStart;

        bool NearBarnDoor(Vector2 point, float within) => Place.barnDoor != Vector2.zero && (point - Place.barnDoor).magnitude < within;

        /// <summary>Standing at the open barn door for a moment, she slips in.</summary>
        void UpdateBarn(float dt)
        {
            if (!BarnOpen) { atBarnDoor = 0f; return; }
            if (!toldAboutBarn)
            {
                toldAboutBarn = true;
                BarnOpened?.Invoke();
                Tip("barn", "The barn door is open! Pigs are locked in there. Slip in?", 5f, "The barn door is open.");
            }
            bool there = CrateStage == CrateStage.None && NearBarnDoor(PlayerPosition, config.barnReach);
            atBarnDoor = there ? atBarnDoor + dt : Mathf.Max(0f, atBarnDoor - dt * 2f);
            if (atBarnDoor < config.barnEnterSeconds) return;
            atBarnDoor = 0f;
            takenIn = SneakedIn = true;
            CaughtLeft = Mathf.Max(0.01f, config.sneakSeconds);
            SlippedIn?.Invoke();
        }

        /// <summary>He has her: off to the Shed, every time; into a crate on the spot when she is in there already.</summary>
        void Seize()
        {
            if (Place.captive) caughtInside++;
            if (Place.captive || config.CaptivePlace < 0) { CloseCrate(); return; }
            takenIn = true;
            SneakedIn = false;   // this time she didn't come by herself
            CaughtLeft = Mathf.Max(0.01f, config.captureSeconds);
            Shout("Caught!", PopKind.Bad);
            CarriedOff?.Invoke();
        }

        void StepCaught(float dt)
        {
            UpdateTakenBabies(dt);
            CaughtLeft -= dt;
            if (CaughtLeft > 0f) return;
            CaughtLeft = 0f;
            cameFrom = PlaceIndex;
            ComeBackLater();
            // Friends stay outside, and are there when she gets back.
            leftOutside.AddRange(friends);
            friends.Clear();
            Arrive(config.CaptivePlace);
            Progress.seenShed = true;
            insideTime = 0f;
            caughtInside = 0;
            if (timesInside++ > 0) AnotherTurn();
            visitTimer = config.insideFirstVisitSeconds;
            if (SneakedIn)
            {
                farmerTimer = Mathf.Max(farmerTimer, config.sneakCalmSeconds);
                Message?.Invoke("The door fell shut! Help the pigs, then break out.", 4.5f);
                return;
            }
            PlayerPosition = Place.crateSpot != Vector2.zero ? Place.crateSpot : config.playerStart;
            CloseCrate();
        }

        /// <summary>A visitor on the Farm as she is caught goes, and comes again once she is back.</summary>
        void ComeBackLater()
        {
            if (Visitor == null) return;
            Visitor = null;
            orbs.Clear();
            marks.Clear();
        }

        /// <summary>In the Shed again: a visitor whose pig still waits comes once more, another one each time.</summary>
        void AnotherTurn()
        {
            var waiting = lifeQuests.FindAll(p => p.quest.captive && !p.done);
            for (int i = 0; i < config.insideVisitorsAgain && i < waiting.Count; i++)
                waiting[askedAgain++ % waiting.Count].triggered = false;
        }

        Planned NextInside()
        {
            foreach (var planned in lifeQuests)
                if (planned.quest.captive && !planned.done && !planned.triggered) return planned;
            return null;
        }

        /// <summary>Every visitor of the Shed has had a turn: the door can be broken.</summary>
        bool DoneInside => CrateStage == CrateStage.None && insideTime >= config.insideMinSeconds && Visitor == null
            && visitTimer <= 0f && NextInside() == null;

        /// <summary>The Shed's visitors come one by one, a few seconds apart, once she is out of the crate.</summary>
        void UpdateInside(float dt)
        {
            if (CrateStage != CrateStage.None) return;
            insideTime += dt;
            if (Visitor != null) { visitTimer = config.insideVisitGapSeconds; return; }
            visitTimer -= dt;
            if (visitTimer > 0f || !(NextInside() is Planned next)) return;
            next.triggered = true;
            SendVisitor(next.quest);
        }

        /// <summary>Back outside: her friends are there.</summary>
        void BackOutside()
        {
            for (int i = 0; i < leftOutside.Count; i++)
            {
                var friend = leftOutside[i];
                friend.position = friend.target = Map.NearestOpen(PlayerPosition + new Vector2((i % 2 == 0 ? -1f : 1f) * (70f + 20f * (i / 2)), 40f), Body);
                friend.pause = 1f;
                friend.age = 0f;   // not met the moment she arrives
                friends.Add(friend);
            }
            leftOutside.Clear();
        }
    }
}
