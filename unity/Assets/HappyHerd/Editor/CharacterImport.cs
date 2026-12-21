using UnityEditor;

namespace HappyHerd.EditorTools
{
    /// <summary>Import settings for the character pictures, so a newly dropped-in one needs no clicking.</summary>
    class CharacterImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Characters/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;   // never stretch to a power of two
            importer.mipmapEnabled = true;                        // they are drawn smaller than their size
            importer.alphaIsTransparency = true;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // The freed friends are repainted from the calm sow, which needs her pixels.
            importer.isReadable = assetPath.EndsWith("/sow-calm.png");
        }
    }
}
