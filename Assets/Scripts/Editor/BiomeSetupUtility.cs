using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Game.Audio;
using Game.Core;
using Game.Data;
using Game.Tutorial;
using Game.UI.MainMenu;
using Game.UI.Tutorial;
using Game.WaveSystem;
using TMPro;
using UnityEngine.UI;

namespace Game.Editor
{
    public static class BiomeSetupUtility
    {
        private const string GrassTexPath = "Assets/Visual/Sprite/Tiles/Tilesets/Grass.png";
        private const string GrassRuleTilePath = "Assets/Visual/Sprite/Tiles/Tilesets/Grass/Grass.asset";

        [MenuItem("Tools/GIGA/Reset Tutorial")]
        public static void ResetTutorialFromMenu()
        {
            MetaSaveManager.ResetTutorial();
            Debug.Log("[BiomeSetupUtility] Tutorial progress reset (HasCompletedTutorial = false).");
        }

        [MenuItem("Tools/GIGA/Setup Tutorial Prefab & Scene")]
        public static void SetupTutorialPrefabAndScenes()
        {
            // 1. Create or update TutorialScenario_Default.asset
            string scenarioPath = "Assets/ScriptbleObjects/Data/TutorialScenario_Default.asset";
            var scenario = LoadOrCreateAsset<TutorialScenarioData>(scenarioPath);
            var defaultSteps = TutorialScenarioData.CreateDefaultSteps();
            var scenarioSo = new SerializedObject(scenario);
            var stepsProp = scenarioSo.FindProperty("_steps");
            stepsProp.ClearArray();
            for (int i = 0; i < defaultSteps.Count; i++)
            {
                stepsProp.InsertArrayElementAtIndex(i);
                var elem = stepsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("_stepId").stringValue = defaultSteps[i].StepId;
                elem.FindPropertyRelative("_title").stringValue = defaultSteps[i].Title;
                elem.FindPropertyRelative("_description").stringValue = defaultSteps[i].Description;
                elem.FindPropertyRelative("_targetUI").intValue = (int)defaultSteps[i].TargetUI;
                elem.FindPropertyRelative("_trigger").intValue = (int)defaultSteps[i].Trigger;
                elem.FindPropertyRelative("_lockOtherUI").boolValue = defaultSteps[i].LockOtherUI;
                elem.FindPropertyRelative("_showSkipButton").boolValue = defaultSteps[i].ShowSkipButton;
            }
            scenarioSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(scenario);

            // 2. Build TutorialSystem.prefab
            string prefabPath = "Assets/Prefabs/TutorialSystem.prefab";
            var rootGo = new GameObject("TutorialSystem");
            var manager = rootGo.AddComponent<TutorialManager>();

            var canvasGo = new GameObject("TutorialOverlayCanvas");
            canvasGo.transform.SetParent(rootGo.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var overlay = canvasGo.AddComponent<TutorialOverlayUI>();
            BuildTutorialOverlayUI(overlay, canvasGo.transform);
            canvasGo.SetActive(false);

            var mgrSo = new SerializedObject(manager);
            mgrSo.FindProperty("_scenario").objectReferenceValue = scenario;
            mgrSo.FindProperty("_overlayUI").objectReferenceValue = overlay;
            mgrSo.FindProperty("_autoStartOnFirstPlay").boolValue = true;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
            Object.DestroyImmediate(rootGo);

            // 3. Place TutorialSystem.prefab in SampleScene.unity
            string prevScenePath = EditorSceneManager.GetActiveScene().path;
            string samplePath = "Assets/Scenes/SampleScene.unity";
            var sampleScene = EditorSceneManager.OpenScene(samplePath, OpenSceneMode.Single);
            var existingTutorial = Object.FindAnyObjectByType<TutorialManager>(FindObjectsInactive.Include);
            if (existingTutorial != null)
            {
                Object.DestroyImmediate(existingTutorial.gameObject);
            }
            PrefabUtility.InstantiatePrefab(savedPrefab, sampleScene);
            EditorSceneManager.SaveScene(sampleScene);

            // 4. Place ResetTutorialBtn on SettingsPanel in MainMenu.unity
            string menuPath = "Assets/Scenes/MainMenu.unity";
            var menuScene = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);
            var settingsUI = Object.FindAnyObjectByType<SettingsUI>(FindObjectsInactive.Include);
            if (settingsUI != null)
            {
                Transform existingBtn = settingsUI.transform.Find("ResetTutorialBtn");
                if (existingBtn != null)
                {
                    Object.DestroyImmediate(existingBtn.gameObject);
                }

                var btnGo = new GameObject("ResetTutorialBtn");
                btnGo.transform.SetParent(settingsUI.transform, false);
                var rt = btnGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.34f);
                rt.anchorMax = new Vector2(0.5f, 0.34f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(300f, 50f);

                var img = btnGo.AddComponent<Image>();
                img.color = new Color(0.28f, 0.38f, 0.48f, 1f);
                var btn = btnGo.AddComponent<Button>();

                var txtGo = new GameObject("Label");
                txtGo.transform.SetParent(rt, false);
                var txtRt = txtGo.AddComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                tmp.text = "Сбросить обучение";
                tmp.fontSize = 22f;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;

                settingsUI.ConfigureResetTutorialButton(btn, tmp);
                EditorUtility.SetDirty(settingsUI);
                EditorSceneManager.SaveScene(menuScene);
            }

            if (!string.IsNullOrEmpty(prevScenePath) && prevScenePath != menuPath)
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BiomeSetupUtility] TutorialSystem.prefab placed in SampleScene.unity and ResetTutorialBtn placed in MainMenu.unity!");
        }

