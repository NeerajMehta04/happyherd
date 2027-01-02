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
        public override uint GetVersion() => 4;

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
            // A place's floor and its finished walls (WallBake) are drawn about their own size and its wall piece is only read; the rest are drawn smaller.
            bool floorOrWall = place && (assetPath.EndsWith("-floor.png") || assetPath.EndsWith("-wall.png") || assetPath.Contains("/baked-"));
            importer.mipmapEnabled = !floorOrWall;
            // The freed friends are repainted from the calm sow, every picture of her gets a light outline made
            // from it, and the walls are cut from the wall piece.
            // The foot the vet looks after gets her coat, and its mud is wiped off.
            // The crated sows are recoloured to each pig's coat, so they must be readable.
            importer.isReadable = assetPath.Contains("/Resources/Characters/sow-") || (place && (assetPath.EndsWith("-wall.png") || assetPath.Contains("-crate-sow") || assetPath.EndsWith("/foot-well.png") || assetPath.EndsWith("/foot-sore.png")));
            Shrink(importer);
        }

        /// <summary>
        /// On the web the pictures are stored as ASTC, about a sixth of their size: phones' graphics chips read it as it
        /// is, so it saves memory as well as download, and other computers unpack it as the game loads. The smaller the
        /// block, the finer: 4x4 for faces and icons, 5x5 for the pieces of a place, 6x6 for whole backgrounds. Pictures
        /// the game repaints are kept as they were drawn.
        /// </summary>
        void Shrink(TextureImporter importer)
        {
            var web = importer.GetPlatformTextureSettings("WebGL");
            web.overridden = !importer.isReadable;
            web.maxTextureSize = 2048;
            web.compressionQuality = 100;
            // Unity's own import only compresses a picture of any size without its smaller copies (mipmaps); those that
            // have them are compressed in OnPostprocessTexture.
            web.format = importer.mipmapEnabled ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(web);
        }

        void OnPostprocessTexture(UnityEngine.Texture2D texture)
        {
            var importer = (TextureImporter)assetImporter;
            if (!Drawn || importer.isReadable || !importer.mipmapEnabled || context.selectedBuildTarget != BuildTarget.WebGL) return;
            bool background = assetPath.Contains("floor") || assetPath.EndsWith("-sky.png") || assetPath.EndsWith("-meadow.png") || assetPath.EndsWith("-green-room.png");
            // The Sanctuary's ground is five big soft pictures: coarser blocks halve them and don't show.
            EditorUtility.CompressTexture(texture, assetPath.Contains("/sanctuary-floor") ? UnityEngine.TextureFormat.ASTC_8x8 : background ? UnityEngine.TextureFormat.ASTC_6x6
                : assetPath.Contains("/Resources/Places/") ? UnityEngine.TextureFormat.ASTC_5x5 : UnityEngine.TextureFormat.ASTC_4x4, 100);
        }

        /// <summary>One of the game's drawn pictures.</summary>
        bool Drawn => assetPath.Contains("/HappyHerd/Resources/") && assetPath.EndsWith(".png");
    }
}
