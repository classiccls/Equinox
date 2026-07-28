#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Equinox.Planning.Editor
{
    public sealed class ReworkedItemIconImporter : AssetPostprocessor
    {
        private const string IconFolder =
            "Assets/Equinox/Resources/Art/Items/Reworked";
        private const string SpellcardFolder =
            "Assets/Equinox/Resources/Art/Spellcards";

        [InitializeOnLoadMethod]
        private static void QueueExistingIconCheck()
        {
            EditorApplication.delayCall -= EnsureExistingIcons;
            EditorApplication.delayCall += EnsureExistingIcons;
        }

        private void OnPreprocessTexture()
        {
            if (!IsManagedArtPath(assetPath))
                return;

            ApplySettings((TextureImporter)assetImporter);
        }

        private static void EnsureExistingIcons()
        {
            string[] guids =
                AssetDatabase.FindAssets(
                    "t:Texture2D",
                    new[] { IconFolder, SpellcardFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer =
                    AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && ApplySettings(importer))
                    importer.SaveAndReimport();
            }
        }

        private static bool IsManagedArtPath(string path)
        {
            return path.StartsWith(IconFolder) ||
                   path.StartsWith(SpellcardFolder);
        }

        private static bool ApplySettings(TextureImporter importer)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (importer.isReadable)
            {
                importer.isReadable = false;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            if (importer.maxTextureSize != 2048)
            {
                importer.maxTextureSize = 2048;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Compressed)
            {
                importer.textureCompression = TextureImporterCompression.Compressed;
                changed = true;
            }
            if (importer.crunchedCompression)
            {
                importer.crunchedCompression = false;
                changed = true;
            }
            return changed;
        }
    }
}
#endif