        [MenuItem("Tools/GIGA/Setup Audio Catalog & Prefab")]
        public static void SetupAudioCatalogAndPrefab()
        {
            string catalogPath = "Assets/ScriptbleObjects/Data/AudioCatalog.asset";
            var catalog = LoadOrCreateAsset<AudioCatalog>(catalogPath);

            var mixer = CreateOrUpdateMainAudioMixer("Assets/Audio/MainAudioMixer.mixer");

            var so = new SerializedObject(catalog);
            so.FindProperty("_mainMenuMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/MainMenuMusic.wav");
            so.FindProperty("_defaultBattleMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/DefaultBattleMusic.mp3");
            so.FindProperty("_uiClick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/UiClick.wav");
            so.FindProperty("_uiUpgrade").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/UiUpgrade.wav");
            so.FindProperty("_uiError").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/UiError.wav");
            so.FindProperty("_victory").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/Victory.wav");
            so.FindProperty("_defeat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/Defeat.wav");
            so.FindProperty("_buildingPlace").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/BuildingPlace.wav");
            so.FindProperty("_waveStart").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/WaveStart.wav");
            so.FindProperty("_weaponFire").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/WeaponFire.wav");
            so.FindProperty("_spellCast").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SpellCast.wav");
            so.FindProperty("_coinPickup").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/CoinPickup.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);

