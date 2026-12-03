using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Game.Data;
using Game.UI.MainMenu;
using TMPro;

namespace Game.Editor
{
    public static class MenuDioramaSetup
    {
        private const string AnimFolder = "Assets/Visual/Animaton/MenuDiorama";
        private const string PrefabPath = "Assets/Prefabs/MenuDiorama.prefab";

        [MenuItem("Tools/GIGA/Setup Menu Diorama")]
        public static void SetupMenuDiorama()
        {
            if (!Directory.Exists(AnimFolder))
            {
                Directory.CreateDirectory(AnimFolder);
            }

            // 1. Build AnimatorController & 5 AnimationClips
            string ctrlPath = $"{AnimFolder}/MenuDioramaController.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

            AnimationClip[] clips =
            {
                CreateClashClip(),
                CreateChaseEnemiesClip(),
                CreateChaseAllyClip(),
                CreateMeteorStrikeClip(),
                CreateSheepGoldRushClip()
            };

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            for (int i = 0; i < clips.Length; i++)
            {
                AnimatorState state = sm.AddState(clips[i].name);
                state.motion = clips[i];
                if (i == 0) sm.defaultState = state;
            }
            EditorUtility.SetDirty(controller);

            // 2. Build MenuDiorama.prefab
            var root = new GameObject("MenuDiorama");
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var dioramaCtrl = root.AddComponent<MenuDioramaController>();
            var dioramaSo = new SerializedObject(dioramaCtrl);
            dioramaSo.FindProperty("_animator").objectReferenceValue = animator;
            dioramaSo.ApplyModifiedPropertiesWithoutUndo();

            // Tilemap background
            BuildTilemapBackground(root.transform);

            // Actors
            var actors = new Transform[8];
            actors[0] = CreateActor(root.transform, "Ally_1", "Assets/Visual/Sprite/Units/unit_swordsman.png", 10, 1.3f);
            actors[1] = CreateActor(root.transform, "Ally_2", "Assets/Visual/Sprite/Units/unit_archer.png", 10, 1.3f);
            actors[2] = CreateActor(root.transform, "Ally_Cyclops", "Assets/Visual/Sprite/Units/unit_cyclops.png", 12, 2.0f);
            actors[3] = CreateActor(root.transform, "Enemy_1", "Assets/Visual/Sprite/Enemies/enemy_regular.png", 10, 1.3f);
            actors[4] = CreateActor(root.transform, "Enemy_2", "Assets/Visual/Sprite/Enemies/enemy_fast.png", 10, 1.3f);
            actors[5] = CreateActor(root.transform, "Enemy_Boss", "Assets/Visual/Sprite/Enemies/enemy_boss.png", 12, 2.0f);
            actors[6] = CreateActor(root.transform, "Meteor", "Assets/Visual/Sprite/HUD/Processed/spell_meteor.png", 15, 2.2f);
            actors[7] = CreateActor(root.transform, "SheepCoin", "Assets/Visual/Sprite/Units/unit_sheep.png", 11, 1.1f);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // 3. Place in MainMenu.unity & make TitlePanel backdrop semi-transparent
            string prevScene = EditorSceneManager.GetActiveScene().path;
            string menuPath = "Assets/Scenes/MainMenu.unity";
            var menuScene = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);

            var existing = Object.FindAnyObjectByType<MenuDioramaController>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            PrefabUtility.InstantiatePrefab(savedPrefab, menuScene);

            // Ensure Main Camera is at Z = -10 so Z = 0 diorama is not clipped by nearClipPlane
            var mainCam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (mainCam != null && mainCam.transform.position.z >= -0.5f)
            {
                Vector3 camPos = mainCam.transform.position;
                camPos.z = -10f;
                mainCam.transform.position = camPos;
                EditorUtility.SetDirty(mainCam.transform);
            }

            // Ensure TitlePanel background lets the diorama show through
            var titlePanel = GameObject.Find("TitlePanel");
            if (titlePanel != null && titlePanel.TryGetComponent<Image>(out var bgImg))
            {
                Color c = bgImg.color;
                if (c.a > 0.45f)
                {
                    c.a = 0.35f;
                    bgImg.color = c;
                    EditorUtility.SetDirty(bgImg);
                }
            }

            EditorSceneManager.SaveScene(menuScene);
            if (!string.IsNullOrEmpty(prevScene) && prevScene != menuPath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MenuDioramaSetup] MenuDiorama.prefab with 5 random scenarios placed in MainMenu.unity!");
        }

