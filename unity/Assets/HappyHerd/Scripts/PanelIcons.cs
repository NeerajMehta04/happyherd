using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// The drawn icons in the side panels: Resources/Icons, plus the drawn apple (Hunger, Fed) and the effect
    /// heart in red (Life). A missing picture leaves the panel as it was, with its words only.
    /// </summary>
    public static class PanelIcons
    {
        /// <summary>The season icons, in the order of Season.</summary>
        public static readonly string[] Seasons = { "spring", "summer", "autumn", "winter" };
        public static readonly Color HeartTint = Painter.Hex("#E0475A");

        public static Sprite Load(string name) => FromTexture(Resources.Load<Texture2D>("Icons/" + name));
        public static Sprite Apple() => FromTexture(Resources.Load<Texture2D>("Food/apple"));
        public static Sprite Heart() => FromTexture(Resources.Load<Texture2D>("Effects/heart"));

        public static Sprite FromTexture(Texture2D texture) => texture == null ? null :
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);

        /// <summary>What a card shows: a visitor from the waist up, the sow, or a picture of a place ("farm-truck").</summary>
        public static Sprite Portrait(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var place = Resources.Load<Texture2D>("Places/" + name);
            if (place != null) return FromTexture(place);
            return Upper(Resources.Load<Texture2D>("Characters/" + name), name.StartsWith("sow") ? 0.24f : name == "news-crew" ? 0f : 0.36f);
        }

        /// <summary>The whole sow in one of her moods.</summary>
        public static Sprite Sow(string mood) => FromTexture(Resources.Load<Texture2D>("Characters/sow-" + mood));

        /// <summary>The head of a freed pig in her own coat, or of any pig for <c>null</c>.</summary>
        public static Sprite PigHead(string name)
        {
            string key = name ?? "";
            if (heads.TryGetValue(key, out var head) && head != null) return head;
            return heads[key] = Upper(name != null ? PigCoats.Painted(name) : Resources.Load<Texture2D>("Characters/sow-calm"), 0.27f, 0.87f);
        }

        static readonly Dictionary<string, Sprite> heads = new Dictionary<string, Sprite>();

        /// <summary>A picture without its lowest part.</summary>
        static Sprite Upper(Texture2D texture, float cut, float width = 1f) => texture == null ? null :
            Sprite.Create(texture, new Rect(0, texture.height * cut, texture.width * width, texture.height * (1f - cut)), new Vector2(0.5f, 0.5f), 100f);

        /// <summary>An icon in a square <paramref name="size"/> wide at (x, y) of the panel, keeping its shape.</summary>
        public static Image Place(Transform parent, Sprite icon, float x, float y, float size, Color tint) =>
            Place(parent, icon, x, y, size, size, tint);

        /// <summary>A picture in a box at (x, y) of the panel, keeping its shape and lying against the box's left side.</summary>
        public static Image Place(Transform parent, Sprite icon, float x, float y, float width, float height, Color tint)
        {
            var node = UiKit.Node("Icon", parent, x, y, width, height);
            var image = node.gameObject.AddComponent<Image>();
            // A wide box is narrowed to the picture, so it lies against the left; a square one keeps it centred.
            if (width > height) node.sizeDelta = new Vector2(Mathf.Min(width, height * icon.rect.width / icon.rect.height), height);
            image.sprite = icon;
            image.preserveAspect = true;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }
    }
}
