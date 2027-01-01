using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>What a pig does when she isn't standing or walking: the drawn poses (Resources/Characters/pig-*.png).</summary>
    public enum PigPose { Asleep, Digging, Swimming, Rolling, Leaping }

    /// <summary>
    /// All the friends in their own coats, small, on one picture (Resources/Places/friends-sheet-*.png): standing, two
    /// steps and a medal with her face for the Friendship Tree. Twenty pigs painted and kept at full size would be too
    /// much for a phone. The editor paints it with every web build (SanctuaryBake); its number comes from the coats in
    /// the QuestBook, so after a change the big pictures are used until it is painted again.
    /// </summary>
    public static class PigSheet
    {
        // Neither sheet may be wider or taller than 2048: Unity would shrink it.
        public const int Cell = 220, Columns = 9, PerPig = 4, Foot = 10, Tall = 200;
        /// <summary>How wide the medal is in its cell.</summary>
        public const int Medal = 200;

        /// <summary>The poses have sheets of their own, as they are wider: the same pixels to a unit. Each sheet holds some of them in turn.</summary>
        public const int PoseWide = 292, PoseColumns = 7;
        public static readonly (string kind, int first, int count)[] PoseSheets = { ("-poses-", 0, 3), ("-plays-", 3, 2) };
        /// <summary>Each pose's picture, how wide and tall it is in pixels beside a standing pig of <see cref="Tall"/>, and where her parts are.</summary>
        public static readonly (string picture, int wide, int tall, PigLayout layout)[] Drawn =
        {
            ("Characters/pig-asleep", 281, 167, PigLayout.Asleep), ("Characters/pig-digging", 290, 193, PigLayout.Digging), ("Characters/pig-swimming", 285, 202, PigLayout.Swimming),
            ("Characters/pig-rolling", 290, 183, PigLayout.Rolling), ("Characters/pig-leaping", 266, 194, PigLayout.Leaping),
        };

        static Texture2D sheet;
        static readonly Texture2D[] poses = new Texture2D[PoseSheets.Length];
        static string loaded;
        static readonly List<string> order = new List<string>();
        static readonly Dictionary<string, Sprite> cut = new Dictionary<string, Sprite>();

        public static string NameOf(IReadOnlyList<Quest> quests)
        {
            var all = new StringBuilder("4");
            foreach (var q in quests)
                all.Append('|').Append(q.id).Append(q.pigName).Append((int)q.pattern).Append((int)q.parts).Append(Hex(q.coat)).Append(Hex(q.marks)).Append(Hex(q.marks2)).Append(Hex(q.partColour)).Append(Hex(q.skin));
            uint hash = 2166136261;
            foreach (char c in all.ToString()) hash = unchecked((hash ^ c) * 16777619);
            return "friends-sheet-" + hash.ToString("x8", CultureInfo.InvariantCulture);
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGBA(c);

        /// <summary>Finds the sheet for this quest book.</summary>
        public static void Use(IReadOnlyList<Quest> quests)
        {
            string name = NameOf(quests);
            if (name == loaded && sheet != null) return;
            loaded = name;
            cut.Clear();
            order.Clear();
            foreach (var quest in quests) order.Add(quest.pigName);
            sheet = Resources.Load<Texture2D>("Places/" + name);
            for (int i = 0; i < poses.Length; i++) poses[i] = Resources.Load<Texture2D>("Places/" + PosesOf(name, i));
        }

        public static string PosesOf(string sheetName, int i) => sheetName.Replace("-sheet-", PoseSheets[i].kind);

        public static bool Ready => sheet != null && System.Array.TrueForAll(poses, p => p != null);

        /// <summary>A friend asleep, digging, swimming, rolling or leaping, at the size of one who stands <paramref name="height"/> units tall.</summary>
        public static Sprite Pose(string name, PigPose pose, float height, float sunk = 0f)
        {
            int pig = order.IndexOf(name);
            int on = System.Array.FindLastIndex(PoseSheets, s => (int)pose >= s.first);
            var page = poses[on];
            if (page == null || pig < 0) return null;
            string key = name + pose + "/" + height + "/" + sunk;
            if (cut.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            int cell = pig * PoseSheets[on].count + (int)pose - PoseSheets[on].first, tall = Drawn[(int)pose].tall, off = Mathf.RoundToInt(tall * sunk);
            return cut[key] = Sprite.Create(page, new Rect(cell % PoseColumns * PoseWide, page.height - (cell / PoseColumns + 1) * Cell + Foot + off, PoseWide, tall - off),
                new Vector2(0.5f, 0f), Tall * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);
        }

        /// <summary>The same pose for the sow, in the drawing's own pink.</summary>
        public static Sprite Hers(PigPose pose, float height, float sunk = 0f)
        {
            string key = "her " + pose + "/" + height + "/" + sunk;
            if (cut.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var (picture, wide, _, _) = Drawn[(int)pose];
            var texture = Resources.Load<Texture2D>(picture);
            if (texture == null) return null;
            int off = Mathf.RoundToInt(texture.height * sunk);
            return cut[key] = Sprite.Create(texture, new Rect(0, off, texture.width, texture.height - off), new Vector2(0.5f, 0f),
                (float)texture.width / wide * Tall * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A pig's picture, <paramref name="height"/> units tall with her feet at its foot: 0 standing, 1 and 2 stepping.</summary>
        /// <param name="sunk">The share of her, from below, that is under water, in mud or in straw.</param>
        public static Sprite Pig(string name, int frame, float height, float sunk = 0f) => Piece(name, frame, height, sunk);

        /// <summary>Her face on a round medal, <paramref name="across"/> units wide.</summary>
        public static Sprite Face(string name, float across) => Piece(name, 3, across, 0f);

        static Sprite Piece(string name, int frame, float height, float sunk)
        {
            int pig = order.IndexOf(name);
            if (sheet == null || pig < 0) return null;
            string key = name + frame + "/" + height + "/" + sunk;
            if (cut.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            int cell = pig * PerPig + frame, x = cell % Columns * Cell, y = sheet.height - (cell / Columns + 1) * Cell;
            bool medal = frame == 3;
            int low = medal ? (Cell - Medal) / 2 : Foot, high = medal ? Medal : Tall, off = Mathf.RoundToInt(high * sunk), side = medal ? Medal : Cell;
            return cut[key] = Sprite.Create(sheet, new Rect(x + (Cell - side) / 2f, y + low + off, side, high - off), new Vector2(0.5f, medal ? 0.5f : 0f),
                high * HappyHerdGame.PixelsPerUnit / height, 0, SpriteMeshType.FullRect);
        }
    }
}