        [MenuItem("Tools/GIGA/Fix Menu Buttons & Knight Panel")]
        public static void FixMenuButtonsAndKnightPanel()
        {
            // 1. Ensure all 5 KnightData assets have their sprites from Assets/Visual/Sprite/Knights/
            var knightSprites = new Dictionary<string, string>
            {
                { "Assets/ScriptbleObjects/Data/DefaultKnight.asset", "Assets/Visual/Sprite/Knights/knight_hador.png" },
                { "Assets/ScriptbleObjects/Data/Knight_Finrod.asset", "Assets/Visual/Sprite/Knights/knight_finrod.png" },
                { "Assets/ScriptbleObjects/Data/Knight_Borin.asset", "Assets/Visual/Sprite/Knights/knight_borin.png" },
                { "Assets/ScriptbleObjects/Data/Knight_Aradan.asset", "Assets/Visual/Sprite/Knights/knight_aradan.png" },
                { "Assets/ScriptbleObjects/Data/Knight_Baron.asset", "Assets/Visual/Sprite/Knights/knight_baron.png" }
            };

            foreach (var kvp in knightSprites)
            {
                var knight = AssetDatabase.LoadAssetAtPath<KnightData>(kvp.Key);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(kvp.Value);
                if (knight != null && sprite != null)
                {
                    var kSo = new SerializedObject(knight);
                    kSo.FindProperty("_portrait").objectReferenceValue = sprite;
                    kSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(knight);
                }
            }

            // 2. Open MainMenu.unity (reuse active scene if already open so Editor reflects changes immediately)
            string prevScene = EditorSceneManager.GetActiveScene().path;
            string menuPath = "Assets/Scenes/MainMenu.unity";
            var menuScene = prevScene == menuPath
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);

            Sprite panelFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Visual/Sprite/HUD/Processed/panel_frame_dark.png");
            Sprite slotFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Visual/Sprite/HUD/Processed/slot_frame.png");

