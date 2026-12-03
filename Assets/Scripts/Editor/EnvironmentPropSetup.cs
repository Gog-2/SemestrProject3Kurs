using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Game.Core;
using Game.Environment;

namespace Game.Editor
{
    public static class EnvironmentPropSetup
    {
        private const string EnvironmentSpriteDir = "Assets/Visual/Sprite/Environment";

        [MenuItem("Tools/Environment/Configure Tree Sprites & Setup Generator")]
        public static void ConfigureAndSetup()
        {
            int importedCount = ConfigureEnvironmentSprites();
            WireGeneratorInActiveScene();
            Debug.Log($"[EnvironmentPropSetup] Configured {importedCount} sprite(s) in {EnvironmentSpriteDir} and ensured EnvironmentPropGenerator in active scene.");
        }

        public static int ConfigureEnvironmentSprites()
        {
            if (!Directory.Exists(EnvironmentSpriteDir))
            {
                Debug.LogWarning($"[EnvironmentPropSetup] Directory not found: {EnvironmentSpriteDir}");
                return 0;
            }

            string[] files = Directory.GetFiles(EnvironmentSpriteDir, "*.png", SearchOption.TopDirectoryOnly);
            int updated = 0;

            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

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

                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                if (Math.Abs(importer.spritePixelsPerUnit - 64f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 64f;
                    changed = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                    Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0.12f)) > 0.01f)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 0.12f);
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }

            AssetDatabase.Refresh();
            return updated;
        }

        public static void WireGeneratorInActiveScene()
        {
            var gridMap = UnityEngine.Object.FindAnyObjectByType<GridMap>();
            var generator = UnityEngine.Object.FindAnyObjectByType<EnvironmentPropGenerator>();
            if (generator == null)
            {
                GameObject targetGo = gridMap != null ? gridMap.gameObject : new GameObject("EnvironmentPropGenerator");
                if (gridMap == null)
                {
                    Undo.RegisterCreatedObjectUndo(targetGo, "Create EnvironmentPropGenerator");
                }
                generator = Undo.AddComponent<EnvironmentPropGenerator>(targetGo);
            }

            string[] files = Directory.GetFiles(EnvironmentSpriteDir, "*.png", SearchOption.TopDirectoryOnly);
            var sprites = new List<Sprite>();
            foreach (string file in files)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file.Replace('\\', '/'));
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            var so = new SerializedObject(generator);
            SerializedProperty gridProp = so.FindProperty("_gridMap");
            if (gridProp != null && gridMap != null)
            {
                gridProp.objectReferenceValue = gridMap;
            }

            SerializedProperty prop = so.FindProperty("_treeSprites");
            if (prop != null && sprites.Count > 0)
            {
                prop.arraySize = sprites.Count;
                for (int i = 0; i < sprites.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(generator);
            if (generator.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene);
            }
        }
    }
}
