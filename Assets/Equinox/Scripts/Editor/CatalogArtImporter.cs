#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Equinox.Planning.Editor
{
    public sealed class CatalogArtImporter : AssetPostprocessor
    {
        private const string IconFolder =
            "Assets/Equinox/Resources/Art/Items/Catalog";
        private const string SkillFolder =
            "Assets/Equinox/Resources/Art/Skills";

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

            ApplySettings(
                (TextureImporter)assetImporter,
                IsItemIconPath(assetPath));
        }

        private static void EnsureExistingIcons()
        {
            string[] guids =
                AssetDatabase.FindAssets(
                    "t:Texture2D",
                    new[] { IconFolder, SkillFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer =
                    AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null &&
                    ApplySettings(importer, IsItemIconPath(path)))
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static bool IsManagedArtPath(string path)
        {
            return path.StartsWith(IconFolder) ||
                   path.StartsWith(SkillFolder);
        }

        private static bool IsItemIconPath(string path)
        {
            return path.StartsWith(IconFolder);
        }

        private static bool ApplySettings(
            TextureImporter importer,
            bool isItemIcon)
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
#pragma warning disable CS0618
            if (isItemIcon &&
                importer.spritesheet != null &&
                importer.spritesheet.Length > 0)
            {
                importer.spritesheet = Array.Empty<SpriteMetaData>();
                changed = true;
            }
#pragma warning restore CS0618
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
            int maximumSize = isItemIcon ? 512 : 2048;
            if (importer.maxTextureSize != maximumSize)
            {
                importer.maxTextureSize = maximumSize;
                changed = true;
            }
            TextureImporterCompression compression =
                isItemIcon
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.Compressed;
            if (importer.textureCompression != compression)
            {
                importer.textureCompression = compression;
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
