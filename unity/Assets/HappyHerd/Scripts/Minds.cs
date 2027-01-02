using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// What she can do about the Town at its root. Most people in the butchers' queues have never met a pig: if she comes
    /// close and Oinks they look at her, and walk over to a green shop instead, so a parcel stays on the counter and its
    /// butcher stays in. And the street itself changes: with enough of the Town's pigs free (over all lives) a butcher
    /// takes down his sign and sells plants.
    /// </summary>
    public partial class HerdSim
    {
        /// <summary>How many people she has won over since she came to this street.</summary>
        public int MindsChanged { get; private set; }
        public event Action<Townsperson> MindChanged;
        /// <summary>A butcher's shop has just become a green one, and the name it had.</summary>
        public event Action<Shop, string> TurnedGreen;

        int countedQuests = -1, countedPlace = -1, freeHere;

        /// <summary>How many of this place's pigs are free, over all lives.</summary>
        public int FreeHere
        {
            get
            {
                if (countedQuests == Progress.completedQuests.Count && countedPlace == PlaceIndex) return freeHere;
                countedQuests = Progress.completedQuests.Count;
                countedPlace = PlaceIndex;
                freeHere = 0;
                for (int i = 0; AllQuests != null && i < AllQuests.Count; i++)
                    if (Gate.Home(config, AllQuests[i]) == PlaceIndex && Progress.completedQuests.Contains(AllQuests[i].id)) freeHere++;
                return freeHere;
            }
        }

        bool IsGreenNow(ShopSettings shop) => !shop.plant && shop.greenAfter > 0 && FreeHere >= shop.greenAfter;

        /// <summary>A pig has been freed here: the next shop on the street may turn green at once.</summary>
        void TurnGreen()
        {
            foreach (var shop in shops)
            {
                if (!IsGreenNow(shop.settings)) continue;
                string was = shop.settings.name;
                shop.settings = shop.settings.Green();
                shop.state = ShopState.Open;
                shop.parcels = 0;
                shop.lookIn = config.greenLookSeconds;
                if (shop.butcher != null) { shop.butcher.state = HunterState.Done; shop.butcher = null; }
                TurnedGreen?.Invoke(shop, was);
                return;   // one at a time, so each is seen
            }
        }

        /// <summary>Who would listen to her now: the nearest person in a butcher's queue, close enough to look at her. Null when there is none.</summary>
        public Townsperson Listener
        {
            get
            {
                Townsperson nearest = null;
                float least = float.MaxValue;
                foreach (var person in townspeople)
                {
                    if (!Listens(person)) continue;
                    float far = (person.position - PlayerPosition).sqrMagnitude;
                    if (far < least) (nearest, least) = (person, far);
                }
                return nearest;
            }
        }

        bool Listens(Townsperson person) =>
            person.place >= 0 && !person.shop.settings.plant && person.shop.state == ShopState.Open && CrateStage == CrateStage.None
            && (person.position - PlayerPosition).magnitude < config.mindReach;

        /// <summary>Her Oink: everyone in a queue who is close enough thinks again. How many that were.</summary>
        int ChangeMinds()
        {
            int changed = 0;
            for (int i = 0; i < townspeople.Count; i++)
            {
                var person = townspeople[i];
                if (!Listens(person)) continue;
                var green = NearestGreen(person.position);
                if (green == null) return changed;
                GoHome(person, false);
                person.shop = green;
                person.wonOver = person.onTheWay = true;
                person.listens = config.mindListenSeconds;
                person.waited = 0f;
                changed++;
                MindsChanged++;
                Happy = Mathf.Min(MaxHappy, Happy + config.mindHappy);
                MindChanged?.Invoke(person);
                // New customers put the green shop's owner in a good mood: they look out for her at once.
                if (config.mindsForDoor <= 0 || MindsChanged % config.mindsForDoor != 0 || green.DoorOpen) continue;
                green.doorRest = 0f;
                green.looking = true;
                green.lookIn = config.greenLookSeconds * 2f;
            }
            return changed;
        }

        Shop NearestGreen(Vector2 from)
        {
            Shop nearest = null;
            foreach (var shop in shops)
                if (shop.settings.plant && (nearest == null || (shop.Counter - from).sqrMagnitude < (nearest.Counter - from).sqrMagnitude)) nearest = shop;
            return nearest;
        }

        /// <summary>Someone she won over: they look at her for a moment, then walk round the houses to the green shop's queue.</summary>
        void WalkOver(Townsperson person, float dt)
        {
            person.walking = false;
            if (person.listens > 0f) { person.listens -= dt; return; }
            var queue = person.shop.Counter + new Vector2(-19f * InQueue(person.shop), 5f);
            var left = queue - person.position;
            if (left.magnitude < 14f)
            {
                person.onTheWay = false;
                person.place = InQueue(person.shop);
                // They go home from the street they are in now.
                person.home = new Vector2(person.home.x, person.shop.front + 36f);
                return;
            }
            person.walking = true;
            var way = left.magnitude < 40f ? left.normalized : Map.Toward(person.position, queue);
            person.position += way * Mathf.Min(left.magnitude, config.shopperSpeed * 1.35f * dt);
        }
    }
}
