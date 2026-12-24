using UnityEditor;

/// <summary>Import settings for UI art (sliced sprites) and dare cards (no NPOT resize, mobile size).</summary>
public class DareTilesImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;

        if (assetPath.StartsWith("Assets/UI/"))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            if (assetPath.Contains("rounded"))
                importer.spriteBorder = new UnityEngine.Vector4(46, 46, 46, 46);
            if (assetPath.EndsWith("bg_night.jpg"))
                importer.maxTextureSize = 2048;
        }
        else if (assetPath.StartsWith("Assets/Resources/DARES/"))
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