            // 3. Reset all buttons with sprites back to original sprite color (Color.white)
            int resetCount = 0;
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                var img = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
                if (img != null && img.sprite != null)
                {
                    img.color = Color.white;
                    var cb = btn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
                    cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
                    cb.selectedColor = Color.white;
                    btn.colors = cb;
                    EditorUtility.SetDirty(img);
                    EditorUtility.SetDirty(btn);
                    resetCount++;
                }
            }

            // 4. Redesign KnightPanel layout with stone frame card (panel_frame_dark) + portrait (slot_frame) + clickable cards bar
            var knightUI = Object.FindAnyObjectByType<KnightSelectionUI>(FindObjectsInactive.Include);
            if (knightUI != null)
            {
                var uiSo = new SerializedObject(knightUI);
                Transform panelTr = knightUI.transform;

                // Ensure KnightDetailCard stone frame container
                Transform detailTr = panelTr.Find("KnightDetailCard");
                GameObject detailGo = detailTr != null ? detailTr.gameObject : new GameObject("KnightDetailCard");
                if (detailTr == null) detailGo.transform.SetParent(panelTr, false);
                detailGo.transform.SetAsFirstSibling();
                var detailRt = GetOrAdd<RectTransform>(detailGo);
                detailRt.anchorMin = new Vector2(0.14f, 0.43f);
                detailRt.anchorMax = new Vector2(0.86f, 0.86f);
                detailRt.offsetMin = Vector2.zero;
                detailRt.offsetMax = Vector2.zero;

                var detailImg = GetOrAdd<Image>(detailGo);
                if (panelFrameSprite != null)
                {
                    detailImg.sprite = panelFrameSprite;
                    detailImg.type = panelFrameSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    detailImg.color = Color.white;
                }
                else
                {
                    detailImg.color = new Color(0.10f, 0.12f, 0.17f, 0.94f);
                }
                detailImg.raycastTarget = false;

                // Remove old loose PortraitFrame if it was directly under KnightPanel
                Transform oldFrame = panelTr.Find("PortraitFrame");
                if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);

                // Create/configure PortraitFrame inside left side of KnightDetailCard
                Transform frameTr = detailGo.transform.Find("PortraitFrame");
                GameObject frameGo = frameTr != null ? frameTr.gameObject : new GameObject("PortraitFrame");
                if (frameTr == null) frameGo.transform.SetParent(detailGo.transform, false);
                var frameRt = GetOrAdd<RectTransform>(frameGo);
                frameRt.anchorMin = new Vector2(0.04f, 0.16f);
                frameRt.anchorMax = new Vector2(0.30f, 0.84f);
                frameRt.offsetMin = Vector2.zero;
                frameRt.offsetMax = Vector2.zero;

                var frameImg = GetOrAdd<Image>(frameGo);
                if (slotFrameSprite != null)
                {
                    frameImg.sprite = slotFrameSprite;
                    frameImg.type = slotFrameSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    frameImg.color = Color.white;
                }
                else
                {
                    frameImg.color = new Color(0.09f, 0.11f, 0.16f, 0.90f);
                }

                Transform portTr = frameGo.transform.Find("PortraitImage");
                GameObject portGo = portTr != null ? portTr.gameObject : new GameObject("PortraitImage");
                if (portTr == null) portGo.transform.SetParent(frameGo.transform, false);
                var portRt = GetOrAdd<RectTransform>(portGo);
                portRt.anchorMin = new Vector2(0.10f, 0.10f);
                portRt.anchorMax = new Vector2(0.90f, 0.90f);
                portRt.offsetMin = Vector2.zero;
                portRt.offsetMax = Vector2.zero;

                var portImg = GetOrAdd<Image>(portGo);
                portImg.color = Color.white;
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;

                uiSo.FindProperty("_portraitImage").objectReferenceValue = portImg;

                // Position text fields cleanly inside the right side of KnightDetailCard (x: 0.39 .. 0.83 on KnightPanel)
                SetRectAnchors(uiSo.FindProperty("_nameText").objectReferenceValue as Component,
                    new Vector2(0.38f, 0.76f), new Vector2(0.83f, 0.83f), TextAlignmentOptions.Left, 28f, new Color(1f, 0.86f, 0.35f));
                SetRectAnchors(uiSo.FindProperty("_titleText").objectReferenceValue as Component,
                    new Vector2(0.38f, 0.70f), new Vector2(0.83f, 0.76f), TextAlignmentOptions.Left, 20f, new Color(0.68f, 0.86f, 1f));
                SetRectAnchors(uiSo.FindProperty("_quoteText").objectReferenceValue as Component,
                    new Vector2(0.38f, 0.62f), new Vector2(0.83f, 0.69f), TextAlignmentOptions.TopLeft, 16f, new Color(0.82f, 0.82f, 0.85f));
                SetRectAnchors(uiSo.FindProperty("_statsText").objectReferenceValue as Component,
                    new Vector2(0.38f, 0.54f), new Vector2(0.83f, 0.61f), TextAlignmentOptions.TopLeft, 17f, new Color(0.62f, 0.95f, 0.62f));
                SetRectAnchors(uiSo.FindProperty("_skillsText").objectReferenceValue as Component,
                    new Vector2(0.38f, 0.45f), new Vector2(0.83f, 0.54f), TextAlignmentOptions.TopLeft, 15f, Color.white);

                // Bring text objects in front of KnightDetailCard
                foreach (string propName in new[] { "_nameText", "_titleText", "_quoteText", "_statsText", "_skillsText" })
                {
                    if (uiSo.FindProperty(propName).objectReferenceValue is Component c)
                    {
                        c.transform.SetAsLastSibling();
                    }
                }

                // Create KnightCardsBar strip across the middle-bottom (y: 0.21 .. 0.41)
                Transform barTr = panelTr.Find("KnightCardsBar");
                GameObject barGo = barTr != null ? barTr.gameObject : new GameObject("KnightCardsBar");
                if (barTr == null) barGo.transform.SetParent(panelTr, false);
                var barRt = GetOrAdd<RectTransform>(barGo);
                barRt.anchorMin = new Vector2(0.14f, 0.21f);
                barRt.anchorMax = new Vector2(0.86f, 0.41f);
                barRt.offsetMin = Vector2.zero;
                barRt.offsetMax = Vector2.zero;

                var hlg = GetOrAdd<HorizontalLayoutGroup>(barGo);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                uiSo.FindProperty("_cardsContainer").objectReferenceValue = barGo.transform;

                // Hide old Prev/Next arrows since cards are directly clickable
                if (uiSo.FindProperty("_prevButton").objectReferenceValue is Component prevComp)
                    prevComp.gameObject.SetActive(false);
                if (uiSo.FindProperty("_nextButton").objectReferenceValue is Component nextComp)
                    nextComp.gameObject.SetActive(false);

                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(knightUI);
                knightUI.RefreshDisplay();
            }

            // 5. Style ArenaPanel & WeaponPanel with the same stone frame + portrait/icon + clickable cards bar
            var arenaUI = Object.FindAnyObjectByType<ArenaSelectionUI>(FindObjectsInactive.Include);
            if (arenaUI != null)
            {
                StyleSimpleSelectionPanel(
                    arenaUI,
                    "ArenaDetailCard",
                    "ArenaCardsBar",
                    "_previewImage",
                    "_nameText",
                    "_descriptionText",
                    panelFrameSprite,
                    slotFrameSprite);
                arenaUI.RefreshDisplay();
            }

            var weaponUI = Object.FindAnyObjectByType<WeaponSelectionUI>(FindObjectsInactive.Include);
            if (weaponUI != null)
            {
                StyleSimpleSelectionPanel(
                    weaponUI,
                    "WeaponDetailCard",
                    "WeaponCardsBar",
                    "_iconImage",
                    "_nameText",
                    "_descriptionText",
                    panelFrameSprite,
                    slotFrameSprite);
                weaponUI.RefreshDisplay();

                SetupSeparateDifficultyScreen(weaponUI.transform.parent, weaponUI.transform, panelFrameSprite, slotFrameSprite);
            }

            // 6. Place title_logo.png on TitlePanel in place of plain text title
            SetupTitleLogo();

            EditorSceneManager.SaveScene(menuScene);
            if (!string.IsNullOrEmpty(prevScene) && prevScene != menuPath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MenuDioramaSetup] Reset {resetCount} sprite buttons to white and updated KnightPanel layout!");
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent<T>(out var comp) ? comp : go.AddComponent<T>();
        }

        private static void StyleSimpleSelectionPanel(
            MonoBehaviour uiComponent,
            string detailCardName,
            string cardsBarName,
            string iconFieldName,
            string nameFieldName,
            string descFieldName,
            Sprite panelFrameSprite,
            Sprite slotFrameSprite,
            float cardMinY = 0.45f,
            float cardMaxY = 0.84f,
            float barMinY = 0.22f,
            float barMaxY = 0.43f)
        {
            var uiSo = new SerializedObject(uiComponent);
            Transform panelTr = uiComponent.transform;

            Transform detailTr = panelTr.Find(detailCardName);
            GameObject detailGo = detailTr != null ? detailTr.gameObject : new GameObject(detailCardName);
            if (detailTr == null) detailGo.transform.SetParent(panelTr, false);
            detailGo.transform.SetAsFirstSibling();
            var detailRt = GetOrAdd<RectTransform>(detailGo);
            detailRt.anchorMin = new Vector2(0.14f, cardMinY);
            detailRt.anchorMax = new Vector2(0.86f, cardMaxY);
            detailRt.offsetMin = Vector2.zero;
            detailRt.offsetMax = Vector2.zero;

            var detailImg = GetOrAdd<Image>(detailGo);
            if (panelFrameSprite != null)
            {
                detailImg.sprite = panelFrameSprite;
                detailImg.type = panelFrameSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                detailImg.color = Color.white;
            }
            else
            {
                detailImg.color = new Color(0.10f, 0.12f, 0.17f, 0.94f);
            }
            detailImg.raycastTarget = false;

            Transform frameTr = detailGo.transform.Find("IconFrame");
            GameObject frameGo = frameTr != null ? frameTr.gameObject : new GameObject("IconFrame");
            if (frameTr == null) frameGo.transform.SetParent(detailGo.transform, false);
            var frameRt = GetOrAdd<RectTransform>(frameGo);
            frameRt.anchorMin = new Vector2(0.05f, 0.16f);
            frameRt.anchorMax = new Vector2(0.31f, 0.84f);
            frameRt.offsetMin = Vector2.zero;
            frameRt.offsetMax = Vector2.zero;

            var frameImg = GetOrAdd<Image>(frameGo);
            if (slotFrameSprite != null)
            {
                frameImg.sprite = slotFrameSprite;
                frameImg.type = slotFrameSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                frameImg.color = Color.white;
            }
            else
            {
                frameImg.color = new Color(0.09f, 0.11f, 0.16f, 0.90f);
            }

            Transform iconTr = frameGo.transform.Find("IconImage");
            GameObject iconGo = iconTr != null ? iconTr.gameObject : new GameObject("IconImage");
            if (iconTr == null) iconGo.transform.SetParent(frameGo.transform, false);
            var iconRt = GetOrAdd<RectTransform>(iconGo);
            iconRt.anchorMin = new Vector2(0.10f, 0.10f);
            iconRt.anchorMax = new Vector2(0.90f, 0.90f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            var iconImg = GetOrAdd<Image>(iconGo);
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var iconProp = uiSo.FindProperty(iconFieldName);
            if (iconProp != null) iconProp.objectReferenceValue = iconImg;

            float cardH = cardMaxY - cardMinY;
            SetRectAnchors(uiSo.FindProperty(nameFieldName)?.objectReferenceValue as Component,
                new Vector2(0.39f, cardMinY + cardH * 0.65f), new Vector2(0.83f, cardMaxY - cardH * 0.10f), TextAlignmentOptions.Left, 28f, new Color(1f, 0.86f, 0.35f));
            SetRectAnchors(uiSo.FindProperty(descFieldName)?.objectReferenceValue as Component,
                new Vector2(0.39f, cardMinY + cardH * 0.12f), new Vector2(0.83f, cardMinY + cardH * 0.62f), TextAlignmentOptions.TopLeft, 18f, Color.white);

            foreach (string propName in new[] { nameFieldName, descFieldName })
            {
                if (uiSo.FindProperty(propName)?.objectReferenceValue is Component c)
                {
                    c.transform.SetAsLastSibling();
                }
            }

            Transform barTr = panelTr.Find(cardsBarName);
            GameObject barGo = barTr != null ? barTr.gameObject : new GameObject(cardsBarName);
            if (barTr == null) barGo.transform.SetParent(panelTr, false);
            var barRt = GetOrAdd<RectTransform>(barGo);
            barRt.anchorMin = new Vector2(0.14f, barMinY);
            barRt.anchorMax = new Vector2(0.86f, barMaxY);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            var hlg = GetOrAdd<HorizontalLayoutGroup>(barGo);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var cardsProp = uiSo.FindProperty("_cardsContainer");
            if (cardsProp != null) cardsProp.objectReferenceValue = barGo.transform;

            if (uiSo.FindProperty("_prevButton")?.objectReferenceValue is Component prevComp)
                prevComp.gameObject.SetActive(false);
            if (uiSo.FindProperty("_nextButton")?.objectReferenceValue is Component nextComp)
                nextComp.gameObject.SetActive(false);

            uiSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(uiComponent);
        }

        private static void SetupSeparateDifficultyScreen(Transform canvasTransform, Transform weaponPanel, Sprite panelFrameSprite, Sprite slotFrameSprite)
        {
            if (canvasTransform == null) return;

            var menuMgr = Object.FindAnyObjectByType<MainMenuManager>(FindObjectsInactive.Include);

            // 1. Hide any old DifficultySelectionUI widgets on WeaponPanel
            var oldDiffs = Object.FindObjectsByType<DifficultySelectionUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var old in oldDiffs)
            {
                if (old == null || old.gameObject.name == "DifficultyPanel") continue;
                var oldSo = new SerializedObject(old);
                foreach (string f in new[] { "_baseButton", "_hardButton", "_legendaryButton", "_descriptionText" })
                {
                    if (oldSo.FindProperty(f)?.objectReferenceValue is Component c)
                    {
                        c.gameObject.SetActive(false);
                    }
                }
                if (old.transform != weaponPanel && old.transform.IsChildOf(weaponPanel))
                {
                    old.gameObject.SetActive(false);
                }
                else
                {
                    Object.DestroyImmediate(old);
                }
            }

            // 2. Create/reuse DifficultyPanel under Canvas
            Transform diffTr = canvasTransform.Find("DifficultyPanel");
            GameObject diffGo = diffTr != null ? diffTr.gameObject : new GameObject("DifficultyPanel");
            if (diffTr == null) diffGo.transform.SetParent(canvasTransform, false);

            var diffRt = GetOrAdd<RectTransform>(diffGo);
            diffRt.anchorMin = Vector2.zero;
            diffRt.anchorMax = Vector2.one;
            diffRt.offsetMin = Vector2.zero;
            diffRt.offsetMax = Vector2.zero;

            var diffUI = GetOrAdd<DifficultySelectionUI>(diffGo);

            // Header label
            Transform headerTr = diffGo.transform.Find("Header");
            GameObject headerGo = headerTr != null ? headerTr.gameObject : new GameObject("Header");
            if (headerTr == null) headerGo.transform.SetParent(diffGo.transform, false);
            var hRt = GetOrAdd<RectTransform>(headerGo);
            hRt.anchorMin = new Vector2(0.2f, 0.86f);
            hRt.anchorMax = new Vector2(0.8f, 0.94f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            var hTmp = GetOrAdd<TextMeshProUGUI>(headerGo);
            hTmp.text = "ВЫБОР СЛОЖНОСТИ";
            hTmp.fontSize = 36f;
            hTmp.fontStyle = FontStyles.Bold;
            hTmp.color = new Color(1f, 0.84f, 0.30f);
            hTmp.alignment = TextAlignmentOptions.Center;

            // Title & Description texts
            var titleTmp = EnsureLabel(diffGo.transform, "DifficultyTitle", 28f, new Color(1f, 0.86f, 0.35f), TextAlignmentOptions.Left);
            var descTmp = EnsureLabel(diffGo.transform, "DifficultyDesc", 18f, Color.white, TextAlignmentOptions.TopLeft);

            var diffSo = new SerializedObject(diffUI);
            diffSo.FindProperty("_titleText").objectReferenceValue = titleTmp;
            diffSo.FindProperty("_descriptionText").objectReferenceValue = descTmp;
            diffSo.FindProperty("_baseIcon").objectReferenceValue = LoadDifficultySprite("Assets/Visual/Sprite/HUD/difficulty_base.png");
            diffSo.FindProperty("_hardIcon").objectReferenceValue = LoadDifficultySprite("Assets/Visual/Sprite/HUD/difficulty_hard.png");
            diffSo.FindProperty("_legendaryIcon").objectReferenceValue = LoadDifficultySprite("Assets/Visual/Sprite/HUD/difficulty_legendary.png");
            diffSo.ApplyModifiedPropertiesWithoutUndo();

            StyleSimpleSelectionPanel(
                diffUI,
                "DifficultyDetailCard",
                "DifficultyCardsBar",
                "_previewImage",
                "_titleText",
                "_descriptionText",
                panelFrameSprite,
                slotFrameSprite);

            // 3. Move/clone StartRunBtn onto DifficultyPanel, and turn WeaponPanel's button into Next -> Difficulty
            if (menuMgr != null)
            {
                var mgrSo = new SerializedObject(menuMgr);
                mgrSo.FindProperty("_difficultySelectionPanel").objectReferenceValue = diffGo;

                var startBtn = mgrSo.FindProperty("_startRunButton").objectReferenceValue as Button;
                if (startBtn != null)
                {
                    if (startBtn.transform.IsChildOf(weaponPanel))
                    {
                        // Clone a new StartRun button for DifficultyPanel, and turn the WeaponPanel one into _weaponToDifficultyButton
                        GameObject newStartGo = Object.Instantiate(startBtn.gameObject, diffGo.transform, false);
                        newStartGo.name = "StartRunBtn";
                        var newStartBtn = newStartGo.GetComponent<Button>();
                        if (newStartBtn.GetComponentInChildren<TMP_Text>() is TMP_Text stTxt) stTxt.text = "НАЧАТЬ ЗАБЕГ";
                        mgrSo.FindProperty("_startRunButton").objectReferenceValue = newStartBtn;

                        if (startBtn.GetComponentInChildren<TMP_Text>() is TMP_Text wpTxt) wpTxt.text = "ДАЛЕЕ К СЛОЖНОСТИ ->";
                        mgrSo.FindProperty("_weaponToDifficultyButton").objectReferenceValue = startBtn;
                    }
                    else
                    {
                        startBtn.transform.SetParent(diffGo.transform, false);
                    }
                }

                mgrSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menuMgr);
            }

            diffGo.SetActive(false);
            diffUI.RefreshDisplay();
            EditorUtility.SetDirty(diffUI);
        }

        private static void SetupTitleLogo()
        {
            Sprite logoSprite = LoadDifficultySprite("Assets/Visual/Sprite/HUD/title_logo.png");
            if (logoSprite == null) return;

            var titlePanel = GameObject.Find("TitlePanel");
            if (titlePanel == null) return;

            // Hide old plain text title/subtitle on TitlePanel if present
            foreach (var tmp in titlePanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp.GetComponentInParent<Button>() != null) continue;
                tmp.gameObject.SetActive(false);
            }

            Transform logoTr = titlePanel.transform.Find("TitleLogo");
            GameObject logoGo = logoTr != null ? logoTr.gameObject : new GameObject("TitleLogo");
            if (logoTr == null) logoGo.transform.SetParent(titlePanel.transform, false);

            var rt = GetOrAdd<RectTransform>(logoGo);
            rt.anchorMin = new Vector2(0.24f, 0.58f);
            rt.anchorMax = new Vector2(0.76f, 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = GetOrAdd<Image>(logoGo);
            img.sprite = logoSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;

            EditorUtility.SetDirty(logoGo);
        }

        private static Sprite LoadDifficultySprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static TMP_Text EnsureLabel(Transform parent, string name, float fontSize, Color color, TextAlignmentOptions align)
        {
            Transform tr = parent.Find(name);
            GameObject go = tr != null ? tr.gameObject : new GameObject(name);
            if (tr == null) go.transform.SetParent(parent, false);
            GetOrAdd<RectTransform>(go);
            var tmp = GetOrAdd<TextMeshProUGUI>(go);
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetRectAnchors(Component comp, Vector2 min, Vector2 max, TextAlignmentOptions align, float fontSize, Color color)
        {
            if (comp == null) return;
            if (comp.TryGetComponent<RectTransform>(out var rt))
            {
                rt.anchorMin = min;
                rt.anchorMax = max;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(rt);
            }
            if (comp is TMP_Text tmp)
            {
                tmp.alignment = align;
                tmp.fontSize = fontSize;
                tmp.color = color;
                EditorUtility.SetDirty(tmp);
            }
        }

        private static void BuildTilemapBackground(Transform parent)
        {
            var gridGo = new GameObject("DioramaGrid");
            gridGo.transform.SetParent(parent, false);
            gridGo.AddComponent<Grid>();

            var tmGo = new GameObject("GroundTilemap");
            tmGo.transform.SetParent(gridGo.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            var tmr = tmGo.AddComponent<TilemapRenderer>();
            tmr.sortingOrder = -10;

            TileBase grassTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Visual/Sprite/Tiles/Tilesets/Grass/Grass.asset");
            if (grassTile != null)
            {
                for (int y = -7; y <= 7; y++)
                {
                    for (int x = -14; x <= 14; x++)
                    {
                        tm.SetTile(new Vector3Int(x, y, 0), grassTile);
                    }
                }
            }

            // Decorative trees around edges
            CreateProp(parent, "Deco_Tree_L1", "Assets/Visual/Sprite/Environment/tree_oak_dark.png", new Vector3(-7.5f, 2.8f, 0f), 1.4f, 2);
            CreateProp(parent, "Deco_Tree_L2", "Assets/Visual/Sprite/Environment/tree_pine_dark.png", new Vector3(-6.2f, -3.2f, 0f), 1.3f, 2);
            CreateProp(parent, "Deco_Tree_R1", "Assets/Visual/Sprite/Environment/tree_oak_dark.png", new Vector3(7.2f, 2.5f, 0f), 1.5f, 2);
            CreateProp(parent, "Deco_Tree_R2", "Assets/Visual/Sprite/Environment/tree_pine_dark.png", new Vector3(6.4f, -3.1f, 0f), 1.3f, 2);
        }

        private static void CreateProp(Transform parent, string name, string spritePath, Vector3 pos, float scale, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = sortOrder;
        }

        private static Transform CreateActor(Transform parent, string name, string spritePath, int sortOrder, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-20f, 0f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = sortOrder;
            return go.transform;
        }

        // Scenario 1: Allies & Enemies clash in the center then scatter
        private static AnimationClip CreateClashClip()
        {
            var clip = NewClip("Diorama_01_Clash", 4.5f);
            HideAllExcept(clip, new[] { "Ally_1", "Ally_2", "Enemy_1", "Enemy_2" }, 4.5f);

            SetMoveXWithFlip(clip, "Ally_1", -11f, -0.8f, 0f, 1.6f, -11f, 4.5f, false);
            SetHopY(clip, "Ally_1", -0.6f, 4.5f, 0.22f, 12);

            SetMoveXWithFlip(clip, "Ally_2", -12f, -1.6f, 0f, 1.6f, -12f, 4.5f, false);
            SetHopY(clip, "Ally_2", 0.7f, 4.5f, 0.22f, 10);

            SetMoveXWithFlip(clip, "Enemy_1", 11f, 0.8f, 0f, 1.6f, 11f, 4.5f, true);
            SetHopY(clip, "Enemy_1", -0.5f, 4.5f, 0.22f, 12);

            SetMoveXWithFlip(clip, "Enemy_2", 12f, 1.6f, 0f, 1.6f, 12f, 4.5f, true);
            SetHopY(clip, "Enemy_2", 0.6f, 4.5f, 0.22f, 10);

            return SaveClip(clip);
        }

        // Scenario 2: Enemies flee while giant Ally Cyclops chases them
        private static AnimationClip CreateChaseEnemiesClip()
        {
            var clip = NewClip("Diorama_02_ChaseEnemies", 4.0f);
            HideAllExcept(clip, new[] { "Enemy_1", "Enemy_2", "Ally_Cyclops" }, 4.0f);

            SetLinearMove(clip, "Enemy_1", -11f, 12f, 0f, 3.2f, false);
            SetHopY(clip, "Enemy_1", -0.4f, 3.5f, 0.24f, 14);

            SetLinearMove(clip, "Enemy_2", -10f, 12f, 0f, 2.9f, false);
            SetHopY(clip, "Enemy_2", 0.6f, 3.5f, 0.24f, 14);

            SetLinearMove(clip, "Ally_Cyclops", -13.5f, 11.5f, 0.3f, 3.9f, false);
            SetHopY(clip, "Ally_Cyclops", 0.0f, 4.0f, 0.20f, 8);

            return SaveClip(clip);
        }

        // Scenario 3: Lone Ally flees from Enemy Boss & squad
        private static AnimationClip CreateChaseAllyClip()
        {
            var clip = NewClip("Diorama_03_ChaseAlly", 4.0f);
            HideAllExcept(clip, new[] { "Ally_2", "Enemy_1", "Enemy_Boss" }, 4.0f);

            SetLinearMove(clip, "Ally_2", 11f, -12f, 0f, 3.0f, true);
            SetHopY(clip, "Ally_2", 0.1f, 3.2f, 0.24f, 14);

            SetLinearMove(clip, "Enemy_1", 12.5f, -11.5f, 0.2f, 3.6f, true);
            SetHopY(clip, "Enemy_1", -0.6f, 3.8f, 0.22f, 12);

            SetLinearMove(clip, "Enemy_Boss", 14f, -11.5f, 0.35f, 3.95f, true);
            SetHopY(clip, "Enemy_Boss", 0.4f, 4.0f, 0.18f, 8);

            return SaveClip(clip);
        }

        // Scenario 4: Enemies sneak to center, meteor drops from sky & scatters them
        private static AnimationClip CreateMeteorStrikeClip()
        {
            var clip = NewClip("Diorama_04_MeteorStrike", 4.2f);
            HideAllExcept(clip, new[] { "Enemy_1", "Enemy_2", "Meteor" }, 4.2f);

            SetMoveXWithFlip(clip, "Enemy_1", -11f, -0.6f, 0f, 2.0f, -12f, 4.2f, false);
            SetHopY(clip, "Enemy_1", -0.3f, 4.2f, 0.20f, 10);

            SetMoveXWithFlip(clip, "Enemy_2", 11f, 0.6f, 0f, 2.0f, 12f, 4.2f, true);
            SetHopY(clip, "Enemy_2", -0.1f, 4.2f, 0.20f, 10);

            // Meteor drops from y=10 to y=-0.2 at t=1.55..2.05
            var mx = AnimationCurve.Linear(0f, 0f, 4.2f, 0f);
            var my = MakeLinearCurve(
                new Keyframe(0f, 10f),
                new Keyframe(1.55f, 10f),
                new Keyframe(2.05f, -0.2f),
                new Keyframe(2.35f, -0.2f),
                new Keyframe(2.5f, 12f));
            clip.SetCurve("Meteor", typeof(Transform), "localPosition.x", mx);
            clip.SetCurve("Meteor", typeof(Transform), "localPosition.y", my);
            clip.SetCurve("Meteor", typeof(Transform), "localPosition.z", AnimationCurve.Linear(0f, 0f, 4.2f, 0f));

            return SaveClip(clip);
        }

        // Scenario 5: Sheep runs across the screen, allies & enemies chase it together
        private static AnimationClip CreateSheepGoldRushClip()
        {
            var clip = NewClip("Diorama_05_SheepGoldRush", 4.2f);
            HideAllExcept(clip, new[] { "SheepCoin", "Ally_1", "Enemy_1", "Enemy_2" }, 4.2f);

            SetLinearMove(clip, "SheepCoin", -11f, 12f, 0f, 3.0f, false);
            SetHopY(clip, "SheepCoin", 0.2f, 3.2f, 0.30f, 14);

            SetLinearMove(clip, "Ally_1", -13f, 12f, 0.25f, 3.8f, false);
            SetHopY(clip, "Ally_1", -0.5f, 3.9f, 0.22f, 12);

            SetLinearMove(clip, "Enemy_1", -14f, 12f, 0.35f, 4.0f, false);
            SetHopY(clip, "Enemy_1", 0.8f, 4.0f, 0.22f, 12);

            SetLinearMove(clip, "Enemy_2", -14.5f, 12f, 0.45f, 4.15f, false);
            SetHopY(clip, "Enemy_2", -0.1f, 4.2f, 0.22f, 12);

            return SaveClip(clip);
        }

        private static AnimationClip NewClip(string name, float duration)
        {
            var clip = new AnimationClip { name = name, frameRate = 30f };
            var evt = new AnimationEvent { time = duration, functionName = "OnScenarioFinished" };
            AnimationUtility.SetAnimationEvents(clip, new[] { evt });
            return clip;
        }

        private static AnimationClip SaveClip(AnimationClip clip)
        {
            string path = $"{AnimFolder}/{clip.name}.anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void HideAllExcept(AnimationClip clip, string[] visibleNames, float duration)
        {
            string[] all = { "Ally_1", "Ally_2", "Ally_Cyclops", "Enemy_1", "Enemy_2", "Enemy_Boss", "Meteor", "SheepCoin" };
            var set = new HashSet<string>(visibleNames);
            foreach (string name in all)
            {
                float enabledVal = set.Contains(name) ? 1f : 0f;
                var curve = MakeConstantCurve(new Keyframe(0f, enabledVal), new Keyframe(duration, enabledVal));
                clip.SetCurve(name, typeof(SpriteRenderer), "m_Enabled", curve);
            }
        }

        private static void SetMoveXWithFlip(AnimationClip clip, string actor, float startX, float midX, float tStart, float tMid, float endX, float tEnd, bool startFlipped)
        {
            var cx = MakeLinearCurve(
                new Keyframe(tStart, startX),
                new Keyframe(tMid, midX),
                new Keyframe(tMid + 0.6f, midX),
                new Keyframe(tEnd, endX));
            clip.SetCurve(actor, typeof(Transform), "localPosition.x", cx);
            clip.SetCurve(actor, typeof(Transform), "localPosition.z", AnimationCurve.Linear(0f, 0f, tEnd, 0f));

            float f0 = startFlipped ? 1f : 0f;
            float f1 = startFlipped ? 0f : 1f;
            var flip = MakeConstantCurve(
                new Keyframe(tStart, f0),
                new Keyframe(tMid + 0.6f, f1),
                new Keyframe(tEnd, f1));
            clip.SetCurve(actor, typeof(SpriteRenderer), "m_FlipX", flip);
        }

        private static void SetLinearMove(AnimationClip clip, string actor, float startX, float endX, float tStart, float tEnd, bool flipX)
        {
            var cx = MakeLinearCurve(new Keyframe(0f, startX), new Keyframe(tStart, startX), new Keyframe(tEnd, endX));
            clip.SetCurve(actor, typeof(Transform), "localPosition.x", cx);
            clip.SetCurve(actor, typeof(Transform), "localPosition.z", AnimationCurve.Linear(0f, 0f, tEnd, 0f));

            float f = flipX ? 1f : 0f;
            var flip = MakeConstantCurve(new Keyframe(0f, f), new Keyframe(tEnd, f));
            clip.SetCurve(actor, typeof(SpriteRenderer), "m_FlipX", flip);
        }

        private static void SetHopY(AnimationClip clip, string actor, float baseY, float duration, float hopHeight, int hops)
        {
            var keys = new Keyframe[hops * 2 + 1];
            float step = duration / (hops * 2);
            for (int i = 0; i <= hops * 2; i++)
            {
                float y = (i % 2 == 1) ? baseY + hopHeight : baseY;
                keys[i] = new Keyframe(i * step, y);
            }
            clip.SetCurve(actor, typeof(Transform), "localPosition.y", MakeLinearCurve(keys));
        }

        private static AnimationCurve MakeLinearCurve(params Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        private static AnimationCurve MakeConstantCurve(params Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            }
            return curve;
        }
    }
}
