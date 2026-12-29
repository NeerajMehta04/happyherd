using System.IO;
using UnityEditor;
using UnityEngine;

namespace HappyHerd.EditorTools
{
    /// <summary>
    /// Paints the walls of the Shed, the Town and the Forest into finished pictures (Resources/Places/baked-*.png), so
    /// the game only has to show them; painting them as she arrived stopped it for seconds. Done with every web build.
    /// </summary>
    static class WallBake
    {
        const string Folder = "Assets/HappyHerd/Resources/Places/";

        [MenuItem("Happy Herd/Paint the Places' Walls")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/HappyHerd/Data/GameConfig.asset");
            if (config == null) return;
            foreach (var place in config.places)
            {
                string mine = $"baked-{place.name.ToLowerInvariant()}-", now = PlaceArt.BakedName(place) + ".png";
                // Pictures of an older map of this place, painted by this tool.
                foreach (var old in Directory.GetFiles(Folder, mine + "*.png"))
                    if (Path.GetFileName(old) != now) AssetDatabase.DeleteAsset(Folder + Path.GetFileName(old));
                float ppu = HappyHerdGame.PixelsPerUnit;
                if (PlaceArt.FloorPicture(place, config.fieldSize, ppu) == null) continue;   // its floor is painted with the walls
                var walls = PlaceArt.Map(new MapGrid(place.map, config.fieldSize), place, config.fieldSize, ppu, false);
                if (walls == null) continue;
                var bytes = walls.texture.EncodeToPNG();
                Object.DestroyImmediate(walls.texture);
                Object.DestroyImmediate(walls);
                string path = Folder + now;
                if (File.Exists(path) && System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), bytes)) continue;
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path);
                Debug.Log($"Happy Herd: painted {now}, {bytes.Length / 1024} KB.");
            }
        }
    }
}
