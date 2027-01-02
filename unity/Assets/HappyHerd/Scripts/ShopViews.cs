using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The Town's street: each shop's front with the parcels left on its counter, its SOLD OUT and CLOSED signs, its
    /// door, whoever serves behind the counter, the farm's van that brings more, and the people out shopping.
    /// </summary>
    public class ShopViews : MonoBehaviour
    {
        /// <summary>A front is a little wider than its house; its picture's lower 264 of 328 rows are the shop, the rest its sign.</summary>
        const float FrontWidth = Shop.Wide * 24f + 6f, PictureWide = 484f;
        const float ShopperHeight = 44f, VanSeconds = 2.6f, VanWidth = 88f;

        class View
        {
            public Shop shop;
            public ShopSettings settings;
            public GameObject root;
            public SpriteRenderer front, doorway, sign, seller, handed, heart, light, circle, van, vanShadow;
            public Sprite shut, open, smiling, cross;
            public SpriteRenderer snow;
            public SpriteRenderer[] parcels, dots;
            public int shown = -1;
            public float pop, ajar, signAge, looksOut, glow, vanGone = 99f;
            public float sellerAt = CounterWork.Middle;
            public ShopState last;
            public bool butcherOut;
        }

        class PersonView
        {
            public GameObject root;
            public SpriteRenderer body, parcel, heart;
            public Transform shadow;
            public Vector2 last;
            public float step;
            public bool right;
        }

        float fieldSize, ppu;
        HerdSim shownSim;
        int shownPlace = -1;
        readonly List<View> views = new List<View>();
        readonly Dictionary<Townsperson, PersonView> people = new Dictionary<Townsperson, PersonView>();
        List<Sprite> looks = new List<Sprite>(), kindLooks = new List<Sprite>();
        Sprite parcel, carried, soldOut, closed, doorway, ownerFace, bag, heart, vanPicture, shadow, dot;

        /// <summary>The dots over a shop: how far apart, how high over the street, and over the light of the night so that they are always clear.</summary>
        const float DotStep = 13f, DotsUp = 77f;
        const int DotOrder = 48;

        public void Init(float size)
        {
            fieldSize = size;
            ppu = HappyHerdGame.PixelsPerUnit;
            looks = Looks("shopper-");
            kindLooks = Looks("shopper-kind-");
            if (kindLooks.Count == 0) kindLooks = looks;
            parcel = Piece("parcel", 9.4f);   // low enough to see a face over them
            carried = Piece("parcel", 8.6f);
            soldOut = Piece("soldout", 42f);
            closed = Piece("closed", 42f);
            doorway = Piece("doorway", 18f);
            bag = Piece("green-bag", 8.4f);
            ownerFace = OwnerFace(18f);
            var love = Resources.Load<Texture2D>("Effects/heart");
            if (love != null) heart = Sprite.Create(love, new Rect(0, 0, love.width, love.height), new Vector2(0.5f, 0.5f), love.width * ppu / 9f);
            vanPicture = GetawayArt.Drawn("farmer-pickup", VanWidth, ppu);
            shadow = PlaceholderArt.Shadow(11, 3.5f, ppu);
            var p = new Painter(new Rect(-7, -7, 14, 14));
            p.Circle(0, 0, 6f, Painter.Hex("#4A2A20"));
            p.Circle(0, 0, 4.2f, Color.white);
            dot = p.ToSprite(ppu);
        }

        /// <summary>The drawn customers of one group: "shopper-" buy at the butchers', "shopper-kind-" at the green shop.</summary>
        public static List<Sprite> Looks(string group)
        {
            var found = new List<Sprite>();
            for (int i = 1; CharacterArt.Load(group + i, ShopperHeight, 14f) is Sprite look; i++) found.Add(look);
            return found;
        }

        Sprite Piece(string name, float width, float foot = 0.5f)
        {
            var texture = Resources.Load<Texture2D>("Places/town-" + name);
            return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, foot), texture.width * ppu / width);
        }

        /// <summary>The green shop's owner, head and shoulders, standing on the bottom of the picture.</summary>
        public static Sprite OwnerFace(float width)
        {
            var texture = Resources.Load<Texture2D>("Characters/green-owner");
            if (texture == null) return null;
            float from = texture.height * 0.37f;
            return Sprite.Create(texture, new Rect(0, from, texture.width, texture.height - from), new Vector2(0.5f, 0f), texture.width * HappyHerdGame.PixelsPerUnit / width);
        }

        /// <summary>
        /// A butcher as he serves, smiling, his hands held out over the counter; each shop has its own man
        /// (Characters/butcher-(key)-serving), who wears a green apron once his shop has turned.
        /// </summary>
        public static Sprite SellerFace(string key, float width)
        {
            var texture = Resources.Load<Texture2D>($"Characters/butcher-{key}-serving") ?? Resources.Load<Texture2D>("Characters/butcher-serving");
            if (texture == null) return CrossFace(key, width * 0.92f);
            float from = texture.height * 0.1f;
            return Sprite.Create(texture, new Rect(0, from, texture.width, texture.height - from), new Vector2(0.5f, 0f), texture.width * HappyHerdGame.PixelsPerUnit / width);
        }

        /// <summary>The butcher behind his counter once all is sold, about to come out: head and shoulders, without the cleaver.</summary>
        public static Sprite CrossFace(string key, float width)
        {
            var texture = Resources.Load<Texture2D>("Characters/butcher-" + key) ?? Resources.Load<Texture2D>("Characters/butcher");
            if (texture == null) return null;
            float left = texture.width * 0.035f, wide = texture.width * 0.69f, from = texture.height * 0.44f;
            return Sprite.Create(texture, new Rect(left, from, wide, texture.height - from), new Vector2(0.5f, 0f), wide * HappyHerdGame.PixelsPerUnit / width);
        }

        /// <summary>
        /// Where a customer holds what they bought, from the middle of their picture as it is drawn (facing right, y up);
        /// this is the open hand of each drawn person, and what they carry stands on it.
        /// </summary>
        static Vector2 Hand(bool kind, int look) => kind
            ? look == 0 ? new Vector2(10.5f, 0.5f) : new Vector2(10.5f, 3.5f)
            : look == 0 ? new Vector2(-9f, -1f) : look == 1 ? new Vector2(10f, 0.5f) : look == 2 ? new Vector2(10.5f, 3.5f) : new Vector2(10.8f, 2f);

        Vector3 At(Vector2 field) => HappyHerdGame.ToWorld(field, fieldSize);

        SpriteRenderer Make(string name, Sprite sprite, int order, Transform parent, Vector2 at)
        {
            var t = HappyHerdGame.Make(name, sprite, order, parent);
            t.position = At(at);
            return t.GetComponent<SpriteRenderer>();
        }

        public void Clear()
        {
            foreach (var view in views) Destroy(view.root);
            views.Clear();
            foreach (var person in people.Values) Destroy(person.root);
            people.Clear();
        }

        /// <summary>A shop's front. The street is at row 328 of its 484 columns; an open door may reach out below that.</summary>
        Sprite Front(string key)
        {
            var texture = Resources.Load<Texture2D>("Places/town-shop-" + key);
            return texture == null ? null : Piece("shop-" + key, FrontWidth, Mathf.Max(0f, 1f - texture.width * 328f / PictureWide / texture.height));
        }

        View Build(Shop shop)
        {
            var view = new View { shop = shop, settings = shop.settings, root = new GameObject(shop.settings.name), last = shop.state };
            var parent = view.root.transform;
            parent.SetParent(transform, false);
            view.shut = Front(shop.settings.key) ?? Piece("shopfront", FrontWidth, 0f);
            view.open = Front(shop.settings.key + "-open") ?? view.shut;
            float middle = shop.corner.x + shop.width / 2f;
            view.front = Make("Front", view.shut, 1, parent, new Vector2(middle, shop.front + 2f));
            var lying = Front((shop.settings.turned ? shop.settings.key.Replace("-green", "") : shop.settings.key) + "-snow");
            view.snow = Make("Snow", lying, 2, parent, new Vector2(middle, shop.front + 2f));
            view.doorway = Make("Doorway", Piece("doorway-" + shop.settings.key, 115.8f * FrontWidth / PictureWide) ?? doorway, 2, parent, new Vector2(PictureX(shop, 362f), shop.front - 14.1f));
            view.parcels = new SpriteRenderer[shop.settings.plant ? 0 : Mathf.Max(0, shop.parcels)];
            for (int i = 0; i < view.parcels.Length; i++)
                view.parcels[i] = Make("Parcel", parcel, 3, parent, ParcelAt(shop, i, view.parcels.Length));
            view.dots = new SpriteRenderer[view.parcels.Length];
            for (int i = 0; i < view.dots.Length; i++) view.dots[i] = Make("Dot", dot, DotOrder, parent, DotAt(shop, i, view.dots.Length));
            view.sign = Make("Sign", soldOut, 4, parent, new Vector2(PictureX(shop, 180f), shop.front - 21f));
            bool plant = shop.settings.plant;
            view.smiling = plant && !shop.settings.turned ? ownerFace : SellerFace(shop.settings.key, 20f);
            view.cross = plant ? null : CrossFace(shop.settings.key, 18.5f);
            view.seller = Make(plant ? "Owner" : "Butcher Serving", view.smiling, 2, parent, new Vector2(PictureX(shop, CounterWork.Middle), shop.front - 13f));
            view.handed = Make("Handed Over", plant ? bag : parcel, 7, parent, Vector2.zero);
            view.handed.enabled = false;
            view.heart = Make("Heart", heart, 5, parent, Vector2.zero);
            view.heart.color = new Color(0.93f, 0.25f, 0.33f);
            view.heart.enabled = false;
            view.light = Make("Door Light", PlaceArt.BarnLight(ppu), 2, parent, shop.Door + new Vector2(0f, 6f));
            view.circle = Make("Doorstep", QuestViews.ReachSprite(20f), 5, parent, shop.Door + new Vector2(0f, 6f));
            view.van = Make("Van", vanPicture, 10, parent, Vector2.zero);
            view.vanShadow = Make("Van Shadow", PlaceholderArt.Shadow(VanWidth * 0.44f, 5f, ppu, 0.26f), 4, parent, Vector2.zero);
            return view;
        }

        /// <summary>A column of the front's picture, in field pixels.</summary>
        static float PictureX(Shop shop, float column) => shop.corner.x + shop.width / 2f + (column / PictureWide - 0.5f) * FrontWidth;

        static Vector2 ParcelAt(Shop shop, int i, int of) =>
            new Vector2(PictureX(shop, ParcelColumn(i, of)), shop.front - 17f);
        static Vector2 DotAt(Shop shop, int i, int of) => new Vector2(shop.corner.x + shop.width / 2f + (i - (of - 1) / 2f) * DotStep, shop.front - DotsUp);
        /// <summary>A dot's colour by how many parcels are left: gold, amber at two, red at the last.</summary>
        public static Color DotColour(int left) => Painter.Hex(left > 2 ? "#FFE08A" : left == 2 ? "#FF9A2E" : "#FF4B36");

        /// <summary>
        /// The counter's clock, easy to read from across the street: a dot for each parcel still to sell. The ones sold are
        /// dark, the last one is red and hops, and there are none while the shop is shut.
        /// </summary>
        void SyncDots(View view, HerdSim sim)
        {
            var shop = view.shop;
            bool open = shop.state == ShopState.Open && sim.Room == null;
            for (int i = 0; i < view.dots.Length; i++)
            {
                var one = view.dots[i];
                one.enabled = open;
                if (!open) continue;
                bool left = i < shop.parcels, last = left && shop.parcels == 1;
                var at = DotAt(shop, i, view.dots.Length);
                // She is never hidden by them.
                float clear = Mathf.Clamp01(((sim.PlayerPosition - at).magnitude - 16f) / 14f);
                var colour = left ? DotColour(shop.parcels) : new Color(0.45f, 0.36f, 0.32f);
                colour.a = Mathf.Lerp(0.25f, left ? 1f : 0.75f, clear);
                one.color = colour;
                one.transform.position = At(at - new Vector2(0f, last ? Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 4f : 0f));
                one.transform.localScale = Vector3.one * (left ? last ? 1.25f : 1f : 0.72f);
            }
        }

        static float ParcelColumn(int i, int of) => 80f + (i + 0.5f) * 202f / Mathf.Max(1, of);

        /// <summary>How snowy it is, 0 to 1: it lies on the signs and the awnings.</summary>
        public float Snow;

        public void Sync(HerdSim sim, float dt)
        {
            if (sim != shownSim || sim.PlaceIndex != shownPlace)
            {
                Clear();
                shownSim = sim;
                shownPlace = sim.PlaceIndex;
                foreach (var shop in sim.Shops) views.Add(Build(shop));
            }
            if (views.Count == 0) return;
            for (int i = 0; i < views.Count; i++)
            {
                // It has turned green: a new front, and someone in a green apron.
                if (views[i].settings != views[i].shop.settings) { Destroy(views[i].root); views[i] = Build(views[i].shop); }
                SyncShop(views[i], sim, dt);
            }
            SyncPeople(sim, dt);
        }

        void SyncShop(View view, HerdSim sim, float dt)
        {
            var shop = view.shop;
            // The counter: a parcel hops as it is put down, and the last one trembles.
            if (view.shown != shop.parcels) { view.pop = shop.parcels > view.shown ? 1f : 0f; view.shown = shop.parcels; }
            view.pop = Mathf.Max(0f, view.pop - dt * 2f);
            for (int i = 0; i < view.parcels.Length; i++)
            {
                view.parcels[i].enabled = i < shop.parcels;
                float hop = view.pop > 0f ? Mathf.Sin(view.pop * Mathf.PI) * 4f : shop.parcels == 1 ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 1.6f : 0f;
                view.parcels[i].transform.position = At(ParcelAt(shop, i, view.parcels.Length) - new Vector2(0f, hop));
            }

            // SOLD OUT drops down and swings; CLOSED once its butcher is back with nothing.
            if (shop.state != view.last) { view.last = shop.state; view.signAge = 0f; if (shop.state == ShopState.Open) view.vanGone = 0f; }
            view.signAge += dt;
            view.sign.enabled = !shop.settings.plant && shop.state != ShopState.Open;
            view.sign.sprite = shop.state == ShopState.SoldOut ? soldOut : closed;
            view.sign.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(view.signAge * 9f) * 14f * Mathf.Exp(-view.signAge * 1.6f));
            view.sign.transform.localScale = Vector3.one * ButtonFeel.Back(Mathf.Clamp01(view.signAge / 0.3f));

            // The door stands open for a moment as its butcher comes out or goes back in.
            bool isOut = shop.butcher != null;
            if (isOut != view.butcherOut) { view.butcherOut = isOut; view.ajar = 1.1f; }
            view.ajar = Mathf.Max(0f, view.ajar - dt);
            view.doorway.enabled = !shop.settings.plant && (view.ajar > 0f || shop.state == ShopState.SoldOut && !isOut && shop.stepOutIn < 0.6f);

            view.front.sprite = shop.DoorOpen ? view.open : view.shut;
            view.glow = Mathf.MoveTowards(view.glow, shop.DoorOpen ? 1f : 0f, dt * 3f);
            view.light.enabled = view.circle.enabled = view.glow > 0f;
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * (shop.doorLeft < 2f ? 9f : 3f));   // hurry, it is about to shut
            view.light.color = new Color(1f, 1f, 1f, view.glow * (0.75f + 0.25f * breath));
            view.circle.color = new Color(1f, 0.76f, 0.2f, view.glow * (0.7f + 0.3f * breath));

            view.snow.enabled = Snow > 0f;
            view.snow.color = new Color(1f, 1f, 1f, Snow);
            SyncDots(view, sim);
            SyncSeller(view, sim, dt);
            SyncVan(view, dt);
        }

        /// <summary>
        /// Whoever serves: walks along behind the counter to a parcel, brings it to the first in the queue and holds it
        /// out, and tidies the shelves when nobody waits. A butcher goes to his door once all is sold. The green shop's
        /// owner stops serving to look out for her, at the end by the door and with a heart.
        /// </summary>
        void SyncSeller(View view, HerdSim sim, float dt)
        {
            var shop = view.shop;
            bool plant = shop.settings.plant, looksOut = plant && (shop.looking || shop.DoorOpen);
            Townsperson customer = null;
            if (shop.state == ShopState.Open)
                foreach (var person in sim.Townspeople) if (person.shop == shop && person.place == 0) customer = person;

            int last = shop.parcels - 1;
            float goods = plant || last < 0 ? 100f : ParcelColumn(last, view.parcels.Length);
            // Beside the customer, not behind their head, so the parcel is seen changing hands.
            float buyer = (shop.Counter.x - shop.corner.x - shop.width / 2f) / FrontWidth * PictureWide + PictureWide / 2f, till = buyer + 105f;
            float served = customer == null || customer.walking ? 0f : sim.Served(customer);
            var work = looksOut ? new CounterWork { column = CounterWork.To }
                : shop.state == ShopState.SoldOut ? new CounterWork { column = CounterWork.To }
                : customer != null ? CounterWork.Serving(served, goods, till)
                : new CounterWork { column = CounterWork.Pottering(Time.time + shop.corner.x) };

            // The green shop's owner stays to the right of the baskets on the counter.
            float to = Mathf.Clamp(work.column, plant ? CounterWork.PastBaskets : CounterWork.From, CounterWork.To), before = view.sellerAt;
            view.sellerAt = Mathf.MoveTowards(before, to, dt * (customer != null || looksOut || shop.state == ShopState.SoldOut ? 260f : 90f));
            float moved = view.sellerAt - before;
            if (Mathf.Abs(moved) > 0.01f) view.seller.flipX = moved < 0f;
            else if (customer != null) view.seller.flipX = served > 0.7f;   // to the customer
            else if (looksOut) view.seller.flipX = false;

            if (!plant) view.seller.sprite = shop.state == ShopState.SoldOut ? view.cross : view.smiling;   // his smile goes with the last parcel
            bool isOut = shop.butcher != null;
            view.seller.enabled = plant || !isOut && !(shop.state == ShopState.SoldOut && shop.stepOutIn < 0.6f);
            view.looksOut = Mathf.MoveTowards(view.looksOut, looksOut ? 1f : 0f, dt * 5f);
            // A bob with each step; a small nod as the parcel changes hands; the owner stretches up to look out.
            float bob = Mathf.Abs(moved) > 0.01f ? Mathf.Abs(Mathf.Sin(view.sellerAt * 0.11f)) * 1.6f : 0f;
            view.seller.transform.position = At(new Vector2(PictureX(shop, view.sellerAt), shop.front - 13.6f - bob));
            float nod = Mathf.Sin(work.givesOut * Mathf.PI) * 0.08f, breath = 0.02f * Mathf.Sin(Time.time * 2.4f + shop.corner.x);
            view.seller.transform.localScale = new Vector3(1f + nod * 0.5f, 1f - nod + breath + 0.12f * view.looksOut, 1f);

            view.handed.enabled = work.holds && view.seller.enabled;
            if (view.handed.enabled)
            {
                float x = PictureX(shop, view.sellerAt) + (view.seller.flipX ? -1f : 1f) * (8f + work.givesOut);
                view.handed.transform.position = At(new Vector2(x, shop.front - 15.5f - 2.5f * work.lift + 7f * work.givesOut));
                if (!plant) view.parcels[last].enabled = false;   // it is in his hands
            }
            view.heart.enabled = heart != null && view.looksOut > 0f;
            view.heart.transform.position = At(new Vector2(PictureX(shop, view.sellerAt) - 13f, shop.front - 27f - Mathf.Sin(Time.time * 3f)));
            view.heart.transform.localScale = Vector3.one * view.looksOut * (1f + 0.1f * Mathf.Sin(Time.time * 6f));
        }

        /// <summary>The farm's van comes along the street from the left, stops at the counter and drives on.</summary>
        void SyncVan(View view, float dt)
        {
            var shop = view.shop;
            view.vanGone += dt;
            bool coming = shop.state == ShopState.Shut && shop.deliveryIn < VanSeconds, going = view.vanGone < VanSeconds + 0.8f && shop.state == ShopState.Open;
            view.van.enabled = view.vanShadow.enabled = vanPicture != null && (coming || going);
            if (!view.van.enabled) return;
            float stop = shop.Counter.x + 10f, from = 40f, to = fieldSize - 40f, x, t;
            if (coming)
            {
                t = 1f - shop.deliveryIn / VanSeconds;
                x = Mathf.Lerp(from, stop, 1f - (1f - t) * (1f - t));
            }
            else
            {
                t = Mathf.Clamp01((view.vanGone - 0.8f) / VanSeconds);
                x = Mathf.Lerp(stop, to, t * t);
            }
            float seen = Mathf.Clamp01(Mathf.Min((x - from) / 24f, (to - x) / 24f) + (coming && t > 0.2f || going && t < 0.5f ? 1f : 0f));
            float half = view.van.bounds.size.y * ppu / 2f, y = shop.front + 46f;
            view.van.transform.position = At(new Vector2(x, y - half - Mathf.Abs(Mathf.Sin(x * 0.12f)) * 1.2f));
            view.vanShadow.transform.position = At(new Vector2(x, y - 2f));
            view.van.color = view.vanShadow.color = new Color(1f, 1f, 1f, seen);
        }

        void SyncPeople(HerdSim sim, float dt)
        {
            var alive = new HashSet<Townsperson>(sim.Townspeople);
            var gone = new List<Townsperson>();
            foreach (var key in people.Keys) if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { Destroy(people[key].root); people.Remove(key); }
            if (looks.Count == 0) return;
            var listener = sim.BlastCooldown <= 0f ? sim.Listener : null;

            foreach (var person in sim.Townspeople)
            {
                if (!people.TryGetValue(person, out var view))
                {
                    var group = person.Kind ? kindLooks : looks;
                    view = new PersonView { root = new GameObject("Shopper"), last = person.position };
                    view.root.transform.SetParent(transform, false);
                    view.shadow = HappyHerdGame.Make("Shadow", shadow, 5, view.root.transform);
                    view.body = HappyHerdGame.Make("Body", group[person.look % group.Count], 6, view.root.transform).GetComponent<SpriteRenderer>();
                    view.parcel = HappyHerdGame.Make("Bought", carried, 7, view.body.transform).GetComponent<SpriteRenderer>();
                    view.heart = HappyHerdGame.Make("Heart", heart, 9, view.root.transform).GetComponent<SpriteRenderer>();
                    people[person] = view;
                }
                var moved = person.position - view.last;
                view.last = person.position;
                view.step = CharacterArt.Step(view.step, moved.magnitude, Time.deltaTime);
                if (Mathf.Abs(moved.x) > 0.05f) view.right = moved.x > 0f;
                var pose = CharacterArt.Gait(view.step, Time.time + person.look);
                view.body.transform.position = At(person.position - new Vector2(0f, pose.lift));
                view.body.transform.localScale = new Vector3(pose.scaleX, pose.scaleY, 1f);
                view.body.flipX = !view.right;
                view.shadow.position = At(person.position + new Vector2(0f, 13f));
                // They come round the corner and go round it again: fading in and out at the end of the street.
                float seen = Mathf.Clamp01(person.age / 0.5f);
                if (person.place < 0) seen = Mathf.Min(seen, Mathf.Clamp01((person.home - person.position).magnitude / 22f));
                view.body.color = new Color(1f, 1f, 1f, seen);
                // A pale heart over whoever would listen to her now; a red one once she has changed their mind.
                bool would = person == listener;
                view.heart.enabled = heart != null && (would || person.wonOver);
                float beat = Mathf.Sin(Time.time * 6f);
                view.heart.color = person.wonOver ? new Color(0.93f, 0.25f, 0.33f, seen) : new Color(1f, 0.92f, 0.9f, 0.75f + 0.25f * beat);
                view.heart.transform.position = At(person.position - new Vector2(0f, 35f + 1.5f * beat));
                view.heart.transform.localScale = Vector3.one * (would ? 1.3f : person.listens > 0f ? 1.7f : 1f);
                if (person.listens > 0f) view.right = sim.PlayerPosition.x > person.position.x;   // they look at her
                view.parcel.sprite = person.shop.settings.plant ? bag : carried;
                view.parcel.enabled = person.carries && view.parcel.sprite != null;
                if (view.parcel.enabled)
                {
                    var hand = Hand(person.Kind, person.look % (person.Kind ? kindLooks : looks).Count);
                    float half = view.parcel.sprite.bounds.size.y / 2f;
                    view.parcel.transform.localPosition = new Vector3((view.right ? 1f : -1f) * hand.x / ppu, hand.y / ppu + half, 0f);
                }
                view.parcel.color = view.body.color;
            }
        }
    }

    /// <summary>What the person behind a counter is doing, in columns of the shop front's picture.</summary>
    public struct CounterWork
    {
        /// <summary>The ends of the counter, as far as they walk, and its middle.</summary>
        public const float From = 122f, To = 246f, Middle = 184f;
        /// <summary>Where the baskets on the green shop's counter end.</summary>
        public const float PastBaskets = 228f;

        public float column;
        /// <summary>They have the parcel in their hands, lifted this far (0-1) and held out to the customer this far (0-1).</summary>
        public bool holds;
        public float lift, givesOut;

        /// <summary>How far along they are with a customer who has been served for this share of the time (0-1).</summary>
        public static CounterWork Serving(float served, float goods, float till)
        {
            const float Take = 0.25f, Bring = 0.7f;
            return new CounterWork
            {
                column = served < Take ? goods : Mathf.Lerp(goods, till, Mathf.SmoothStep(0f, 1f, (served - Take) / (Bring - Take))),
                holds = served >= Take,
                lift = Mathf.Clamp01((served - Take) / 0.15f),
                givesOut = Mathf.Clamp01((served - Bring) / (1f - Bring)),
            };
        }

        /// <summary>Nobody waits: along the shelves and back, stopping at each end.</summary>
        public static float Pottering(float time) => Middle + (To - From) * 0.45f * Mathf.Clamp(Mathf.Sin(time * 0.7f) * 1.6f, -1f, 1f);
    }

    /// <summary>
    /// The green shop's room over the whole field while she is in it: its owner behind the counter, the food laid out for
    /// her, the light at the back door and a bar with the time she has. She herself is the game's own picture, lifted over it.
    /// </summary>
    public class GreenRoomView : MonoBehaviour
    {
        /// <summary>Over everything on the field; she and her shadow are drawn just above the food.</summary>
        public const int Order = 60, SowOrder = 66;
        const float BarWidth = 180f;

        float fieldSize, ppu, age;
        GameObject root;
        GreenRoom shown;
        Transform barFill;
        SpriteRenderer owner, circle;
        System.Func<FoodType, Sprite> picture;
        Sprite shadow;
        readonly Dictionary<GreenRoom.Snack, (Transform body, Transform shadow)> snacks = new Dictionary<GreenRoom.Snack, (Transform, Transform)>();

        public void Init(float size, System.Func<FoodType, Sprite> foodPicture)
        {
            fieldSize = size;
            ppu = HappyHerdGame.PixelsPerUnit;
            picture = foodPicture;
        }

        Transform Make(string name, Sprite sprite, int order, Vector2 at)
        {
            var t = HappyHerdGame.Make(name, sprite, order, root.transform);
            t.position = HappyHerdGame.ToWorld(at, fieldSize);
            return t;
        }

        void Build()
        {
            root = new GameObject("Green Room");
            root.transform.SetParent(transform, false);
            var texture = Resources.Load<Texture2D>("Places/town-green-room");
            var room = texture != null
                ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 1f), texture.width * ppu / fieldSize)
                : Plain();
            Make("Room", room, Order, Vector2.zero);
            owner = Make("Owner", ShopViews.OwnerFace(52f), Order + 1, new Vector2(118f, 151f)).GetComponent<SpriteRenderer>();
            circle = Make("Back Door", QuestViews.ReachSprite(18f), Order + 1, GreenRoom.BackDoor + new Vector2(0f, 10f)).GetComponent<SpriteRenderer>();
            shadow = PlaceholderArt.Shadow(8f, 3f, ppu);
            var corner = new Vector2((fieldSize - BarWidth) / 2f, 8f);
            Make("Time Bar", GetawayArt.BarFrame(BarWidth, ppu), Order + 2, corner);
            barFill = Make("Time Left", GetawayArt.BarFill(BarWidth - 6f, ppu), Order + 3, corner + new Vector2(3f, 3f));
            barFill.GetComponent<SpriteRenderer>().color = Painter.Hex("#3F9D4B");
        }

        Sprite Plain()
        {
            var p = new Painter(new Rect(0, 0, fieldSize, fieldSize));
            p.Rectangle(0, 0, fieldSize, fieldSize, Painter.Hex("#FFF7E6"));
            p.Rectangle(56, 60, 368, 154, Painter.Hex("#DDEFC4"));
            p.Rectangle(56, 214, 368, 206, Painter.Hex("#E9BE82"));
            return p.ToSprite(ppu);
        }

        public void Sync(HerdSim sim, float dt)
        {
            var room = sim.Room;
            if (room == null)
            {
                if (root != null) root.SetActive(false);
                shown = null;
                return;
            }
            if (root == null) Build();
            root.SetActive(true);
            if (room != shown)
            {
                shown = room;
                owner.sprite = room.shop.settings.turned ? ShopViews.SellerFace(room.shop.settings.key, 58f) ?? ShopViews.OwnerFace(52f) : ShopViews.OwnerFace(52f);
                age = 0f;
                foreach (var view in snacks.Values) { Destroy(view.body.gameObject); Destroy(view.shadow.gameObject); }
                snacks.Clear();
                foreach (var snack in room.snacks)
                    snacks[snack] = (Make("Food", picture(snack.type), Order + 3, snack.position), Make("Food Shadow", shadow, Order + 2, snack.position + new Vector2(0f, 12f)));
            }
            age += dt;
            int i = 0;
            foreach (var pair in snacks)
            {
                bool there = room.snacks.Contains(pair.Key);
                pair.Value.body.gameObject.SetActive(there);
                pair.Value.shadow.gameObject.SetActive(there);
                float pop = Mathf.Clamp01((age - 0.05f * i++) / 0.25f);   // laid out one after another
                pair.Value.body.localScale = Vector3.one * (pop <= 0f ? 0f : ButtonFeel.Back(pop));
                pair.Value.body.position = HappyHerdGame.ToWorld(pair.Key.position + new Vector2(0f, Mathf.Sin(Time.time * 2.2f + pair.Key.bobPhase) * 1.6f), fieldSize);
            }
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            circle.color = new Color(1f, 0.76f, 0.2f, 0.6f + 0.4f * breath);
            owner.transform.localScale = new Vector3(1f, 1f + 0.015f * Mathf.Sin(Time.time * 2.4f), 1f);
            barFill.localScale = new Vector3(Mathf.Clamp01(room.Left / room.seconds), 1f, 1f);
        }
    }
}
