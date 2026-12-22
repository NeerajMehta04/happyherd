using UnityEditor;

namespace HappyHerd.EditorTools
{
    /// <summary>
    /// Import settings for the drawn pictures (characters, and the pieces of each place), so a newly
    /// dropped-in one needs no clicking.
    /// </summary>
    class CharacterImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool character = assetPath.Contains("/Resources/Characters/"), place = assetPath.Contains("/Resources/Places/"),
                effect = assetPath.Contains("/Resources/Effects/") || assetPath.Contains("/Resources/Icons/");
            if (!character && !place && !effect) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;   // never stretch to a power of two
            importer.alphaIsTransparency = true;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // A place's floor is drawn about its own size and its wall piece is only read; the rest are drawn smaller.
            bool floorOrWall = place && (assetPath.EndsWith("-floor.png") || assetPath.EndsWith("-wall.png"));
            importer.mipmapEnabled = !floorOrWall;
            // The freed friends are repainted from the calm sow, every picture of her gets a light outline made
            // from it, and the walls are cut from the wall piece.
            // The crated sows are recoloured to each pig's coat, so they must be readable.
            importer.isReadable = assetPath.Contains("/Resources/Characters/sow-") || (place && (assetPath.EndsWith("-wall.png") || assetPath.Contains("-crate-sow")));
        }
    }
}
