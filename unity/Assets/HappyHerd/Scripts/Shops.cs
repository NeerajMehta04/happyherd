using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>One shop on the Town's street: a butcher's, or the green shop where she is welcome.</summary>
    [Serializable]
    public class ShopSettings
    {
        public string name = "Butcher";
        [Tooltip("Its picture: Resources/Places/town-shop-(this).")]
        public string key = "family";
        [Tooltip("The top left square of its house on the map. Houses are 4 squares wide and 3 deep, with the front below.")]
        public Vector2Int square;
        [Tooltip("The plant shop: no butcher, and a door that opens for her.")]
        public bool plant;
        [Tooltip("Seconds between customers.")]
        public float customerEvery = 7f;
        [Tooltip("How fast its butcher is (1 is as fast as any hunter of her age).")]
        public float speed = 1f;
        [Tooltip("Seconds its butcher looks for her before giving up.")]
        public float patience = 16f;
        [Tooltip("With this many of the Town's pigs free, over all lives, its butcher sells plants for good; 0: never. Its picture is then town-shop-(key)-green.")]
        public int greenAfter;
        [Tooltip("Its name from then on.")]
        public string greenName = "";
        /// <summary>It was a butcher's shop: the same man serves, in a green apron.</summary>
        [NonSerialized] public bool turned;

        /// <summary>The green shop it becomes.</summary>
        public ShopSettings Green() => new ShopSettings(greenName, key + "-green", square.x, square.y, Mathf.Max(customerEvery, 11f), plant: true) { turned = true };

        public ShopSettings() { }

        public ShopSettings(string name, string key, int x, int y, float customerEvery, float speed = 1f, float patience = 16f, bool plant = false)
        {
            this.name = name;
            this.key = key;
            square = new Vector2Int(x, y);
            this.customerEvery = customerEvery;
            this.speed = speed;
            this.patience = patience;
            this.plant = plant;
        }
    }

    public enum ShopState
    {
        Open,
        /// <summary>Nothing left on the counter: the butcher is about to come out, or is out.</summary>
        SoldOut,
        /// <summary>He came back with nothing: shut until the van brings more.</summary>
        Shut,
    }

    public class Shop
    {
        public const int Wide = 4, Deep = 3;

        public ShopSettings settings;
        /// <summary>Where its house begins, and the line its front stands on, in field pixels (y down).</summary>
        public Vector2 corner;
        public float width, front;
        public ShopState state;
        /// <summary>Wrapped parcels left on the counter.</summary>
        public int parcels;
        public float nextCustomer;
        /// <summary>Seconds until its butcher steps out, once it has sold out.</summary>
        public float stepOutIn;
        /// <summary>Its butcher, while he is out in the street.</summary>
        public Butcher butcher;
        /// <summary>Seconds until the van has brought more, while it is shut.</summary>
        public float deliveryIn;

        // The green shop's door.
        /// <summary>The look of its last customer, so that the next one is someone else.</summary>
        public int lastLook;
        /// <summary>Its owner looks out over the counter now.</summary>
        public bool looking;
        public float lookIn;
        /// <summary>Seconds the door still stands open for her (0: shut), and until it can open again.</summary>
        public float doorLeft, doorRest;
        public bool DoorOpen => doorLeft > 0f;

        /// <summary>In front of the counter, where the first in the queue stands.</summary>
        public Vector2 Counter => new Vector2(corner.x + width * (settings.plant ? 0.2f : 0.27f), front + 12f);   // to the left, so whoever serves stays in sight
        /// <summary>In front of the door.</summary>
        public Vector2 Door => new Vector2(corner.x + width * 0.71f, front + 13f);
        /// <summary>Behind the house: where the green shop's back door leads.</summary>
        public Vector2 Back => new Vector2(corner.x + width * 0.5f, corner.y - 12f);
    }

    /// <summary>Someone out shopping. They walk along the street, wait their turn, take a parcel and go.</summary>
    public class Townsperson
    {
        public Shop shop;
        public Vector2 position;
        /// <summary>Which of the drawn people of their group this is. No two in a row at one shop are alike.</summary>
        public int look;
        /// <summary>They buy at the green shop: bright and friendly, where the butchers' customers look past her.</summary>
        public bool Kind;
        /// <summary>She has changed their mind: still looking at her for so many seconds, then on their way to the green shop.</summary>
        public bool wonOver, onTheWay;
        public float listens;
        /// <summary>She has won their vote, and how nearly (0 to 1).</summary>
        public bool voted;
        public float vote;
        /// <summary>Their place in the queue, 0 at the counter; -1 once they are on their way home.</summary>
        public int place;
        /// <summary>The end of the street they leave by.</summary>
        public Vector2 home;
        public float waited, age;
        public bool carries;
        /// <summary>Kind people from the green shop smile at her once as she passes.</summary>
        public bool smiled;
        public bool walking;
        public bool gone;
    }

    /// <summary>
    /// The Town's street. Every butcher's shop shows its stock on the counter and each customer takes a parcel; when
    /// nothing is left the butcher comes out to look for her, so no hunter turns up from nowhere and she can read the
    /// street. He goes back with nothing if he loses her, and the shop stays shut until the farm's van comes.
    /// The green shop's owner looks out now and then and opens the door if she is there: inside she is safe.
    /// </summary>
    public partial class HerdSim
    {
        readonly List<Shop> shops = new List<Shop>();
        readonly List<Townsperson> townspeople = new List<Townsperson>();
        public IReadOnlyList<Shop> Shops
        {
            get
            {
                if (HasShops && !shopsReady) SetUpShops();   // so the street is there from the first look
                return shops;
            }
        }
        public IReadOnlyList<Townsperson> Townspeople => townspeople;
        /// <summary>The green shop's room while she is in it, or null.</summary>
        public GreenRoom Room { get; private set; }

        bool HasShops => Place.shops != null && Place.shops.Length > 0;
        bool shopsReady;
        float sinceStepOut;

        public event Action<Shop> RunningOut, SoldOut, ButcherSteppedOut, Delivered, DoorOpenedForHer, RoomEntered;
        public event Action RoomLeft;
        public event Action<Townsperson> Smiled;
        public event Action<Vector2> AteInRoom;

        void ResetShops()
        {
            shops.Clear();
            townspeople.Clear();
            Room = null;
            MindsChanged = 0;
            shopsReady = false;
        }

        void SetUpShops()
        {
            shopsReady = true;
            sinceStepOut = config.shopGapSeconds;
            float c = Map.cell;
            int n = 0, look = (int)(Next() * 1000f);
            foreach (var saved in Place.shops)
            {
                var settings = IsGreenNow(saved) ? saved.Green() : saved;
                var shop = new Shop
                {
                    settings = settings, corner = new Vector2(settings.square.x * c, settings.square.y * c), width = Shop.Wide * c,
                    front = (settings.square.y + Shop.Deep) * c, parcels = config.shopParcels,
                    // They don't all open their doors in the same moment.
                    nextCustomer = settings.customerEvery * (0.35f + 0.13f * (n++ % 5)), lookIn = 2f,
                };
                // Each butcher's begins with another face than its neighbour, so no one is at two counters at once.
                shop.lastLook = look;
                if (!settings.plant) look++;
                shops.Add(shop);
                // Someone is at each counter as she arrives, so the street is alive at once.
                var first = Send(shop);
                first.position = Spot(first);
                first.age = 1f;
            }
        }

        /// <summary>How quickly people come: quicker in a busy season, at a harder level and with each pig she has freed.</summary>
        float ShoppersRate => SeasonRules.hunterRate * AlertRate * Mathf.Sqrt(12f / Mathf.Max(1f, Level.respawn));

        void UpdateShops(float dt)
        {
            if (!HasShops) return;
            if (!shopsReady) SetUpShops();
            sinceStepOut += dt;
            TurnGreen();
            if (BlastCooldown <= 0f && Listener != null) Tip("minds", "Oink beside people in a queue: they may change their mind.", 3.5f);
            foreach (var shop in shops)
            {
                if (shop.settings.plant) UpdateGreenShop(shop, dt);
                else UpdateButchersShop(shop, dt);
                if (Room != null) return;
                if (shop.state != ShopState.Open) continue;
                shop.nextCustomer -= dt * (shop.settings.plant ? 1f : ShoppersRate);
                if (shop.nextCustomer > 0f) continue;
                shop.nextCustomer = shop.settings.customerEvery;
                if (InQueue(shop) < config.shopQueue) Send(shop);
            }
            for (int i = townspeople.Count - 1; i >= 0; i--)
            {
                Shopping(townspeople[i], dt);
                if (townspeople[i].gone) townspeople.RemoveAt(i);
            }
        }

        int InQueue(Shop shop)
        {
            int count = 0;
            foreach (var person in townspeople) if (person.shop == shop && person.place >= 0) count++;
            return count;
        }

        /// <summary>A new customer, coming along the shop's street from one of its ends.</summary>
        Townsperson Send(Shop shop)
        {
            bool left = Next() < 0.5f;
            shop.lastLook++;
            float y = shop.front + 36f, edge = Map.cell * 1.7f;
            var here = new Vector2(edge, y);
            var there = new Vector2(config.fieldSize - edge, y);
            var person = new Townsperson
            {
                shop = shop, position = left ? here : there, home = Next() < 0.5f ? here : there,
                place = InQueue(shop), look = shop.lastLook, Kind = shop.settings.plant,
            };
            townspeople.Add(person);
            return person;
        }

        /// <summary>Where this person waits: at the counter, or behind the one before.</summary>
        static Vector2 Spot(Townsperson person) =>
            person.shop.Counter + new Vector2(-19f * person.place, 5f * Mathf.Min(1, person.place));

        void Shopping(Townsperson person, float dt)
        {
            person.age += dt;
            if (person.onTheWay) { WalkOver(person, dt); return; }
            if (person.listens > 0f) { person.listens -= dt; person.walking = false; return; }   // they stop to look at her
            var target = person.place >= 0 ? Spot(person) : person.home;
            var left = target - person.position;
            person.walking = left.magnitude > 1.5f;
            if (person.walking) person.position += left.normalized * Mathf.Min(left.magnitude, config.shopperSpeed * dt);
            else if (person.place < 0) person.gone = true;
            else if (person.shop.state != ShopState.Open) GoHome(person, false);   // sold out: nothing for them today
            else if (person.place == 0 && (person.waited += dt) >= config.shopServeSeconds) Buy(person);

            if (person.shop.settings.plant && !person.smiled && !Hidden && (person.position - PlayerPosition).magnitude < 44f)
            {
                person.smiled = true;
                Smiled?.Invoke(person);
            }
        }

        /// <summary>How far along the first in the queue is with being served (0-1).</summary>
        public float Served(Townsperson person) => Mathf.Clamp01(person.waited / Mathf.Max(0.1f, config.shopServeSeconds));

        void Buy(Townsperson person)
        {
            var shop = person.shop;
            GoHome(person, true);
            if (shop.settings.plant) return;   // there is always more
            shop.parcels = Mathf.Max(0, shop.parcels - 1);
            if (shop.parcels == 1) RunningOut?.Invoke(shop);
            if (shop.parcels > 0) return;
            shop.state = ShopState.SoldOut;
            shop.stepOutIn = config.shopStepOutSeconds;
            SoldOut?.Invoke(shop);
            Alarm(shop.Door - new Vector2(0f, 20f));
            Tip("soldout", "Sold out! Its butcher is coming out to look for a pig.", 3.5f);
        }

        void GoHome(Townsperson person, bool carries)
        {
            int place = person.place;
            person.place = -1;
            person.carries = carries;
            foreach (var other in townspeople)
                if (other.shop == person.shop && other.place > place) other.place--;
        }

        void UpdateButchersShop(Shop shop, float dt)
        {
            if (shop.state == ShopState.SoldOut && shop.butcher == null)
            {
                shop.stepOutIn -= dt;
                // Never two in the same moment, never more than the place allows, and not while someone plays with her.
                if (shop.stepOutIn > 0f || !HuntersEnabled || Playing || CalmLeft > 0f || butchers.Count >= MaxButchers || sinceStepOut < config.shopGapSeconds) return;
                sinceStepOut = 0f;
                shop.butcher = AddButcher(Map.NearestOpen(shop.Door, Body));
                shop.butcher.shop = shop;
                ButcherSteppedOut?.Invoke(shop);
                Alarm(shop.butcher);
                return;
            }
            if (shop.butcher != null && !butchers.Contains(shop.butcher))
            {
                shop.butcher = null;
                shop.state = ShopState.Shut;
                shop.deliveryIn = config.shopDeliverySeconds;
            }
            if (shop.state != ShopState.Shut) return;
            shop.deliveryIn -= dt;
            if (shop.deliveryIn > 0f) return;
            shop.state = ShopState.Open;
            shop.parcels = config.shopParcels;
            shop.nextCustomer = 1f;
            Delivered?.Invoke(shop);
        }

        /// <summary>A shop's butcher goes back with nothing when he has lost her, or looked long enough.</summary>
        bool TiresOut(Butcher butcher, float dt)
        {
            if (butcher.shop == null) return false;
            butcher.outFor += dt;
            butcher.lostFor = Hidden ? butcher.lostFor + dt : 0f;
            if (butcher.outFor < butcher.shop.settings.patience && butcher.lostFor < config.shopLoseSeconds) return false;
            butcher.state = HunterState.Fleeing;
            butcher.fleeVelocity = Vector2.right * config.shopGoHomeSpeed;   // how fast; the way is to his door
            Shout("He went back in", PopKind.Good);
            return true;
        }

        /// <summary>Back to his own door, round the houses.</summary>
        void WalkBack(Butcher butcher, float dt)
        {
            var door = Map.NearestOpen(butcher.shop.Door, Body);
            Walk(butcher, Map.Toward(butcher.position, door) * (butcher.fleeVelocity.magnitude * dt));
            if ((butcher.position - door).magnitude < 8f) butcher.state = HunterState.Done;
        }

        // ---- The green shop ----

        void UpdateGreenShop(Shop shop, float dt)
        {
            if (shop.DoorOpen)
            {
                shop.doorLeft = Mathf.Max(0f, shop.doorLeft - dt);
                if (CrateStage == CrateStage.None && (PlayerPosition - shop.Door).magnitude < config.greenDoorReach) { EnterRoom(shop); return; }
                if (!shop.DoorOpen) shop.doorRest = config.greenRestSeconds;
                return;
            }
            shop.doorRest = Mathf.Max(0f, shop.doorRest - dt);
            shop.lookIn -= dt;
            if (shop.lookIn <= 0f)
            {
                shop.looking = !shop.looking && shop.doorRest <= 0f;
                shop.lookIn = config.greenLookSeconds;
            }
            if (!shop.looking || Hidden || PlayerPosition.y < shop.front || (PlayerPosition - shop.Door).magnitude > config.greenSeeRange) return;
            shop.doorLeft = config.greenOpenSeconds;
            shop.looking = false;
            shop.lookIn = config.greenLookSeconds;
            DoorOpenedForHer?.Invoke(shop);
            Shout("Come in!", PopKind.Good);
        }

        /// <summary>She slips in. The street waits; those who were after her lose her.</summary>
        void EnterRoom(Shop shop)
        {
            shop.doorLeft = 0f;
            foreach (var other in shops) other.doorRest = config.greenRestSeconds;   // one rest for all of them, so more green shops don't make it too easy
            Room = new GreenRoom(config, shop, Next);
            foreach (var butcher in butchers) if (butcher.shop != null) butcher.state = HunterState.Done;
            PlayerPosition = Room.Sow;
            Hidden = false;
            RoomEntered?.Invoke(shop);
        }

        void StepRoom(float dt, Vector2 direction)
        {
            Room.Step(dt, direction, config.playerSpeed * (1f + Perks[PerkKind.Speed]) * 0.8f);
            PlayerPosition = Room.Sow;
            BlastCooldown = Mathf.Max(0f, BlastCooldown - dt);
            foreach (var at in Room.JustEaten)
            {
                Fed++;
                Life = Mathf.Min(MaxLife, Life + config.greenFoodLife);
                Hunger = Mathf.Min(100f, Hunger + config.greenFoodHunger);
                Shout($"+{config.greenFoodLife:0.#} life", PopKind.Good);
                AteInRoom?.Invoke(at);
            }
            if (!Room.Done) return;
            PlayerPosition = Map.NearestOpen(Room.shop.Back, Body);
            Room = null;
            RoomLeft?.Invoke();
            Tip("back", "Out by the back door: no one saw where she went.", 3f);
        }
    }

    /// <summary>
    /// Inside the green shop: a small bright room with plant food laid out for her. She eats what she can in a short
    /// while, then leaves by the back door. The street stands still meanwhile and no one can follow her in.
    /// </summary>
    public class GreenRoom
    {
        public class Snack
        {
            public Vector2 position;
            public FoodType type;
            public float bobPhase;
        }

        /// <summary>The open floor, in field pixels (y down); her feet stay in it.</summary>
        public static readonly Rect Floor = new Rect(72f, 208f, 336f, 224f);
        /// <summary>Just inside the front door, and in front of the back door.</summary>
        public static readonly Vector2 Front = new Vector2(240f, 426f), BackDoor = new Vector2(385f, 214f);

        public readonly Shop shop;
        public readonly float seconds;
        public readonly List<Snack> snacks = new List<Snack>();
        /// <summary>Where she ate something in this step.</summary>
        public readonly List<Vector2> JustEaten = new List<Vector2>();
        readonly float reach;

        public Vector2 Sow { get; private set; } = Front;
        public float Time { get; private set; }
        public float Left => Mathf.Max(0f, seconds - Time);
        public bool Done { get; private set; }
        float emptyFor;

        public GreenRoom(GameConfig config, Shop shop, Func<float> next)
        {
            this.shop = shop;
            seconds = config.greenRoomSeconds;
            reach = config.playerRadius + config.foodRadius;
            var kinds = new[] { FoodType.Apple, FoodType.Carrot, FoodType.Berry, FoodType.Mushroom, FoodType.Corn };
            // Two rows laid out for her, like a table: easy to take in at a glance and quick to walk along.
            int count = Mathf.Max(0, config.greenFoods), across = Mathf.Max(1, (count + 1) / 2);
            for (int i = 0; i < count; i++)
            {
                float x = 240f + 312f * (((i % across) + 0.5f) / across - 0.5f) + (next() - 0.5f) * 14f;
                float y = (i < across ? 296f : 360f) + (next() - 0.5f) * 14f;
                snacks.Add(new Snack { position = new Vector2(x, y), type = kinds[i % kinds.Length], bobPhase = next() * 6f });
            }
        }

        public void Step(float dt, Vector2 direction, float speed)
        {
            JustEaten.Clear();
            if (Done) return;
            Time += dt;
            direction = HerdSim.Pace(direction);
            var to = Sow + direction * (speed * dt);
            Sow = new Vector2(Mathf.Clamp(to.x, Floor.xMin, Floor.xMax), Mathf.Clamp(to.y, Floor.yMin, Floor.yMax));
            for (int i = snacks.Count - 1; i >= 0; i--)
            {
                if ((snacks[i].position - Sow).magnitude >= reach) continue;
                JustEaten.Add(snacks[i].position);
                snacks.RemoveAt(i);
            }
            if (snacks.Count == 0) emptyFor += dt;
            Done = Time >= seconds || emptyFor >= 0.8f || Time > 1f && (Sow - BackDoor).magnitude < 16f;
        }
    }
}
