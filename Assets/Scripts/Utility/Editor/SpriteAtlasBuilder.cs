using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Utility.Editor
{
    public static class SpriteAtlasBuilder
    {
        private const string AtlasFolder = "Assets/_Art/Atlas";
        private const string EnemyFolder = "Assets/_Art/Game/Enemy";
        private const string EffectFolder = "Assets/_Art/Effect";
        private const string AtlasLabel = "game_atlas";
        private const string AddressRoot = "Atlas/";

        private static readonly string[] CommonFolders =
        {
            "Assets/_Art/Game/Shape",
            "Assets/_Art/Game/Projectile",
            "Assets/_Art/Game/Hero",
        };

        private static readonly (string name, string prefix)[] EnemyChapters =
        {
            ("Atlas_EnemyForest", "enemy_f_"),
            ("Atlas_EnemyWasteland", "enemy_w_"),
            ("Atlas_EnemyCave", "enemy_c_"),
        };

        [MenuItem("Tools/Sprite Atlas/Build Battle Atlases")]
        public static void Build()
        {
            Directory.CreateDirectory(AtlasFolder);
            var pathList = new List<string>();

            var common = new List<Object>();
            foreach (var folder in CommonFolders)
            {
                common.Add(AssetDatabase.LoadAssetAtPath<Object>(folder));
            }
            pathList.Add(Create("Atlas_BattleCommon", common, false));

            foreach (var chapter in EnemyChapters)
            {
                var list = new List<Object>();
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { EnemyFolder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileName(path).StartsWith(chapter.prefix))
                    {
                        list.Add(AssetDatabase.LoadAssetAtPath<Object>(path));
                    }
                }
                pathList.Add(Create(chapter.name, list, false));
            }

            var effect = new List<Object>();
            foreach (var path in Directory.GetFiles(EffectFolder, "fx_*.png"))
            {
                effect.Add(AssetDatabase.LoadAssetAtPath<Object>(path.Replace(Path.DirectorySeparatorChar, '/')));
            }
            Create("Atlas_Effect", effect, true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Register(pathList);
        }

        private static string Create(string atlasName, List<Object> objectList, bool includeInBuild)
        {
            var path = $"{AtlasFolder}/{atlasName}.spriteatlasv2";
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }
            var asset = new SpriteAtlasAsset();
            SetSourcesUncompressed(objectList);
            asset.Add(objectList.ToArray());
            SpriteAtlasAsset.Save(asset, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.includeInBuild = includeInBuild;
            var packing = importer.packingSettings;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            importer.packingSettings = packing;
            var texture = importer.textureSettings;
            texture.generateMipMaps = false;
            texture.filterMode = FilterMode.Bilinear;
            importer.textureSettings = texture;
            var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 4096;
            platform.textureCompression = TextureImporterCompression.Compressed;
            platform.crunchedCompression = false;
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();
            return path;
        }

        private static void SetSourcesUncompressed(List<Object> objectList)
        {
            var guidList = new List<string>();
            foreach (var obj in objectList)
            {
                var path = AssetDatabase.GetAssetPath(obj);
                if (Directory.Exists(path))
                {
                    guidList.AddRange(AssetDatabase.FindAssets("t:Texture2D", new[] { path }));
                }
                else
                {
                    guidList.Add(AssetDatabase.AssetPathToGUID(path));
                }
            }
            foreach (var guid in guidList)
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer != null && importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void Register(List<string> pathList)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var group = settings.FindGroup("Default Local Group");
            settings.AddLabel(AtlasLabel);
            foreach (var path in pathList)
            {
                var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
                entry.address = AddressRoot + Path.GetFileNameWithoutExtension(path);
                entry.SetLabel(AtlasLabel, true);
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }
    }
}
