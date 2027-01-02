using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HappyHerd.EditorTools
{
    /// <summary>
    /// Paints the friends' small pictures for the Sanctuary onto one sheet (see <see cref="PigSheet"/>), and makes the
    /// SanctuaryBook if there is none yet. Done with every web build.
    /// </summary>
    static class SanctuaryBake
    {
        const string Folder = "Assets/HappyHerd/Resources/Places/", Book = "Assets/HappyHerd/Resources/SanctuaryBook.asset", Guide = "Assets/HappyHerd/Resources/FoodGuide.asset";

        [MenuItem("Happy Herd/Paint the Sanctuary's Friends")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<SanctuaryBook>(Book) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SanctuaryBook>(), Book);
                AssetDatabase.SaveAssets();
            }
            if (AssetDatabase.LoadAssetAtPath<FoodGuide>(Guide) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<FoodGuide>(), Guide);
                AssetDatabase.SaveAssets();
            }
            else if (!File.ReadAllText(Guide).Contains("feetSources"))
            {
                // A guide from before the page "Healthy feet": it has filled that in by itself, and is written down again.
                EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<FoodGuide>(Guide));
                AssetDatabase.SaveAssets();
            }
            var quests = AssetDatabase.LoadAssetAtPath<QuestBook>("Assets/HappyHerd/Data/QuestBook.asset");
            if (quests == null) return;
            string name = PigSheet.NameOf(quests.quests), now = name + ".png";
            // Sheets of older coats, painted by this tool.
            foreach (var old in Directory.GetFiles(Folder, "friends-sheet-*.png"))
                if (Path.GetFileName(old) != now) AssetDatabase.DeleteAsset(Folder + Path.GetFileName(old));
            for (int i = 0; i < PigSheet.PoseSheets.Length; i++)
            {
                string poses = PigSheet.PosesOf(name, i) + ".png";
                foreach (var old in Directory.GetFiles(Folder, "friends" + PigSheet.PoseSheets[i].kind + "*.png"))
                    if (Path.GetFileName(old) != poses) AssetDatabase.DeleteAsset(Folder + Path.GetFileName(old));
                if (!File.Exists(Folder + poses)) PaintPoses(quests, poses, PigSheet.PoseSheets[i].first, PigSheet.PoseSheets[i].count);
            }
            if (File.Exists(Folder + now)) return;

            const int cell = PigSheet.Cell;
            int rows = Mathf.CeilToInt(quests.quests.Count * PigSheet.PerPig / (float)PigSheet.Columns), width = PigSheet.Columns * cell, height = rows * cell;
            var pixels = new Color[width * height];
            for (int pig = 0; pig < quests.quests.Count; pig++)
            {
                var pictures = PigCoats.ForSheet(quests.quests[pig]);
                if (pictures == null) { Debug.LogWarning("Happy Herd: no picture to paint the friends from."); return; }
                for (int frame = 0; frame < PigSheet.PerPig; frame++)
                {
                    int at = pig * PigSheet.PerPig + frame, x = at % PigSheet.Columns * cell, y = height - (at / PigSheet.Columns + 1) * cell;
                    var picture = pictures[frame == 3 ? 0 : frame];
                    var source = picture.GetPixels();
                    if (frame < 3) Small(pixels, width, x, y, source, picture.width, picture.height);
                    else Medal(pixels, width, x, y, source, picture.width, picture.height);
                }
                foreach (var picture in pictures) Object.DestroyImmediate(picture);
            }
            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            sheet.SetPixels(pixels);
            File.WriteAllBytes(Folder + now, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            AssetDatabase.ImportAsset(Folder + now);
            Debug.Log("Happy Herd: painted " + now);
        }

        /// <summary>Everyone in some of the poses.</summary>
        static void PaintPoses(QuestBook quests, string name, int first, int count)
        {
            const int cell = PigSheet.Cell, wide = PigSheet.PoseWide;
            int width = PigSheet.PoseColumns * wide, height = Mathf.CeilToInt(quests.quests.Count * count / (float)PigSheet.PoseColumns) * cell;
            var pixels = new Color[width * height];
            for (int pose = 0; pose < count; pose++)
            {
                var (picture, across, tall, layout) = PigSheet.Drawn[first + pose];
                string file = "Assets/HappyHerd/Resources/" + picture + ".png";
                if (!File.Exists(file)) { Debug.LogWarning("Happy Herd: no " + file); return; }
                var drawing = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                drawing.LoadImage(File.ReadAllBytes(file));
                for (int pig = 0; pig < quests.quests.Count; pig++)
                {
                    var painted = CoatArt.Paint(drawing, quests.quests[pig], layout, quests.quests[pig].id, true);
                    var source = painted.GetPixels();
                    int at = pig * count + pose, x = at % PigSheet.PoseColumns * wide + (wide - across) / 2, y = height - (at / PigSheet.PoseColumns + 1) * cell + PigSheet.Foot;
                    float step = painted.width / (float)across;
                    for (int j = 0; j < tall; j++)
                        for (int i = 0; i < across; i++)
                            pixels[(y + j) * width + x + i] = Mean(source, painted.width, painted.height, (i + 0.5f) * step, (j + 0.5f) * step, step);
                    Object.DestroyImmediate(painted);
                }
                Object.DestroyImmediate(drawing);
            }
            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            sheet.SetPixels(pixels);
            File.WriteAllBytes(Folder + name, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            AssetDatabase.ImportAsset(Folder + name);
            Debug.Log("Happy Herd: painted " + name);
        }

        /// <summary>The mean colour of a small square of a picture, whose middle is at (x, y).</summary>
        static Color Mean(Color[] source, int w, int h, float x, float y, float side)
        {
            float r = 0f, g = 0f, b = 0f, a = 0f;
            const int n = 4;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int sx = Mathf.FloorToInt(x + ((i + 0.5f) / n - 0.5f) * side), sy = Mathf.FloorToInt(y + ((j + 0.5f) / n - 0.5f) * side);
                    if (sx < 0 || sy < 0 || sx >= w || sy >= h) continue;
                    var c = source[sy * w + sx];
                    r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                }
            return a <= 0f ? Color.clear : new Color(r / a, g / a, b / a, a / (n * n));
        }

        static void Small(Color[] to, int width, int x, int y, Color[] source, int w, int h)
        {
            float step = h / (float)PigSheet.Tall;
            for (int j = 0; j < PigSheet.Tall; j++)
                for (int i = 2; i < PigSheet.Cell - 2; i++)
                    to[(y + PigSheet.Foot + j) * width + x + i] = Mean(source, w, h, w / 2f + (i + 0.5f - PigSheet.Cell / 2f) * step, (j + 0.5f) * step, step);
        }

        /// <summary>Her face in a golden ring with a dark edge.</summary>
        static void Medal(Color[] to, int width, int x, int y, Color[] source, int w, int h)
        {
            const float round = PigSheet.Medal / 2f - 2f, rim = 12f;
            Color ink = Painter.Hex("#4A2A20"), gold = Painter.Hex("#FFD36B");
            float step = h * 0.375f / (round - rim);
            var middle = new Vector2(PigLayout.Standing.head.middle.x * w, h - (PigLayout.Standing.head.middle.y + 0.005f) * h);
            for (int j = 0; j < PigSheet.Cell; j++)
                for (int i = 0; i < PigSheet.Cell; i++)
                {
                    float dx = i + 0.5f - PigSheet.Cell / 2f, dy = j + 0.5f - PigSheet.Cell / 2f, far = Mathf.Sqrt(dx * dx + dy * dy);
                    if (far > round + 1f) continue;
                    var c = gold;
                    var face = Mean(source, w, h, middle.x + dx * step, middle.y + dy * step, step);
                    c = Color.Lerp(c, new Color(face.r, face.g, face.b), face.a);
                    c = Color.Lerp(c, ink, Mathf.Clamp01(far - (round - rim) + 0.5f));
                    c.a = Mathf.Clamp01(round - far + 0.5f);
                    to[(y + j) * width + x + i] = c;
                }
        }
    }
}
