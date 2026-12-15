using UnityEditor;
using UnityEngine;

namespace DoubleMouse.Editor
{
    public class UIAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool isUi = assetPath.StartsWith("Assets/Resources/UI/");
            bool isJacket = assetPath.StartsWith("Assets/Resources/Jackets/");
            if ((!isUi && !isJacket) || !assetPath.EndsWith(".png"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
