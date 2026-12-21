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
            if (isJacket && (assetPath.EndsWith("_anim.png")
                || assetPath.EndsWith("/atlasMusic.png") || assetPath.EndsWith("/atlasMusic_frame.png")
                || assetPath.EndsWith("/0xBIT.png") || assetPath.EndsWith("/0xBIT_frame.png")))
            {
                importer.filterMode = FilterMode.Point;
            }
            if (isJacket && (assetPath.EndsWith("/atlasMusic_frame.png") || assetPath.EndsWith("/0xBIT_frame.png")))
            {
                importer.isReadable = true;
            }
        }

        private void OnPreprocessAudio()
        {
            bool isSongAudio = assetPath.StartsWith("Assets/Resources/Audio/");
            bool isSfx = assetPath.StartsWith("Assets/Resources/SFX/");
            if (!isSongAudio && !isSfx)
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = isSongAudio;
            var settings = importer.defaultSampleSettings;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
