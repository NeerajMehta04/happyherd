using UnityEditor;

namespace HappyHerd.EditorTools
{
    /// <summary>
    /// Import settings for the drawn pictures (characters, and the pieces of each place), so a newly
    /// dropped-in one needs no clicking.
    /// </summary>
    class CharacterImport : AssetPostprocessor
    {
        /// <summary>Raise this when the settings below change, so every picture is brought in again.</summary>
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            bool character = assetPath.Contains("/Resources/Characters/"), place = assetPath.Contains("/Resources/Places/"),
                effect = assetPath.Contains("/Resources/Effects/") || assetPath.Contains("/Resources/Icons/") || assetPath.Contains("/Resources/Food/");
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
            Shrink(importer, place, floorOrWall);
        }

        /// <summary>
        /// On the web the pictures are stored as ASTC, about a sixth of their size: phones' graphics chips read it as it
        /// is, so it saves memory as well as download, and other computers unpack it as the game loads. The smaller the
        /// block, the finer: 4x4 for faces and icons, 5x5 for the pieces of a place, 6x6 for whole backgrounds. Pictures
        /// the game repaints are kept as they were drawn.
        /// </summary>
        void Shrink(TextureImporter importer, bool place, bool floorOrWall)
        {
            var web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = 2048;
            web.compressionQuality = 100;
            bool background = floorOrWall || assetPath.EndsWith("-winter.png") && assetPath.Contains("floor") || assetPath.EndsWith("-sky.png") || assetPath.EndsWith("-meadow.png") || assetPath.EndsWith("-green-room.png");
            web.format = importer.isReadable ? TextureImporterFormat.RGBA32
                : !place ? TextureImporterFormat.ASTC_4x4
                : background ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5;
            importer.SetPlatformTextureSettings(web);
        }
    }
}
