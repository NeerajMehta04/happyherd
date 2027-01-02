using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The foot the vet looks after, big enough for a finger, and the four tools. The mud really comes off where the
    /// finger rubs, the stone pops out, each tap takes a bit off a hoof and the file makes it shine. What counts is in
    /// <see cref="Sanctuary.Foot"/>; this only shows it and says what the finger does.
    /// </summary>
    public class FootView : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        // Points of the drawing, in its own 465 by 360 (tools/cut-care.py): where each hoof grows from, and its tip.
        const float Wide = 465f, Tall = 360f;
        static readonly Vector2[] Base = { new Vector2(136.5f, 183.8f), new Vector2(243.8f, 217.5f) }, Tip = { new Vector2(43.5f, 281.3f), new Vector2(136.5f, 318.8f) };
        static readonly Vector2 Stone = new Vector2(136f, 252f);
        /// <summary>How much longer an overgrown hoof is.</summary>
        const float Long = 1.2f, Brush = 44f;

        static readonly Dictionary<Tool, string> Pictures = new Dictionary<Tool, string> { [Tool.Brush] = "Icons/vet-brush", [Tool.Trimmer] = "Icons/vet-trimmer", [Tool.File] = "Icons/vet-file", [Tool.Treat] = "Food/apple-medicine" };

        class ToolPlate
        {
            public Tool tool;
            public Button button;
            public Image icon;
            public Text name;
            public Image tick;
            public float shake;
            public bool lit;
        }

        public Action<Tool> take;
        Sanctuary land;
        Sanctuary.Trim shown;
        RectTransform tools, picture;
        RawImage well, sore;
        RectTransform bar, barFill;
        Image barColour;
        Text barName;
        float barRoom, barShown;
        Tool barTool;
        readonly RectTransform[] hooves = new RectTransform[2];
        readonly RawImage[] hoofArt = new RawImage[2];
        readonly float[] length = { Long, Long };
        Image stone, inHand;
        readonly List<ToolPlate> plates = new List<ToolPlate>();
        readonly List<(RectTransform node, Vector2 way, float spin, float since)> bits = new List<(RectTransform, Vector2, float, float)>();
        float scale, soreAlpha = 1f, stoneGone, loosened, handFor, wiggle;
        Vector2 last;
        Texture2D muddy, skin;
        Color32[] mudPixels;
        bool[] mudMap;
        int mudAll, mudLeft;

        /// <summary>The coat of a pig by her name: the foot is hers.</summary>
        public static Func<string, Color> CoatOf = _ => Color.white;

        /// <param name="foot">Where the foot goes, and <paramref name="bag"/> the tools, each in its own parent.</param>
        public static FootView Make(Transform parent, Rect cover, Rect foot, Transform toolParent, Rect toolCover, Rect bag, Action<Tool> take)
        {
            var node = UiKit.Node("Foot", parent, cover.x, cover.y, cover.width, cover.height);
            UiKit.Box(node, 0, 0, cover.width, cover.height, UiKit.Paper, UiKit.Shape.Plain).raycastTarget = true;
            var view = node.gameObject.AddComponent<FootView>();
            view.take = take;
            var at = foot.position - cover.position;
            var tray = UiKit.Sheet("Tray", node, at.x, at.y, foot.width, foot.height, UiKit.Tray);
            tray.raycastTarget = true;
            view.scale = Mathf.Min((foot.width - 8f) / Wide, (foot.height - 10f) / Tall);
            float w = Wide * view.scale, h = Tall * view.scale;
            view.picture = UiKit.Node("Picture", tray.transform, (foot.width - w) / 2f, 3f, w, h);
            view.well = view.Layer("Well", view.picture);
            for (int i = 0; i < 2; i++)
            {
                // A node turned along the hoof, so that making it longer stretches it that way only.
                var b = Base[i] * view.scale;
                var way = Tip[i] - Base[i];
                float angle = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
                var turned = UiKit.Node("Hoof", view.picture, b.x, b.y, 0, 0);
                turned.localRotation = Quaternion.Euler(0f, 0f, angle);
                var back = UiKit.Node("Back", turned, 0, 0, 0, 0);
                back.localRotation = Quaternion.Euler(0f, 0f, -angle);
                view.hooves[i] = turned;
                view.hoofArt[i] = view.Layer("Art", back, -b.x, -b.y);
                view.hoofArt[i].texture = Resources.Load<Texture2D>("Places/foot-hoof-" + (i + 1));
            }
            // How far she has got with this tool, along the top of the tray, where no finger covers it.
            view.bar = UiKit.Node("How far", tray.transform, 8f, 7f, foot.width - 16f, 27f);
            UiKit.Sheet("Track", view.bar, 0, 0, foot.width - 16f, 27f, UiKit.Track);
            view.barRoom = foot.width - 16f - 8f;
            view.barColour = UiKit.Sheet("Fill", view.bar, 4f, 4f, view.barRoom, 19f, UiKit.Fluid);
            view.barFill = view.barColour.rectTransform;
            view.barName = UiKit.Word(view.bar, 0, 0, foot.width - 16f, 27f, "", 16, Look.Cream, TextAnchor.MiddleCenter, 0f);
            view.sore = view.Layer("Sore", view.picture);
            float side = 78f * view.scale;
            view.stone = PanelIcons.Place(view.picture, PanelIcons.FromTexture(Resources.Load<Texture2D>("Places/foot-stone")), Stone.x * view.scale - side / 2f, Stone.y * view.scale - side / 2f, side, Color.white);
            UiKit.Centre(view.stone.rectTransform);

            view.tools = UiKit.Node("Bag", toolParent, toolCover.x, toolCover.y, toolCover.width, toolCover.height);
            UiKit.Box(view.tools, 0, 0, toolCover.width, toolCover.height, UiKit.Paper, UiKit.Shape.Plain).raycastTarget = true;
            const float gap = 7f;
            float across = (bag.width - gap) / 2f, down = Mathf.Min(124f, (bag.height - gap) / 2f);
            foreach (Tool tool in Enum.GetValues(typeof(Tool)))
            {
                int i = (int)tool;
                var plate = new ToolPlate { tool = tool };
                plate.button = UiKit.Button(view.tools, bag.x - toolCover.x + i % 2 * (across + gap), bag.y - toolCover.y + i / 2 * (down + gap), across, down, "", UiKit.Panel, UiKit.Ink, () => view.take(tool));
                var face = plate.button.targetGraphic.transform;
                float size = Mathf.Min(across - 16f, down - 34f);
                plate.icon = PanelIcons.Place(face, Icon(Pictures[tool]), (across - size) / 2f, 5f, size, Color.white);
                UiKit.Centre(plate.icon.rectTransform);
                plate.name = UiKit.Label(face, 2, down - 30f, across - 4f, 20, NameOf(tool, true), 15, UiKit.Ink, TextAnchor.MiddleCenter, true);
                plate.tick = PanelIcons.Place(face, QuestGameArt.Tick(), across - 33f, 5f, 28f, Color.white);
                plate.tick.enabled = false;
                view.plates.Add(plate);
            }
            view.inHand = PanelIcons.Place(view.picture, Icon(Pictures[Tool.Brush]), 0, 0, 84f, Color.white);
            UiKit.Centre(view.inHand.rectTransform);
            view.Open(false);
            return view;
        }

        static string NameOf(Tool tool, bool sore) => tool == Tool.Treat ? sore ? "Medicine" : "Apple" : tool.ToString();
        static Sprite Icon(string name) => PanelIcons.FromTexture(Resources.Load<Texture2D>(name));

        RawImage Layer(string name, Transform parent, float x = 0f, float y = 0f)
        {
            var layer = UiKit.Node(name, parent, x, y, Wide * scale, Tall * scale).gameObject.AddComponent<RawImage>();
            layer.raycastTarget = false;
            return layer;
        }

        void Open(bool on)
        {
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (tools.gameObject.activeSelf != on) tools.gameObject.SetActive(on);
        }

        void OnDestroy()
        {
            if (muddy != null) Destroy(muddy);
            if (skin != null) Destroy(skin);
        }

        /// <summary>The drawn foot is pink; a red or a black pig has a red or a black one. Hooves, mud and lines stay as they are.</summary>
        public static Color32 Tint(Color32 c, Color coat)
        {
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
            // How much skin it is: redder than grey, and hardly yellower than pink; the lightest skin is a little peachy.
            // The limits lie well away from any shade of the skin, or the squares of the saved picture would show.
            float yellow = -0.07f - 0.06f * Mathf.Clamp01((r - 0.86f) / 0.08f);
            float pink = Mathf.Clamp01((r - 0.62f) / 0.1f) * Mathf.Clamp01((b - g - yellow) / 0.035f) * Mathf.Clamp01((g - 0.26f) / 0.12f) * Mathf.Clamp01((r - g - 0.035f) / 0.035f);
            if (pink <= 0f || coat == Color.white) return c;
            float light = (r * 0.3f + g * 0.5f + b * 0.2f) / 0.76f;
            Color to = coat * Mathf.Lerp(0.62f, 1.06f, Mathf.Clamp01((light - 0.6f) / 0.5f)) + Color.white * 0.05f * light;
            byte B(float from, float there) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Lerp(from, there, pink)) * 255f);
            return new Color32(B(r, to.r), B(g, to.g), B(b, to.b), c.a);
        }

        void Begin(Sanctuary.Trim trim)
        {
            shown = trim;
            var coat = CoatOf(trim.patient.name);
            var clean = Resources.Load<Texture2D>("Places/foot-well");
            var dirty = Resources.Load<Texture2D>("Places/foot-sore");
            if (muddy == null)
            {
                muddy = new Texture2D(dirty.width, dirty.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                skin = new Texture2D(clean.width, clean.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            }
            var a = clean.GetPixels32();
            mudPixels = dirty.GetPixels32();
            mudMap = new bool[mudPixels.Length];
            mudAll = 0;
            for (int i = 0; i < mudPixels.Length; i++)
            {
                Color32 p = a[i], q = mudPixels[i];
                mudMap[i] = q.a > 128 && (p.a < 128 || Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) > 54);
                if (mudMap[i]) mudAll++;
                a[i] = Tint(p, coat);
                mudPixels[i] = Tint(q, coat);
            }
            mudLeft = mudAll;
            skin.SetPixels32(a);
            skin.Apply();
            well.texture = skin;
            soreAlpha = 1f;
            stoneGone = loosened = 0f;
            stone.gameObject.SetActive(trim.stone);
            stone.rectTransform.localScale = Vector3.one;
            stone.rectTransform.localRotation = Quaternion.identity;
            stone.rectTransform.anchoredPosition = new Vector2(Stone.x, -Stone.y) * scale;
            stone.color = Color.white;
            if (!trim.stone) Wipe(Stone, 46f);
            muddy.SetPixels32(mudPixels);
            muddy.Apply();
            sore.texture = muddy;
            sore.color = Color.white;
            length[0] = length[1] = Long;
            foreach (var bit in bits) Destroy(bit.node.gameObject);
            bits.Clear();
            handFor = barShown = 0f;
            barTool = Tool.Brush;
            foreach (var plate in plates)
            {
                plate.shake = 0f;
                plate.lit = false;
                UiKit.Dress(plate.button, UiKit.Panel, UiKit.Ink);
                plate.name.text = NameOf(plate.tool, trim.sore);
                if (plate.tool == Tool.Treat) plate.icon.sprite = Icon(trim.sore ? Pictures[Tool.Treat] : "Food/apple");
                if (Application.isPlaying) UiKit.Feel(plate.button).PopIn(0.05f + (int)plate.tool * 0.05f);
            }
        }

        /// <summary>The mud goes off round a point of the drawing.</summary>
        void Wipe(Vector2 at, float reach)
        {
            int w = (int)Wide, h = (int)Tall;
            for (int y = Mathf.Max(0, (int)(at.y - reach)); y < Mathf.Min(h, at.y + reach); y++)
                for (int x = Mathf.Max(0, (int)(at.x - reach)); x < Mathf.Min(w, at.x + reach); x++)
                {
                    float far = new Vector2(x - at.x, y - at.y).magnitude / reach;
                    if (far >= 1f) continue;
                    int i = (h - 1 - y) * w + x;
                    var c = mudPixels[i];
                    byte left = (byte)(255f * Mathf.Clamp01((far - 0.62f) / 0.38f));
                    if (c.a <= left) continue;
                    c.a = left;
                    mudPixels[i] = c;
                    if (mudMap[i] && left < 128) { mudMap[i] = false; mudLeft--; }
                }
        }

        /// <summary>How far she has got with a tool, 0 to 1. There is no clock: it only ever fills.</summary>
        public static float HowFar(Sanctuary.Trim foot, Tool tool, float loosened = 0f)
        {
            if (foot.step > (int)tool) return 1f;
            switch (tool)
            {
                case Tool.Brush:
                    float clean = Mathf.Clamp01((1f - foot.mud) / (1f - Sanctuary.CleanEnough));
                    return foot.sore ? clean * 0.75f + (foot.stone ? 0.2f * Mathf.Clamp01(loosened) : 0.25f) : clean;
                case Tool.Trimmer: return 1f - (foot.extra[0] + foot.extra[1]) / 2f;
                case Tool.File: return 1f - foot.rough;
                default: return 0f;
            }
        }

        void SyncBar(Sanctuary.Trim foot, float dt)
        {
            if (foot.held is Tool now && now != barTool) { barTool = now; barShown = 0f; }
            // While she works with it, and a moment longer to see it full.
            bool show = barTool != Tool.Treat && (foot.held == barTool || foot.step == (int)barTool + 1 && foot.done < 1.5f);
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            barShown = Mathf.MoveTowards(barShown, HowFar(foot, barTool, loosened / StoneRub), dt * 1.8f);
            bool full = barShown >= 0.999f;
            barFill.gameObject.SetActive(barShown > 0.005f);
            barFill.sizeDelta = new Vector2(Mathf.Max(12f, barRoom * barShown), barFill.sizeDelta.y);
            barColour.color = Color.Lerp(Painter.Hex("#F5A623"), Painter.Hex("#5CB531"), barShown);
            string word = barTool == Tool.Brush ? "Clean" : barTool == Tool.Trimmer ? "Trimmed" : "Smooth";
            word = full ? word + "!" : $"{word} {Mathf.FloorToInt(barShown * 100f)}%";
            if (barName.text != word) barName.text = word;
        }

        /// <summary>How far the brush must rub beside the stone before it comes out.</summary>
        const float StoneRub = 170f;

        public void Answer(Tool tool, bool right)
        {
            if (!right) plates[(int)tool].shake = 0.5f;
            handFor = 0f;
        }

        public void Sync(Sanctuary land, float dt)
        {
            this.land = land;
            var foot = land.Foot;
            if (foot == null) { shown = null; Open(false); return; }
            Open(true);
            if (foot != shown) Begin(foot);

            soreAlpha = Mathf.MoveTowards(soreAlpha, foot.mud > 0f ? 1f : 0f, dt * 2.2f);
            sore.color = new Color(1f, 1f, 1f, soreAlpha);
            for (int i = 0; i < 2; i++)
            {
                length[i] = Mathf.MoveTowards(length[i], Mathf.Lerp(1f, Long, foot.extra[i]), dt * 1.4f);
                hooves[i].localScale = new Vector3(length[i], 1f, 1f);
                float dull = foot.step > 1 ? Mathf.Lerp(1f, 0.84f, foot.rough) : foot.step == 1 ? 0.9f : 0.84f;
                hoofArt[i].color = new Color(dull, dull, dull, 1f);
            }
            if (!foot.stone && stone.gameObject.activeSelf)
            {
                // Out it pops, in a bow, and away.
                stoneGone += dt;
                stone.rectTransform.anchoredPosition = new Vector2(Stone.x - 190f * stoneGone, -Stone.y + 420f * stoneGone - 760f * stoneGone * stoneGone) * scale;
                stone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 620f * stoneGone);
                stone.color = new Color(1f, 1f, 1f, Mathf.Clamp01((0.8f - stoneGone) / 0.2f));
                if (stoneGone > 0.8f) stone.gameObject.SetActive(false);
            }
            else if (foot.stone) stone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, loosened > 0f || foot.mud <= 0f ? 8f * Mathf.Sin(Time.time * 16f) : 0f);

            foreach (var plate in plates)
            {
                bool lit = foot.held == plate.tool, used = (int)plate.tool < foot.step;
                if (lit != plate.lit) { plate.lit = lit; UiKit.Dress(plate.button, lit ? UiKit.Go : UiKit.Panel, UiKit.Ink); }
                plate.shake = Mathf.Max(0f, plate.shake - dt);
                plate.icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(plate.shake * 40f) * Mathf.Min(1f, plate.shake * 4f));
                plate.icon.color = new Color(1f, 1f, 1f, used ? 0.3f : 1f);
                plate.tick.enabled = used;
                plate.name.color = used ? new Color(UiKit.Dim.r, UiKit.Dim.g, UiKit.Dim.b, 0.5f) : UiKit.Ink;
            }

            SyncBar(foot, dt);

            // What is in the hand shows where it is wanted until the finger comes down.
            handFor += dt;
            inHand.gameObject.SetActive(foot.held != null);
            inHand.transform.SetAsLastSibling();
            if (foot.held is Tool held)
            {
                var icon = plates[(int)held].icon.sprite;
                if (inHand.sprite != icon) inHand.sprite = icon;
                wiggle = Mathf.MoveTowards(wiggle, 0f, dt * 3f);
                if (!down)
                {
                    var want = held == Tool.Brush ? foot.stone && foot.mud <= 0f ? Stone : new Vector2(190f, 270f) : held == Tool.Trimmer ? Tip[foot.extra[0] > 0f ? 0 : 1] + new Vector2(20f, -10f) : new Vector2(165f, 285f);
                    last = Vector2.Lerp(last, want + new Vector2(held == Tool.Trimmer ? 0f : 42f * Mathf.Sin(handFor * 2.6f), 0f), Mathf.Min(1f, dt * 7f));
                }
                inHand.rectTransform.anchoredPosition = new Vector2(last.x * scale + 26f, -last.y * scale + 22f);
                inHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f * wiggle * Mathf.Sin(Time.time * 30f));
                inHand.color = new Color(1f, 1f, 1f, down ? 1f : 0.82f);
            }

            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var (node, way, spin, since) = bits[i];
                since += dt;
                if (since > 0.7f) { Destroy(node.gameObject); bits.RemoveAt(i); continue; }
                bits[i] = (node, way, spin, since);
                node.anchoredPosition += (way + new Vector2(0f, -520f * since)) * dt;
                node.localRotation = Quaternion.Euler(0f, 0f, spin * since);
            }
        }

        // ---- The finger ----

        bool down;

        Vector2 At(PointerEventData finger)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(picture, finger.position, finger.pressEventCamera, out var at);
            var corner = picture.rect;
            return new Vector2(at.x - corner.xMin, corner.yMax - at.y) / scale;
        }

        public void OnInitializePotentialDrag(PointerEventData finger) => finger.useDragThreshold = false;
        public void OnPointerUp(PointerEventData _) => down = false;
        void OnDisable() => down = false;

        public void OnPointerDown(PointerEventData finger)
        {
            if (land?.Foot == null) return;
            down = true;
            var at = At(finger);
            last = at;
            if (land.Foot.held == Tool.Trimmer) Cut(at);
            else Rub(at, at);
        }

        public void OnDrag(PointerEventData finger)
        {
            if (land?.Foot == null || !down) return;
            var at = At(finger);
            if (land.Foot.held != Tool.Trimmer) Rub(last, at);
            last = at;
        }

        void Rub(Vector2 from, Vector2 to)
        {
            var foot = land.Foot;
            float far = (to - from).magnitude;
            wiggle = 1f;
            if (foot.held == Tool.Brush)
            {
                if (foot.stone && (to - Stone).magnitude < 64f && (loosened += far) > StoneRub)
                {
                    Wipe(Stone, 46f);
                    land.Loosen();
                }
                int steps = 1 + (int)(far / 16f);
                for (int i = 1; i <= steps; i++) Wipe(Vector2.Lerp(from, to, i / (float)steps), Brush);
                muddy.SetPixels32(mudPixels);
                muddy.Apply();
                land.Brushed(mudLeft / Mathf.Max(1f, mudAll));
            }
            else if (foot.held == Tool.File && to.y > 165f && to.y < 345f && to.x < 330f)
            {
                land.Filed(far / 900f);
                if (far > 6f && bits.Count < 14) Bit(to, 4f, Painter.Hex("#FFF6DF"));
            }
        }

        void Cut(Vector2 at)
        {
            int near = 0;
            float best = 110f;
            for (int i = 0; i < 2; i++)
            {
                float far = (Vector2.Lerp(Base[i], Tip[i], 0.65f) - at).magnitude;
                if (far < best) { best = far; near = i; }
            }
            if (best >= 110f) return;
            // A finger on a hoof that is short already means the other one.
            if (!land.Snip(near) && !land.Snip(1 - near)) return;
            wiggle = 1f;
            for (int i = 0; i < 3; i++) Bit(Tip[near], 9f - i * 2f, Painter.Hex("#8A6340"));
        }

        void Bit(Vector2 at, float size, Color shade)
        {
            var bit = UiKit.Box(picture, at.x * scale, at.y * scale, size, size * 0.7f, shade, UiKit.Shape.Plain);
            bit.raycastTarget = false;
            UiKit.Centre(bit.rectTransform);
            bits.Add((bit.rectTransform, new Vector2(UnityEngine.Random.Range(-90f, 60f), UnityEngine.Random.Range(40f, 130f)), UnityEngine.Random.Range(-700f, 700f), 0f));
        }
    }
}