            string prefabPath = "Assets/Prefabs/AudioManager.prefab";
            var rootGo = new GameObject("AudioManager");
            var audioMgr = rootGo.AddComponent<AudioManager>();
            audioMgr.SetCatalog(catalog);
            if (mixer != null)
            {
                var mgrSo = new SerializedObject(audioMgr);
                mgrSo.FindProperty("_mixer").objectReferenceValue = mixer;
                mgrSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
            Object.DestroyImmediate(rootGo);

            string prevScenePath = EditorSceneManager.GetActiveScene().path;
            foreach (string scenePath in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/SampleScene.unity" })
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var existing = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }
                PrefabUtility.InstantiatePrefab(savedPrefab, scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (!string.IsNullOrEmpty(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BiomeSetupUtility] AudioCatalog.asset and AudioManager.prefab created and placed in MainMenu & SampleScene!");
        }

        private static UnityEngine.Audio.AudioMixer CreateOrUpdateMainAudioMixer(string mixerPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(mixerPath);
            if (existing != null) return existing;

            var asm = typeof(UnityEditor.Editor).Assembly;
            var ctrlType = asm.GetType("UnityEditor.Audio.AudioMixerController");
            var groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            if (ctrlType == null || groupType == null)
            {
                Debug.LogWarning("[BiomeSetupUtility] AudioMixerController reflection type not found.");
                return null;
            }

            var createMethod = ctrlType.GetMethod("CreateMixerControllerAtPath",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (createMethod == null)
            {
                Debug.LogWarning("[BiomeSetupUtility] CreateMixerControllerAtPath method not found.");
                return null;
            }

            object mixerCtrl = createMethod.Invoke(null, new object[] { mixerPath });
            if (mixerCtrl == null) return null;

            var masterProp = ctrlType.GetProperty("masterGroup");
            object masterGroup = masterProp?.GetValue(mixerCtrl);

            var createGroupMethod = ctrlType.GetMethod("CreateNewGroup",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var addChildMethod = ctrlType.GetMethod("AddChildToParent",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            object musicGroup = createGroupMethod?.Invoke(mixerCtrl, new object[] { "Music", false });
            object sfxGroup = createGroupMethod?.Invoke(mixerCtrl, new object[] { "SFX", false });

            if (masterGroup != null && addChildMethod != null)
            {
                if (musicGroup != null) addChildMethod.Invoke(mixerCtrl, new object[] { musicGroup, masterGroup });
                if (sfxGroup != null) addChildMethod.Invoke(mixerCtrl, new object[] { sfxGroup, masterGroup });
            }

            // Expose volume parameters ("MusicVolume" and "SfxVolume")
            ExposeVolumeParam(ctrlType, groupType, mixerCtrl, musicGroup, "MusicVolume");
            ExposeVolumeParam(ctrlType, groupType, mixerCtrl, sfxGroup, "SfxVolume");

            EditorUtility.SetDirty((Object)mixerCtrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(mixerPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(mixerPath);
        }

        private static void ExposeVolumeParam(
            System.Type ctrlType,
            System.Type groupType,
            object mixerCtrl,
            object group,
            string exposedName)
        {
            if (group == null) return;

            var getGuidMethod = groupType.GetMethod("GetGUIDForVolume",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var exposedType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.ExposedAudioParameter");
            var exposedProp = ctrlType.GetProperty("exposedParameters");

            if (getGuidMethod == null || exposedType == null || exposedProp == null) return;

            var guid = (GUID)getGuidMethod.Invoke(group, null);
            var arr = exposedProp.GetValue(mixerCtrl) as System.Array;
            int oldLen = arr != null ? arr.Length : 0;
            var newArr = System.Array.CreateInstance(exposedType, oldLen + 1);
            if (arr != null) System.Array.Copy(arr, newArr, oldLen);

            object entry = System.Activator.CreateInstance(exposedType);
            exposedType.GetField("guid")?.SetValue(entry, guid);
            exposedType.GetField("name")?.SetValue(entry, exposedName);
            newArr.SetValue(entry, oldLen);
            exposedProp.SetValue(mixerCtrl, newArr);
        }

        [MenuItem("Tools/GIGA/Setup Biomes (Sand & Swamp)")]
        public static void SetupAllBiomes()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Slice Sand.png and SwampGround.png identically to Grass.png
            var sandSprites = SliceLikeGrass("Assets/Visual/Sprite/Tiles/Tilesets/Sand.png", "Sand");
            var swampSprites = SliceLikeGrass("Assets/Visual/Sprite/Tiles/Tilesets/SwampGround.png", "SwampGround");

            // 2. Create RuleTiles for Sand and SwampGround
            RuleTile sandRuleTile = CreateRuleTileFromGrass(
                "Assets/Visual/Sprite/Tiles/Tilesets/Sand/Sand.asset",
                sandSprites);
            RuleTile swampRuleTile = CreateRuleTileFromGrass(
                "Assets/Visual/Sprite/Tiles/Tilesets/SwampGround/SwampGround.asset",
                swampSprites);

            // 3. Configure single hazard tiles
            Tile quicksandTile = CreateSingleTile(
                "Assets/Visual/Sprite/Tiles/Quicksand_tile.png",
                "Assets/Visual/Sprite/Tiles/Quicksand_Tile.asset");
            Tile swampMireTile = CreateSingleTile(
                "Assets/Visual/Sprite/Tiles/SwampMire_tile.png",
                "Assets/Visual/Sprite/Tiles/SwampMire_Tile.asset");

            // 4. Configure environment prop sprites (matching tree_oak_dark.png)
            Sprite cactusSaguaro = ConfigurePropSprite("Assets/Visual/Sprite/Environment/cactus_saguaro.png");
            Sprite cactusCluster = ConfigurePropSprite("Assets/Visual/Sprite/Environment/cactus_cluster.png");
            Sprite desertRock = ConfigurePropSprite("Assets/Visual/Sprite/Environment/desert_rock.png");
            Sprite swampTreeMoss = ConfigurePropSprite("Assets/Visual/Sprite/Environment/swamp_tree_moss.png");
            Sprite treeDead = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Visual/Sprite/Environment/tree_dead_dark.png");
            Sprite treeOak = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Visual/Sprite/Environment/tree_oak_dark.png");
            Sprite treePine = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Visual/Sprite/Environment/tree_pine_dark.png");

            // 5. Create TerrainType ScriptableObjects
            TerrainType grassTerrain = AssetDatabase.LoadAssetAtPath<TerrainType>("Assets/ScriptbleObjects/Tiles/Grass.asset");
            TerrainType sandTerrain = CreateOrUpdateTerrain("Assets/ScriptbleObjects/Tiles/Sand.asset", "sand", true, 1.0f, sandRuleTile);
            TerrainType quicksandTerrain = CreateOrUpdateTerrain("Assets/ScriptbleObjects/Tiles/Quicksand.asset", "quicksand", true, 1.8f, quicksandTile);
            TerrainType swampTerrain = CreateOrUpdateTerrain("Assets/ScriptbleObjects/Tiles/SwampGround.asset", "swamp_ground", true, 1.1f, swampRuleTile);
            TerrainType mireTerrain = CreateOrUpdateTerrain("Assets/ScriptbleObjects/Tiles/SwampMire.asset", "swamp_mire", true, 2.0f, swampMireTile);

            // 6. Load existing wave configs
            var defaultWaves = LoadDefaultWaves();

            // 7. Update DefaultArena & Create Arena_Desert and Arena_Swamp
            ArenaData plainsArena = AssetDatabase.LoadAssetAtPath<ArenaData>("Assets/ScriptbleObjects/Data/DefaultArena.asset");
            if (plainsArena != null)
            {
                ConfigureArenaAsset(
                    plainsArena,
                    "arena_plains",
                    "Зелёные равнины",
                    "Базовая арена. Спокойные равнины с умеренной скоростью передвижения врагов.",
                    true,
                    0,
                    grassTerrain,
                    null,
                    0,
                    2,
                    new[] { treeOak, treePine, treeDead },
                    new Color(0.18f, 0.23f, 0.30f, 0.22f),
                    defaultWaves);
            }

            ArenaData desertArena = LoadOrCreateAsset<ArenaData>("Assets/ScriptbleObjects/Data/Arena_Desert.asset");
            ConfigureArenaAsset(
                desertArena,
                "arena_desert",
                "Песчаная пустыня",
                "Жаркая пустыня с кактусами и зыбучими песками, замедляющими врагов.",
                true,
                0,
                sandTerrain,
                quicksandTerrain,
                6,
                2,
                new[] { cactusSaguaro, cactusCluster, desertRock },
                new Color(0.76f, 0.60f, 0.34f, 0.20f),
                defaultWaves);

            ArenaData swampArena = LoadOrCreateAsset<ArenaData>("Assets/ScriptbleObjects/Data/Arena_Swamp.asset");
            ConfigureArenaAsset(
                swampArena,
                "arena_swamp",
                "Гиблые топи",
                "Мрачное болото с топкой трясиной, сильно замедляющей наступающие отряды.",
                true,
                0,
                swampTerrain,
                mireTerrain,
                7,
                2,
                new[] { swampTreeMoss, treeDead },
                new Color(0.24f, 0.36f, 0.22f, 0.26f),
                defaultWaves);

            // 8. Register all 3 arenas in MainMenu scene's ArenaSelectionUI
            WireMainMenuArenas(plainsArena, desertArena, swampArena);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BiomeSetupUtility] All 3 arenas (Plains, Desert, Swamp) and tilesets configured successfully!");
        }

        private static Dictionary<int, Sprite> SliceLikeGrass(string targetTexPath, string prefix)
        {
            var grassImporter = AssetImporter.GetAtPath(GrassTexPath) as TextureImporter;
            var targetImporter = AssetImporter.GetAtPath(targetTexPath) as TextureImporter;
            if (grassImporter == null || targetImporter == null)
            {
                Debug.LogError($"[BiomeSetupUtility] Missing TextureImporter for {GrassTexPath} or {targetTexPath}");
                return new Dictionary<int, Sprite>();
            }

            targetImporter.textureType = TextureImporterType.Sprite;
            targetImporter.spriteImportMode = SpriteImportMode.Multiple;
            targetImporter.spritePixelsToUnits = 16;
            targetImporter.filterMode = FilterMode.Point;
            targetImporter.mipmapEnabled = false;
            targetImporter.alphaIsTransparency = true;
            targetImporter.textureCompression = TextureImporterCompression.Uncompressed;

            var grassMeta = grassImporter.spritesheet;
            var newMeta = new SpriteMetaData[grassMeta.Length];
            for (int i = 0; i < grassMeta.Length; i++)
            {
                newMeta[i] = grassMeta[i];
                newMeta[i].name = $"{prefix}_{i}";
            }

#pragma warning disable CS0618
            targetImporter.spritesheet = newMeta;
#pragma warning restore CS0618
            targetImporter.SaveAndReimport();

            var result = new Dictionary<int, Sprite>(newMeta.Length);
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(targetTexPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s)
                {
                    int idx = ExtractTrailingIndex(s.name);
                    if (idx >= 0) result[idx] = s;
                }
            }
            return result;
        }

        private static RuleTile CreateRuleTileFromGrass(string dstPath, Dictionary<int, Sprite> targetSprites)
        {
            string dir = Path.GetDirectoryName(dstPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var grassRule = AssetDatabase.LoadAssetAtPath<RuleTile>(GrassRuleTilePath);
            if (grassRule == null)
            {
                Debug.LogError($"[BiomeSetupUtility] Grass RuleTile not found at {GrassRuleTilePath}");
                return null;
            }

            AssetDatabase.DeleteAsset(dstPath);
            AssetDatabase.CopyAsset(GrassRuleTilePath, dstPath);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);

            var newRule = AssetDatabase.LoadAssetAtPath<RuleTile>(dstPath);
            if (newRule == null) return null;

            if (newRule.m_DefaultSprite != null)
            {
                int idx = ExtractTrailingIndex(newRule.m_DefaultSprite.name);
                if (idx >= 0 && targetSprites.TryGetValue(idx, out Sprite mapped))
                {
                    newRule.m_DefaultSprite = mapped;
                }
                else if (targetSprites.TryGetValue(0, out Sprite fallback))
                {
                    newRule.m_DefaultSprite = fallback;
                }
            }

            for (int r = 0; r < newRule.m_TilingRules.Count; r++)
            {
                var rule = newRule.m_TilingRules[r];
                for (int s = 0; s < rule.m_Sprites.Length; s++)
                {
                    Sprite orig = rule.m_Sprites[s];
                    if (orig == null) continue;
                    int idx = ExtractTrailingIndex(orig.name);
                    if (idx >= 0 && targetSprites.TryGetValue(idx, out Sprite mapped))
                    {
                        rule.m_Sprites[s] = mapped;
                    }
                }
            }

            EditorUtility.SetDirty(newRule);
            return newRule;
        }

        private static Tile CreateSingleTile(string texPath, string tileAssetPath)
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = 16;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
            Tile tile = LoadOrCreateAsset<Tile>(tileAssetPath);
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = Tile.ColliderType.Sprite;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Sprite ConfigurePropSprite(string texPath)
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = 64;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0.12f);
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        }

        private static TerrainType CreateOrUpdateTerrain(string path, string id, bool walkable, float moveCost, TileBase tile)
        {
            TerrainType terrain = LoadOrCreateAsset<TerrainType>(path);
            var so = new SerializedObject(terrain);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_walkable").boolValue = walkable;
            so.FindProperty("_moveCost").floatValue = moveCost;
            so.FindProperty("_tile").objectReferenceValue = tile;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(terrain);
            return terrain;
        }

        private static void ConfigureArenaAsset(
            ArenaData arena,
            string id,
            string arenaName,
            string description,
            bool unlocked,
            int diamondCost,
            TerrainType defaultTerrain,
            TerrainType hazardTerrain,
            int hazardPatchCount,
            int hazardPatchRadius,
            Sprite[] propSprites,
            Color fogColor,
            List<WaveConfig> waveConfigs)
        {
            var so = new SerializedObject(arena);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_arenaName").stringValue = arenaName;
            so.FindProperty("_description").stringValue = description;
            so.FindProperty("_sceneName").stringValue = "SampleScene";
            so.FindProperty("_unlockedByDefault").boolValue = unlocked;
            so.FindProperty("_diamondCost").intValue = diamondCost;
            so.FindProperty("_defaultTerrain").objectReferenceValue = defaultTerrain;
            so.FindProperty("_hazardTerrain").objectReferenceValue = hazardTerrain;
            so.FindProperty("_hazardPatchCount").intValue = hazardPatchCount;
            so.FindProperty("_hazardPatchRadius").intValue = hazardPatchRadius;
            so.FindProperty("_fogColor").colorValue = fogColor;

            var propsProp = so.FindProperty("_propSprites");
            propsProp.ClearArray();
            if (propSprites != null)
            {
                for (int i = 0; i < propSprites.Length; i++)
                {
                    if (propSprites[i] == null) continue;
                    int idx = propsProp.arraySize;
                    propsProp.InsertArrayElementAtIndex(idx);
                    propsProp.GetArrayElementAtIndex(idx).objectReferenceValue = propSprites[i];
                }
            }

            var wavesProp = so.FindProperty("_waveConfigs");
            wavesProp.ClearArray();
            if (waveConfigs != null)
            {
                for (int i = 0; i < waveConfigs.Count; i++)
                {
                    if (waveConfigs[i] == null) continue;
                    int idx = wavesProp.arraySize;
                    wavesProp.InsertArrayElementAtIndex(idx);
                    wavesProp.GetArrayElementAtIndex(idx).objectReferenceValue = waveConfigs[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(arena);
        }

        private static List<WaveConfig> LoadDefaultWaves()
        {
            var list = new List<WaveConfig>();
            string[] paths =
            {
                "Assets/ScriptbleObjects/WaveConfig/Wave_01.asset",
                "Assets/ScriptbleObjects/WaveConfig/Wave_02.asset",
                "Assets/ScriptbleObjects/WaveConfig/Wave_03.asset",
                "Assets/ScriptbleObjects/WaveConfig/Wave_04.asset",
                "Assets/ScriptbleObjects/WaveConfig/Wave_05_Boss.asset"
            };
            foreach (string p in paths)
            {
                var w = AssetDatabase.LoadAssetAtPath<WaveConfig>(p);
                if (w != null) list.Add(w);
            }
            return list;
        }

        private static void WireMainMenuArenas(ArenaData plains, ArenaData desert, ArenaData swamp)
        {
            string mainMenuPath = "Assets/Scenes/MainMenu.unity";
            var currentScene = EditorSceneManager.GetActiveScene();
            string prevPath = currentScene.path;

            var menuScene = EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
            var arenaUI = Object.FindFirstObjectByType<ArenaSelectionUI>(FindObjectsInactive.Include);
            if (arenaUI != null)
            {
                var so = new SerializedObject(arenaUI);
                var listProp = so.FindProperty("_allArenas");
                listProp.ClearArray();
                foreach (var a in new[] { plains, desert, swamp })
                {
                    if (a == null) continue;
                    int idx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(idx);
                    listProp.GetArrayElementAtIndex(idx).objectReferenceValue = a;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(arenaUI);
                EditorSceneManager.SaveScene(menuScene);
            }

            if (!string.IsNullOrEmpty(prevPath) && prevPath != mainMenuPath)
            {
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static int ExtractTrailingIndex(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            int underscore = name.LastIndexOf('_');
            if (underscore < 0 || underscore + 1 >= name.Length) return -1;
            return int.TryParse(name.Substring(underscore + 1), out int idx) ? idx : -1;
        }

        private static void BuildTutorialOverlayUI(TutorialOverlayUI overlay, Transform parent)
        {
            var rootGo = new GameObject("TutorialRoot");
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backdropBlocker = rootGo.AddComponent<Image>();
            backdropBlocker.color = new Color(0f, 0f, 0f, 0f);
            backdropBlocker.raycastTarget = false;

            var frameGo = new GameObject("HighlightFrame");
            frameGo.transform.SetParent(rootRt, false);
            var highlightFrame = frameGo.AddComponent<RectTransform>();
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.color = new Color(1f, 0.85f, 0.25f, 0.35f);
            frameImg.raycastTarget = false;

            var arrowGo = new GameObject("PointerArrow");
            arrowGo.transform.SetParent(rootRt, false);
            var pointerArrow = arrowGo.AddComponent<RectTransform>();
            pointerArrow.sizeDelta = new Vector2(48f, 48f);
            var arrowTxt = arrowGo.AddComponent<TextMeshProUGUI>();
            arrowTxt.text = "▼";
            arrowTxt.fontSize = 36;
            arrowTxt.alignment = TextAlignmentOptions.Center;
            arrowTxt.color = new Color(1f, 0.88f, 0.3f, 1f);
            arrowTxt.raycastTarget = false;

            var cardGo = new GameObject("TutorialCard");
            cardGo.transform.SetParent(rootRt, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 1f);
            cardRt.anchorMax = new Vector2(0.5f, 1f);
            cardRt.pivot = new Vector2(0.5f, 1f);
            cardRt.anchoredPosition = new Vector2(0f, -155f);
            cardRt.sizeDelta = new Vector2(580f, 225f);

            var cardImg = cardGo.AddComponent<Image>();
            cardImg.color = new Color(0.08f, 0.10f, 0.14f, 0.94f);
            cardImg.raycastTarget = true;

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.68f, 0.28f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            var cardLayout = cardGo.AddComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(20, 20, 14, 14);
            cardLayout.spacing = 8f;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            TMP_Text stepCounterText = CreateTutorialText("StepCounter", cardRt, 15, new Color(0.7f, 0.78f, 0.88f), 22f);
            TMP_Text titleText = CreateTutorialText("Title", cardRt, 23, new Color(1f, 0.88f, 0.4f), 30f);
            titleText.fontStyle = FontStyles.Bold;

            TMP_Text descriptionText = CreateTutorialText("Description", cardRt, 18, Color.white, 86f, flexibleHeight: true);
            descriptionText.textWrappingMode = TextWrappingModes.Normal;
            descriptionText.alignment = TextAlignmentOptions.TopLeft;

            var btnRowGo = new GameObject("ButtonsRow");
            btnRowGo.transform.SetParent(cardRt, false);
            var btnRowRt = btnRowGo.AddComponent<RectTransform>();
            var btnRowLe = btnRowGo.AddComponent<LayoutElement>();
            btnRowLe.minHeight = 40f;
            btnRowLe.preferredHeight = 40f;

            var btnRowLayout = btnRowGo.AddComponent<HorizontalLayoutGroup>();
            btnRowLayout.spacing = 12f;
            btnRowLayout.childControlWidth = false;
            btnRowLayout.childControlHeight = true;
            btnRowLayout.childForceExpandWidth = false;
            btnRowLayout.childForceExpandHeight = true;

            Button skipButton = CreateTutorialButton("SkipButton", btnRowRt, "Пропустить", new Color(0.45f, 0.22f, 0.22f), 160f, out RectTransform skipRect);

            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(btnRowRt, false);
            var spacerLe = spacer.AddComponent<LayoutElement>();
            spacerLe.flexibleWidth = 1f;

            Button nextButton = CreateTutorialButton("NextButton", btnRowRt, "Далее", new Color(0.22f, 0.48f, 0.26f), 150f, out RectTransform nextRect);

            var so = new SerializedObject(overlay);
            so.FindProperty("_rootPanel").objectReferenceValue = rootGo;
            so.FindProperty("_backdropBlocker").objectReferenceValue = backdropBlocker;
            so.FindProperty("_titleText").objectReferenceValue = titleText;
            so.FindProperty("_descriptionText").objectReferenceValue = descriptionText;
            so.FindProperty("_stepCounterText").objectReferenceValue = stepCounterText;
            so.FindProperty("_nextButton").objectReferenceValue = nextButton;
            so.FindProperty("_nextButtonRect").objectReferenceValue = nextRect;
            so.FindProperty("_skipButton").objectReferenceValue = skipButton;
            so.FindProperty("_skipButtonRect").objectReferenceValue = skipRect;
            so.FindProperty("_highlightFrame").objectReferenceValue = highlightFrame;
            so.FindProperty("_pointerArrow").objectReferenceValue = pointerArrow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text CreateTutorialText(string name, RectTransform parent, float size, Color color, float preferredHeight, bool flexibleHeight = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            if (flexibleHeight) le.flexibleHeight = 1f;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateTutorialButton(string name, RectTransform parent, string label, Color bgColor, float width, out RectTransform rt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            rt = go.AddComponent<RectTransform>();
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(rt, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 16;
            txt.color = Color.white;
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            return btn;
        }
    }
}
