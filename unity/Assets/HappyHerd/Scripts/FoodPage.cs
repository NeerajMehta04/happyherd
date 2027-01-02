using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    public partial class Screens
    {
        static readonly Color[] FoodShades = { Painter.Hex("#5FA83A"), Painter.Hex("#F0A020"), Painter.Hex("#D2483A") };

        /// <summary>
        /// The care book: "What pigs eat" and "Healthy feet". "What pigs eat" has a row for each kind of food, filled in as it is found out at dinner time; "Healthy feet" is filled in by the vet. For grown-ups the
        /// details are all there from the start, with where they come from.
        /// </summary>
        public void ShowCareBook(FoodGuide guide, ICollection<int> foods, ICollection<int> steps, bool feet, Action leave)
        {
            overGame = true;
            bare = false;
            bool grown = false;
            Show(Screen_.Menu, page =>
            {
                var rows = feet ? guide.feet : guide.rows;
                var learned = feet ? steps : foods;
                UiKit.Sign(page, 110, -4, 280, 46, feet ? "Healthy feet" : "What pigs eat", 28, -1f);
                for (int i = 0; i < rows.Count; i++) Row(page, 50 + i * 79, rows[i], grown || learned.Contains(i), grown);
                UiKit.Label(page, 10, 447, 480, 16, grown ? feet ? guide.feetSources : guide.sources : learned.Count >= rows.Count ? "You found out everything. Well done!"
                    : feet ? "Be the vet and look after a foot to find out the rest." : "Fill a bowl at dinner time to find out the rest.", 12, UiKit.Dim, TextAnchor.MiddleCenter);
                UiKit.Button(page, 14, 468, 150, 42, feet ? "Food" : "Feet", UiKit.Panel, UiKit.Ink, () => { feet = !feet; Build(); }, 17);
                UiKit.Button(page, 174, 468, 166, 42, grown ? "For children" : "For grown-ups", UiKit.Panel, UiKit.Ink, () => { grown = !grown; Build(); }, 17);
                UiKit.Button(page, 350, 468, 136, 42, "Back", UiKit.Go, UiKit.OnAccent, leave, 18);
            }, leave);
        }

        static void Row(RectTransform page, float y, FoodRow row, bool known, bool grown)
        {
            var shade = FoodShades[(int)row.kind];
            UiKit.Sheet("Row", page, 6, y, 488, 77, UiKit.Tray);
            if (!known)
            {
                UiKit.Word(page, 20, y + 10, 70, 50, "?", 38, Look.Cream, tilt: 0f);
                UiKit.Label(page, 104, y + 12, 370, 44, "Not found out yet", 16, UiKit.Dim, TextAnchor.MiddleLeft, true);
                return;
            }
            UiKit.Box(page, 14, y + 9, 8, 54, shade, UiKit.Shape.Fill);
            int count = row.pictures.Count;
            for (int i = 0; i < count; i++)
            {
                var icon = PanelIcons.FromTexture(Resources.Load<Texture2D>(row.pictures[i]));
                float side = count > 1 ? 40f : 56f;
                if (icon != null) PanelIcons.Place(page, icon, count > 1 ? 24f + i * 32f : 32f, y + (count > 1 ? 8f + i * 16f : 8f), side, Color.white);
            }
            UiKit.Label(page, 104, y + 5, 150, 24, row.title, 18, UiKit.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Box(page, 232, y + 8, 84, 19, shade, UiKit.Shape.Fill);
            UiKit.Label(page, 232, y + 8, 84, 19, row.when, 13, Color.white, TextAnchor.MiddleCenter, true);
            if (row.liked > 0)
            {
                UiKit.Label(page, 326, y + 8, 60, 19, "Pigs like it", 11, UiKit.Dim, TextAnchor.MiddleLeft);
                for (int i = 0; i < 5; i++) PanelIcons.Place(page, Snout(), 388 + i * 19, y + 9, 17, i < row.liked ? Color.white : new Color(0.62f, 0.5f, 0.4f, 0.28f));
            }
            UiKit.Label(page, 104, y + 28, 380, 42, grown ? row.details : row.text, grown ? 12 : 15, grown ? UiKit.Ink : UiKit.Dim, TextAnchor.UpperLeft);
        }

        static Sprite snout;
        static Sprite Snout()
        {
            if (snout != null) return snout;
            var p = new Painter(new Rect(-17, -17, 34, 34));
            p.Ellipse(0, 0, 16, 12.5f, Painter.Hex("#4A2A20"));
            p.Ellipse(0, 0, 13.4f, 10f, Painter.Hex("#FF9DB5"));
            foreach (int side in new[] { -1, 1 }) p.Ellipse(side * 5f, 0, 2.5f, 4.4f, Painter.Hex("#8E3A4C"));
            return snout = p.ToSprite(1f);
        }
    }
}
