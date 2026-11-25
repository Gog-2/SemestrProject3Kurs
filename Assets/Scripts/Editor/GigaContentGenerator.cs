#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Game.Buildings;
using Game.Core;
using Game.Data;
using Game.Spells;
using Game.UI;
using Game.UI.BuildingUI;
using Game.UI.MainMenu;
using Game.UI.Shop;
using Game.UI.Tutorial;
using Game.UI.Views;
using Game.Upgrades;
using Game.WaveSystem;
using Game.Weapons;

namespace Game.Editor
{
    public static class GigaContentGenerator
    {
        [MenuItem("Tools/GIGA Generate All Content", false, 201)]
        public static string GenerateAllContent()
        {
            var log = new System.Text.StringBuilder();
            log.AppendLine("=== GIGA Generate All Content ===");

            GigaContentDataGenerator.GeneratedContent data = GigaContentDataGenerator.GenerateAllData(log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            WireHudPrefab(data, log);
            WireMainGamePrefab(log);
            AssetDatabase.SaveAssets();

            WireSampleScene(data, log);
            WireMainMenuScene(data, log);

            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            log.AppendLine("=== GIGA Content Generation Complete ===");
            Debug.Log(log.ToString());
            return log.ToString();
        }

        [MenuItem("Tools/UI/Apply Redesigned HUD", false, 210)]
        public static void ApplyRedesignedHudMenu()
        {
            var log = new System.Text.StringBuilder();
            ConfigureProcessedHudSprites(log);
            WireSpellDataIcons(log);
            WireHudPrefab(null, log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        [MenuItem("Tools/UI/Apply Shop & Slot Icons Only", false, 211)]
        public static void ApplyShopAndSlotIconsOnlyMenu()
        {
            const string hudPath = "Assets/Prefabs/HUD.prefab";
            GameObject hudRoot = PrefabUtility.LoadPrefabContents(hudPath);
            if (hudRoot == null) return;

            try
            {
                Transform ui = hudRoot.transform.Find("UI");
                if (ui == null) return;

                Sprite defaultBonusIcon = LoadProcessedSprite("icon_upgrade.png");

                // 1. Enlarge building offer icons & assign bonus icons in InRunShopUI without moving other HUD elements
                var shopUi = ui.GetComponentInChildren<InRunShopUI>(true);
                if (shopUi != null)
                {
                    var shopSo = new SerializedObject(shopUi);
                    if (defaultBonusIcon != null)
                    {
                        shopSo.FindProperty("_defaultBonusIcon").objectReferenceValue = defaultBonusIcon;
                    }

                    var bCards = shopSo.FindProperty("_buildingOfferCards");
                    for (int i = 0; i < bCards.arraySize; i++)
                    {
                        var iconObj = bCards.GetArrayElementAtIndex(i).FindPropertyRelative("IconImage").objectReferenceValue as Image;
                        if (iconObj != null)
                        {
                            iconObj.preserveAspect = true;
                            iconObj.rectTransform.sizeDelta = new Vector2(76f, 76f);
                            EditorUtility.SetDirty(iconObj);
                        }
                    }

                    var bonusCards = shopSo.FindProperty("_bonusOfferCards");
                    for (int i = 0; i < bonusCards.arraySize; i++)
                    {
                        var cardProp = bonusCards.GetArrayElementAtIndex(i);
                        var iconObj = cardProp.FindPropertyRelative("IconImage").objectReferenceValue as Image;
                        if (iconObj != null)
                        {
                            iconObj.preserveAspect = true;
                            iconObj.rectTransform.sizeDelta = new Vector2(52f, 52f);
                            if (defaultBonusIcon != null) iconObj.sprite = defaultBonusIcon;
                            EditorUtility.SetDirty(iconObj);
                        }
                    }

                    shopSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(shopUi);
                }

                // 2. Ensure BuildingSlotButton has Icon wired & sized
                var slotButtons = ui.GetComponentsInChildren<BuildingSlotButton>(true);
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    var btn = slotButtons[i];
                    var btnRt = btn.GetComponent<RectTransform>();
                    RectTransform iconRt = GigaAssetUtility.GetOrCreateRect(btnRt, "Icon");
                    iconRt.anchorMin = new Vector2(0.5f, 0.54f);
                    iconRt.anchorMax = new Vector2(0.5f, 0.54f);
                    iconRt.pivot = new Vector2(0.5f, 0.5f);
                    iconRt.anchoredPosition = Vector2.zero;
                    iconRt.sizeDelta = new Vector2(64f, 64f);
                    var iconImg = GigaAssetUtility.GetOrAddComponent<Image>(iconRt);
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;

                    var btnSo = new SerializedObject(btn);
                    btnSo.FindProperty("_iconImage").objectReferenceValue = iconImg;
                    btnSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(btn);
                }

                PrefabUtility.SaveAsPrefabAsset(hudRoot, hudPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[HUD] Updated shop icons (76x76), bonus icons, and {slotButtons.Length} BuildingSlotButton icons in HUD.prefab (custom layout preserved).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(hudRoot);
            }
        }

        private const string HudProcessedDir = "Assets/Visual/Sprite/HUD/Processed";

        private static Sprite LoadProcessedSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{HudProcessedDir}/{fileName}");
        }

        private static void ConfigureProcessedHudSprites(System.Text.StringBuilder log)
        {
            AssetDatabase.Refresh();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { HudProcessedDir });
            int count = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;

                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isSliced = fileName == "panel_frame_dark" || fileName == "slot_frame" || fileName == "btn_start_wave";

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = isSliced ? new Vector4(18f, 18f, 18f, 18f) : Vector4.zero;
                importer.SaveAndReimport();
                count++;
            }
            log.AppendLine($"[HUD] Configured {count} processed pixel-art UI sprites.");
        }

        private static void WireSpellDataIcons(System.Text.StringBuilder log)
        {
            var map = new (string assetPath, string spriteName)[]
            {
                ("Assets/ScriptbleObjects/Spells/Spell_Meteor.asset", "spell_meteor.png"),
                ("Assets/ScriptbleObjects/Spells/Spell_IceStorm.asset", "spell_icestorm.png"),
                ("Assets/ScriptbleObjects/Spells/Spell_HeavenlyWrath.asset", "spell_lightning.png"),
                ("Assets/ScriptbleObjects/Spells/Spell_NewLife.asset", "spell_heal.png"),
                ("Assets/ScriptbleObjects/Spells/Spell_DeadLegion.asset", "spell_legion.png")
            };

            int wired = 0;
            for (int i = 0; i < map.Length; i++)
            {
                var spell = AssetDatabase.LoadAssetAtPath<SpellData>(map[i].assetPath);
                Sprite icon = LoadProcessedSprite(map[i].spriteName);
                if (spell == null || icon == null) continue;

                var so = new SerializedObject(spell);
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(spell);
                wired++;
            }
            log.AppendLine($"[HUD] Wired {wired}/5 SpellData icons.");
        }

        private static void WireHudPrefab(GigaContentDataGenerator.GeneratedContent? data, System.Text.StringBuilder log)
        {
            const string hudPath = "Assets/Prefabs/HUD.prefab";
            GameObject hudRoot = PrefabUtility.LoadPrefabContents(hudPath);
            if (hudRoot == null)
            {
                log.AppendLine($"[WARN] Could not load {hudPath}");
                return;
            }

            try
            {
                Transform ui = hudRoot.transform.Find("UI");
                if (ui == null)
                {
                    log.AppendLine("[WARN] HUD/UI child missing!");
                    return;
                }

                TMP_FontAsset font = GigaAssetUtility.FindCyrillicFont(ui);

                WireTopLeftCastleAndWallet(ui, log);
                WireWaveTimerButton(ui, font, log);
                WireUpgradeSelectionModal(ui, font, log);
                WirePauseAudioSliders(ui, font, log);
                WireSpellPanel(ui, font, log);
                var poolConfig = data.HasValue && data.Value.PoolConfig != null
                    ? data.Value.PoolConfig
                    : GigaContentDataGenerator.LoadPoolConfig();
                WireInRunShopModal(ui, poolConfig, font, log);
                WireBottomHudLayout(ui, log);
                WireHUDControlBar(ui, font, log);
                WireBuildingTooltip(ui, font, log);
                WireBuildingContextMenu(ui, log);

                PrefabUtility.SaveAsPrefabAsset(hudRoot, hudPath);
                log.AppendLine("[HUD] Saved updated HUD.prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(hudRoot);
            }
        }

        private static void SetTutorialTarget(Component target, TutorialTargetId id)
        {
            if (target == null) return;
            var tt = GigaAssetUtility.GetOrAddComponent<TutorialTarget>(target.transform);
            tt.SetTargetId(id);
            EditorUtility.SetDirty(tt);
        }

        private static Image GetOrCreateBackgroundImage(RectTransform parent)
        {
            if (parent == null) return null;
            var existingImg = parent.GetComponent<Image>();
            if (existingImg != null) return existingImg;

            // Cannot add Image if another Graphic (e.g. TextMeshProUGUI) is already on this GameObject
            if (parent.GetComponent<Graphic>() != null)
            {
                RectTransform bgRt = GigaAssetUtility.GetOrCreateRect(parent, "Background");
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
                bgRt.SetAsFirstSibling();
                return GigaAssetUtility.GetOrAddComponent<Image>(bgRt);
            }

            return GigaAssetUtility.GetOrAddComponent<Image>(parent);
        }

        private static void ApplySlicedSprite(Image img, Sprite sprite, Color fallbackColor)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        private static void WireTopLeftCastleAndWallet(Transform ui, System.Text.StringBuilder log)
        {
            Sprite panelFrame = LoadProcessedSprite("panel_frame_dark.png");
            Sprite heartSprite = LoadProcessedSprite("icon_heart.png");
            Sprite coinSprite = LoadProcessedSprite("icon_coin.png");
            Sprite diamondSprite = LoadProcessedSprite("icon_diamond.png");

            var castleHp = ui.GetComponentInChildren<CastleHealthBar>(true);
            if (castleHp != null)
            {
                var rt = castleHp.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(18f, -14f);
                rt.sizeDelta = new Vector2(440f, 56f);

                if (heartSprite != null)
                {
                    RectTransform heartRt = GigaAssetUtility.GetOrCreateRect(rt, "HeartIcon");
                    heartRt.anchorMin = new Vector2(0f, 0.5f);
                    heartRt.anchorMax = new Vector2(0f, 0.5f);
                    heartRt.pivot = new Vector2(0f, 0.5f);
                    heartRt.anchoredPosition = new Vector2(-10f, 0f);
                    heartRt.sizeDelta = new Vector2(52f, 52f);
                    var heartImg = GigaAssetUtility.GetOrAddComponent<Image>(heartRt);
                    heartImg.sprite = heartSprite;
                    heartImg.preserveAspect = true;
                    heartImg.raycastTarget = false;
                }

                TMP_Text hpLabel = castleHp.GetComponentInChildren<TMP_Text>(true);
                if (hpLabel != null) hpLabel.fontSize = 22f;

                SetTutorialTarget(castleHp, TutorialTargetId.TopBar_CastleHP);
                EditorUtility.SetDirty(rt);
            }

            var walletUi = ui.GetComponentInChildren<WalletUI>(true);
            if (walletUi != null)
            {
                var rt = walletUi.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(18f, -76f);
                rt.sizeDelta = new Vector2(440f, 52f);

                var bg = GetOrCreateBackgroundImage(rt);
                ApplySlicedSprite(bg, panelFrame, new Color(0.08f, 0.10f, 0.14f, 0.88f));
                if (bg != null) bg.raycastTarget = false;

                if (coinSprite != null)
                {
                    RectTransform coinRt = GigaAssetUtility.GetOrCreateRect(rt, "CoinIcon");
                    coinRt.anchorMin = new Vector2(0f, 0.5f);
                    coinRt.anchorMax = new Vector2(0f, 0.5f);
                    coinRt.pivot = new Vector2(0f, 0.5f);
                    coinRt.anchoredPosition = new Vector2(14f, 0f);
                    coinRt.sizeDelta = new Vector2(34f, 34f);
                    var coinImg = GigaAssetUtility.GetOrAddComponent<Image>(coinRt);
                    coinImg.sprite = coinSprite;
                    coinImg.preserveAspect = true;
                    coinImg.raycastTarget = false;
                }

                if (diamondSprite != null)
                {
                    RectTransform diaRt = GigaAssetUtility.GetOrCreateRect(rt, "DiamondIcon");
                    diaRt.anchorMin = new Vector2(0.5f, 0.5f);
                    diaRt.anchorMax = new Vector2(0.5f, 0.5f);
                    diaRt.pivot = new Vector2(0f, 0.5f);
                    diaRt.anchoredPosition = new Vector2(12f, 0f);
                    diaRt.sizeDelta = new Vector2(34f, 34f);
                    var diaImg = GigaAssetUtility.GetOrAddComponent<Image>(diaRt);
                    diaImg.sprite = diamondSprite;
                    diaImg.preserveAspect = true;
                    diaImg.raycastTarget = false;
                }

                TMP_Text[] texts = walletUi.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    texts[i].fontSize = 23f;
                    texts[i].fontStyle = FontStyles.Bold;
                    texts[i].raycastTarget = false;
                    var trt = texts[i].rectTransform;
                    if (i == 0)
                    {
                        texts[i].text = "100";
                        trt.anchorMin = new Vector2(0f, 0f);
                        trt.anchorMax = new Vector2(0.48f, 1f);
                        trt.offsetMin = new Vector2(56f, 4f);
                        trt.offsetMax = new Vector2(-4f, -4f);
                        texts[i].alignment = TextAlignmentOptions.Left;
                    }
                    else if (i == 1)
                    {
                        texts[i].text = "0";
                        trt.anchorMin = new Vector2(0.5f, 0f);
                        trt.anchorMax = new Vector2(1f, 1f);
                        trt.offsetMin = new Vector2(54f, 4f);
                        trt.offsetMax = new Vector2(-10f, -4f);
                        texts[i].alignment = TextAlignmentOptions.Left;
                    }
                }

                SetTutorialTarget(walletUi, TutorialTargetId.TopBar_Wallet);
                EditorUtility.SetDirty(rt);
            }
            log.AppendLine("[HUD] Wired top-left CastleHealthBar + WalletUI with pixel-art icons.");
        }

        private static void WireWaveTimerButton(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            var waveTimerUi = ui.GetComponentInChildren<WaveTimerUI>(true);
            if (waveTimerUi == null) return;

            var timerRt = waveTimerUi.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0.5f, 1f);
            timerRt.anchorMax = new Vector2(0.5f, 1f);
            timerRt.pivot = new Vector2(0.5f, 1f);
            timerRt.anchoredPosition = new Vector2(0f, -14f);
            timerRt.sizeDelta = new Vector2(480f, 88f);

            // If a TextMeshProUGUI is directly on WaveTimerUI root, move it to a child TimerLabel so Background renders behind text
            var rootTmp = timerRt.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset resolvedFont = rootTmp != null && rootTmp.font != null ? rootTmp.font : font;
            if (rootTmp != null)
            {
                Object.DestroyImmediate(rootTmp);
            }

            // Remove stale Background child if root can now hold Image directly
            Transform oldBg = timerRt.Find("Background");
            if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);

            var timerBg = GigaAssetUtility.GetOrAddComponent<Image>(timerRt);
            ApplySlicedSprite(timerBg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.08f, 0.10f, 0.14f, 0.90f));
            timerBg.raycastTarget = false;

            TMP_Text timerLabel = GigaAssetUtility.CreateOrUpdateLabel(
                timerRt,
                "TimerLabel",
                "01:00",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-28f, -16f),
                22f,
                Color.white,
                resolvedFont);
            timerLabel.fontStyle = FontStyles.Bold;
            timerLabel.raycastTarget = false;
            timerLabel.transform.SetAsLastSibling();

            SetTutorialTarget(waveTimerUi, TutorialTargetId.TopBar_WaveTimer);
            EditorUtility.SetDirty(timerRt);

            var (startBtn, _) = GigaAssetUtility.CreateOrUpdateButton(
                ui,
                "StartWaveBtn",
                "НАЧАТЬ ВОЛНУ [ПРОБЕЛ]",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -108f),
                new Vector2(380f, 56f),
                20f,
                new Color(0.14f, 0.52f, 0.24f, 1f),
                resolvedFont);
            ApplySlicedSprite(startBtn.GetComponent<Image>(), LoadProcessedSprite("btn_start_wave.png"), new Color(0.14f, 0.52f, 0.24f, 1f));

            SetTutorialTarget(startBtn, TutorialTargetId.TopBar_StartWaveButton);

            var timerView = GigaAssetUtility.GetOrAddComponent<WaveTimerView>(timerRt);
            timerView.InitializeReferences(timerLabel, startBtn);
            EditorUtility.SetDirty(timerView);

            var so = new SerializedObject(waveTimerUi);
            so.FindProperty("_timerText").objectReferenceValue = timerLabel;
            so.FindProperty("_startWaveButton").objectReferenceValue = startBtn;
            so.FindProperty("_view").objectReferenceValue = timerView;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(waveTimerUi);
            log.AppendLine("[HUD] Wired WaveTimerUI + WaveTimerView top-center (480x88) + StartWaveBtn.");
        }

        private static void WireUpgradeSelectionModal(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            Transform panel = ui.Find("UpgradeSelectionPanel");
            if (panel == null) return;

            var selUi = panel.GetComponent<UpgradeSelectionUI>();
            if (selUi == null) return;

            // Keep UpgradeSelectionPanel active at root, controlled cleanly via CanvasGroup (alpha=0 when closed)
            panel.gameObject.SetActive(true);
            var panelBg = panel.GetComponent<Image>();
            if (panelBg != null) panelBg.color = new Color(0.03f, 0.04f, 0.07f, 0.84f);

            var cg = GigaAssetUtility.GetOrAddComponent<CanvasGroup>(panel);
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            EditorUtility.SetDirty(panel.gameObject);

            Sprite panelFrame = LoadProcessedSprite("panel_frame_dark.png");
            Sprite slotFrame = LoadProcessedSprite("slot_frame.png");
            Sprite greenBtnSprite = LoadProcessedSprite("btn_start_wave.png");

            RectTransform cardsStage = GigaAssetUtility.GetOrCreateRect(panel, "CardsStage");
            cardsStage.anchorMin = Vector2.zero;
            cardsStage.anchorMax = Vector2.one;
            cardsStage.offsetMin = Vector2.zero;
            cardsStage.offsetMax = Vector2.zero;

            string[] toReparent = { "Header", "CardsContainer", "SkipButton" };
            for (int i = 0; i < toReparent.Length; i++)
            {
                Transform child = panel.Find(toReparent[i]);
                if (child != null) child.SetParent(cardsStage, false);
            }

            // Chest stage
            RectTransform chestStage = GigaAssetUtility.GetOrCreateRect(panel, "ChestStage");
            chestStage.anchorMin = new Vector2(0.5f, 0.5f);
            chestStage.anchorMax = new Vector2(0.5f, 0.5f);
            chestStage.anchoredPosition = Vector2.zero;
            chestStage.sizeDelta = new Vector2(540f, 340f);
            var chestImg = GigaAssetUtility.GetOrAddComponent<Image>(chestStage);
            ApplySlicedSprite(chestImg, panelFrame, new Color(0.28f, 0.18f, 0.08f, 0.96f));
            var chestBtn = GigaAssetUtility.GetOrAddComponent<Button>(chestStage);
            chestBtn.targetGraphic = chestImg;

            Sprite chestRewardSprite = LoadProcessedSprite("chest_reward.png");
            if (chestRewardSprite != null)
            {
                RectTransform chestIconRt = GigaAssetUtility.GetOrCreateRect(chestStage, "ChestIcon");
                chestIconRt.anchorMin = new Vector2(0.5f, 0.64f);
                chestIconRt.anchorMax = new Vector2(0.5f, 0.64f);
                chestIconRt.pivot = new Vector2(0.5f, 0.5f);
                chestIconRt.anchoredPosition = Vector2.zero;
                chestIconRt.sizeDelta = new Vector2(150f, 150f);
                var chestIconImg = GigaAssetUtility.GetOrAddComponent<Image>(chestIconRt);
                chestIconImg.sprite = chestRewardSprite;
                chestIconImg.preserveAspect = true;
                chestIconImg.raycastTarget = false;
            }

            TMP_Text chestPrompt = GigaAssetUtility.CreateOrUpdateLabel(
                chestStage,
                "PromptText",
                "НАГРАДА ЗАМКА!\n<size=68%>Нажмите на сундук, чтобы открыть</size>",
                new Vector2(0f, 0f),
                new Vector2(1f, 0.40f),
                Vector2.zero,
                new Vector2(-36f, -16f),
                24f,
                new Color(1f, 0.88f, 0.35f, 1f),
                font);
            chestStage.gameObject.SetActive(false);

            UpgradeCardUI[] cards = cardsStage.GetComponentsInChildren<UpgradeCardUI>(true);
            for (int i = 0; i < cards.Length; i++)
            {
                var cardRt = cards[i].GetComponent<RectTransform>();
                if (cardRt != null) cardRt.sizeDelta = new Vector2(310f, 430f);

                var cardImg = cards[i].GetComponent<Image>();
                ApplySlicedSprite(cardImg, panelFrame, new Color(0.12f, 0.14f, 0.20f, 0.96f));

                var btn = cards[i].GetComponentInChildren<Button>(true);
                if (btn != null && btn.gameObject != cards[i].gameObject)
                {
                    ApplySlicedSprite(btn.GetComponent<Image>(), greenBtnSprite != null ? greenBtnSprite : slotFrame, new Color(0.18f, 0.48f, 0.26f, 1f));
                }
                EditorUtility.SetDirty(cards[i]);
            }

            Transform skipTf = cardsStage.Find("SkipButton");
            Button skipBtn = skipTf != null ? skipTf.GetComponent<Button>() : null;
            if (skipBtn != null)
            {
                ApplySlicedSprite(skipBtn.GetComponent<Image>(), slotFrame, new Color(0.24f, 0.26f, 0.32f, 0.95f));
            }

            var so = new SerializedObject(selUi);
            so.FindProperty("_panelRoot").objectReferenceValue = null; // CanvasGroup handles hiding cleanly without unsubscribing Awake
            so.FindProperty("_chestStageRoot").objectReferenceValue = chestStage.gameObject;
            so.FindProperty("_chestButton").objectReferenceValue = chestBtn;
            so.FindProperty("_chestPromptText").objectReferenceValue = chestPrompt;
            so.FindProperty("_cardsStageRoot").objectReferenceValue = cardsStage.gameObject;
            if (skipBtn != null) so.FindProperty("_skipButton").objectReferenceValue = skipBtn;
            var cardsProp = so.FindProperty("_cards");
            cardsProp.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(selUi);
            log.AppendLine($"[HUD] Wired UpgradeSelectionUI ChestStage + CardsStage ({cards.Length} cards).");
        }

        private static void WirePauseAudioSliders(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            Transform pausePanel = ui.Find("PausePanel");
            if (pausePanel == null) return;
            var pauseUi = pausePanel.GetComponent<PauseUI>();
            if (pauseUi == null) return;

            var backdrop = pausePanel.GetComponent<Image>();
            if (backdrop != null) backdrop.color = new Color(0.03f, 0.04f, 0.07f, 0.82f);

            RectTransform windowBg = GigaAssetUtility.GetOrCreateRect(pausePanel, "PauseWindowBg");
            windowBg.anchorMin = new Vector2(0.5f, 0.5f);
            windowBg.anchorMax = new Vector2(0.5f, 0.5f);
            windowBg.pivot = new Vector2(0.5f, 0.5f);
            windowBg.anchoredPosition = new Vector2(0f, -18f);
            windowBg.sizeDelta = new Vector2(600f, 660f);
            windowBg.SetAsFirstSibling();
            var windowImg = GigaAssetUtility.GetOrAddComponent<Image>(windowBg);
            ApplySlicedSprite(windowImg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.10f, 0.12f, 0.16f, 0.96f));
            windowImg.raycastTarget = false;

            Sprite slotFrame = LoadProcessedSprite("slot_frame.png");
            Sprite greenBtn = LoadProcessedSprite("btn_start_wave.png");
            Button[] buttons = pausePanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                bool isResume = buttons[i].name.Contains("Resume");
                ApplySlicedSprite(buttons[i].GetComponent<Image>(), isResume && greenBtn != null ? greenBtn : slotFrame,
                    isResume ? new Color(0.16f, 0.50f, 0.24f, 1f) : new Color(0.20f, 0.24f, 0.32f, 1f));
            }

            GigaAssetUtility.CreateOrUpdateLabel(pausePanel, "MusicLabel", "Музыка",
                new Vector2(0.37f, 0.24f), new Vector2(0.37f, 0.24f), Vector2.zero, new Vector2(140f, 34f), 18f, Color.white, font, TextAlignmentOptions.Right);
            Slider musicSlider = GigaAssetUtility.CreateOrUpdateSlider(pausePanel, "MusicSlider",
                new Vector2(0.52f, 0.24f), new Vector2(0.52f, 0.24f), new Vector2(240f, 28f), new Color(0.25f, 0.72f, 0.95f, 1f));
            TMP_Text musicVal = GigaAssetUtility.CreateOrUpdateLabel(pausePanel, "MusicValue", "80%",
                new Vector2(0.64f, 0.24f), new Vector2(0.64f, 0.24f), Vector2.zero, new Vector2(70f, 34f), 18f, Color.white, font, TextAlignmentOptions.Left);

            GigaAssetUtility.CreateOrUpdateLabel(pausePanel, "SfxLabel", "Звуки",
                new Vector2(0.37f, 0.16f), new Vector2(0.37f, 0.16f), Vector2.zero, new Vector2(140f, 34f), 18f, Color.white, font, TextAlignmentOptions.Right);
            Slider sfxSlider = GigaAssetUtility.CreateOrUpdateSlider(pausePanel, "SfxSlider",
                new Vector2(0.52f, 0.16f), new Vector2(0.52f, 0.16f), new Vector2(240f, 28f), new Color(0.95f, 0.68f, 0.22f, 1f));
            TMP_Text sfxVal = GigaAssetUtility.CreateOrUpdateLabel(pausePanel, "SfxValue", "80%",
                new Vector2(0.64f, 0.16f), new Vector2(0.64f, 0.16f), Vector2.zero, new Vector2(70f, 34f), 18f, Color.white, font, TextAlignmentOptions.Left);

            var so = new SerializedObject(pauseUi);
            so.FindProperty("_musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("_sfxSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("_musicValueText").objectReferenceValue = musicVal;
            so.FindProperty("_sfxValueText").objectReferenceValue = sfxVal;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pauseUi);
            log.AppendLine("[HUD] Added Music & SFX sliders to PauseUI.");
        }

        private static void WireSpellPanel(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            RectTransform rt = GigaAssetUtility.GetOrCreateRect(ui, "SpellPanel");
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-166f, 16f);
            rt.sizeDelta = new Vector2(590f, 122f);

            var bg = GigaAssetUtility.GetOrAddComponent<Image>(rt);
            ApplySlicedSprite(bg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.08f, 0.10f, 0.14f, 0.90f));

            var layout = GigaAssetUtility.GetOrAddComponent<HorizontalLayoutGroup>(rt);
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var panel = GigaAssetUtility.GetOrAddComponent<SpellPanelUI>(rt);
            SetTutorialTarget(panel, TutorialTargetId.BottomBar_SpellPanel);
            var so = new SerializedObject(panel);
            so.FindProperty("_slotsContainer").objectReferenceValue = rt;
            so.FindProperty("_slotFrameSprite").objectReferenceValue = LoadProcessedSprite("slot_frame.png");
            if (font != null) so.FindProperty("_fontOverride").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel);
            log.AppendLine("[HUD] Wired SpellPanelUI bottom-right (-134, 16).");
        }

        private static void WireInRunShopModal(Transform ui, BuildingPoolConfig poolConfig, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            RectTransform controllerRt = GigaAssetUtility.GetOrCreateRect(ui, "InRunShopSystem");
            controllerRt.anchorMin = Vector2.zero;
            controllerRt.anchorMax = Vector2.one;
            controllerRt.offsetMin = Vector2.zero;
            controllerRt.offsetMax = Vector2.zero;
            var shopUi = GigaAssetUtility.GetOrAddComponent<InRunShopUI>(controllerRt);

            var (openBtn, openBtnText) = GigaAssetUtility.CreateOrUpdateButton(
                controllerRt, "OpenShopBtn", "",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-436f, -16f), new Vector2(70f, 70f),
                14f, new Color(0.68f, 0.48f, 0.14f, 1f), font);
            var openBtnRt = openBtn.GetComponent<RectTransform>();
            openBtnRt.pivot = new Vector2(1f, 1f);
            openBtnRt.anchoredPosition = new Vector2(-436f, -16f);
            Sprite shopSprite = LoadProcessedSprite("btn_shop.png");
            if (shopSprite != null)
            {
                var shopImg = openBtn.GetComponent<Image>();
                shopImg.sprite = shopSprite;
                shopImg.preserveAspect = true;
                shopImg.color = Color.white;
            }
            else if (openBtnText != null)
            {
                openBtnText.text = "Магазин";
            }
            SetTutorialTarget(openBtn, TutorialTargetId.TopBar_ShopButton);

            RectTransform modal = GigaAssetUtility.GetOrCreateRect(controllerRt, "ShopModalPanel");
            modal.anchorMin = new Vector2(0.5f, 0.5f);
            modal.anchorMax = new Vector2(0.5f, 0.5f);
            modal.pivot = new Vector2(0.5f, 0.5f);
            modal.anchoredPosition = Vector2.zero;
            modal.sizeDelta = new Vector2(1140f, 680f);
            var modalImg = GigaAssetUtility.GetOrAddComponent<Image>(modal);
            ApplySlicedSprite(modalImg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.10f, 0.11f, 0.15f, 0.96f));

            GigaAssetUtility.CreateOrUpdateLabel(modal, "Title", "МАГАЗИН ПЕРЕРЫВА",
                new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(520f, 42f),
                28f, new Color(1f, 0.85f, 0.35f, 1f), font);

            GigaAssetUtility.CreateOrUpdateLabel(modal, "BuildingsSectionHeader", "ПЛАНЫ ПОСТРОЕК (мгновенное пополнение)",
                new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(700f, 28f),
                17f, new Color(0.8f, 0.88f, 1f, 1f), font);

            var buildingCards = new InRunShopUI.OfferCardWidgets[4];
            for (int i = 0; i < 4; i++)
            {
                float anchorX = 0.145f + i * 0.236f;
                buildingCards[i] = CreateShopOfferCard(modal, $"BuildingOffer_{i}", new Vector2(anchorX, 0.64f), new Vector2(230f, 220f), new Color(0.16f, 0.20f, 0.28f, 1f), font);
            }

            GigaAssetUtility.CreateOrUpdateLabel(modal, "BonusesSectionHeader", "МАЛЫЕ БОНУСЫ",
                new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(500f, 28f),
                17f, new Color(1f, 0.82f, 0.45f, 1f), font);

            var bonusCards = new InRunShopUI.OfferCardWidgets[2];
            for (int i = 0; i < 2; i++)
            {
                float anchorX = i == 0 ? 0.32f : 0.68f;
                bonusCards[i] = CreateShopOfferCard(modal, $"BonusOffer_{i}", new Vector2(anchorX, 0.26f), new Vector2(340f, 145f), new Color(0.22f, 0.18f, 0.14f, 1f), font);
            }

            var (closeBtn, _) = GigaAssetUtility.CreateOrUpdateButton(
                modal, "CloseBtn", "Закрыть",
                new Vector2(0.5f, 0.07f), new Vector2(0.5f, 0.07f), Vector2.zero, new Vector2(220f, 44f),
                20f, new Color(0.45f, 0.20f, 0.20f, 1f), font);

            modal.gameObject.SetActive(false);

            shopUi.InitializeReferences(poolConfig, modal.gameObject, openBtn, openBtnText, closeBtn, buildingCards, bonusCards);
            EditorUtility.SetDirty(shopUi);
            log.AppendLine("[HUD] Wired InRunShopUI (OpenBtn + 4 Building + 2 Bonus cards).");
        }

        private static void WireHUDControlBar(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            RectTransform rt = GigaAssetUtility.GetOrCreateRect(ui, "HUDControlBar");
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-18f, -16f);
            rt.sizeDelta = new Vector2(404f, 70f);

            var layout = GigaAssetUtility.GetOrAddComponent<HorizontalLayoutGroup>(rt);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var (speedBtn, speedText) = GigaAssetUtility.CreateOrUpdateButton(
                rt, "SpeedBtn", "1x",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 52f),
                20f, new Color(0.18f, 0.22f, 0.30f, 0.94f), font);
            SetTutorialTarget(speedBtn, TutorialTargetId.TopBar_SpeedButton);

            var (hpBtn, hpText) = GigaAssetUtility.CreateOrUpdateButton(
                rt, "HpModeBtn", "HP: Урон",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(168f, 52f),
                18f, new Color(0.18f, 0.28f, 0.36f, 0.94f), font);
            SetTutorialTarget(hpBtn, TutorialTargetId.TopBar_HpModeButton);

            var (pauseBtn, pauseText) = GigaAssetUtility.CreateOrUpdateButton(
                rt, "PauseBtn", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f),
                15f, new Color(0.24f, 0.26f, 0.34f, 0.94f), font);
            Sprite pauseSprite = LoadProcessedSprite("btn_pause.png");
            if (pauseSprite != null)
            {
                var pauseImg = pauseBtn.GetComponent<Image>();
                pauseImg.sprite = pauseSprite;
                pauseImg.preserveAspect = true;
                pauseImg.color = Color.white;
            }
            else if (pauseText != null)
            {
                pauseText.text = "Пауза";
            }
            SetTutorialTarget(pauseBtn, TutorialTargetId.TopBar_PauseButton);

            var controlBar = GigaAssetUtility.GetOrAddComponent<HUDControlBarUI>(rt);
            controlBar.InitializeReferences(
                speedBtn, speedText, speedBtn.GetComponent<Image>(),
                hpBtn, hpText, hpBtn.GetComponent<Image>(),
                pauseBtn);
            EditorUtility.SetDirty(controlBar);
            log.AppendLine("[HUD] Wired HUDControlBarUI top-right.");
        }

        private static void WireBuildingTooltip(Transform ui, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            RectTransform rt = GigaAssetUtility.GetOrCreateRect(ui, "BuildingTooltip");
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(18f, 150f);
            rt.sizeDelta = new Vector2(520f, 126f);

            var bg = GigaAssetUtility.GetOrAddComponent<Image>(rt);
            ApplySlicedSprite(bg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.08f, 0.10f, 0.14f, 0.94f));
            bg.raycastTarget = false;

            var cg = GigaAssetUtility.GetOrAddComponent<CanvasGroup>(rt);
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            TMP_Text title = GigaAssetUtility.CreateOrUpdateLabel(rt, "Title", "Башня",
                new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f), Vector2.zero, new Vector2(416f, 26f),
                18f, Color.white, font, TextAlignmentOptions.Left);
            TMP_Text stats = GigaAssetUtility.CreateOrUpdateLabel(rt, "Stats", "HP: 200  •  Урон: 20",
                new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(416f, 22f),
                14f, new Color(0.68f, 0.84f, 1f, 1f), font, TextAlignmentOptions.Left);
            TMP_Text desc = GigaAssetUtility.CreateOrUpdateLabel(rt, "Description", "",
                new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(416f, 22f),
                13f, new Color(0.84f, 0.87f, 0.92f, 1f), font, TextAlignmentOptions.Left);
            TMP_Text hint = GigaAssetUtility.CreateOrUpdateLabel(rt, "Hint", "ЛКМ — выбрать  •  ПКМ — продать",
                new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(416f, 20f),
                12f, new Color(0.95f, 0.82f, 0.35f, 1f), font, TextAlignmentOptions.Left);

            var tooltip = GigaAssetUtility.GetOrAddComponent<BuildingTooltipUI>(rt);
            tooltip.InitializeReferences(cg, rt, title, stats, desc, hint);
            EditorUtility.SetDirty(tooltip);
            log.AppendLine("[HUD] Wired BuildingTooltipUI above BuildingSlotBar.");
        }

        private static void WireBuildingContextMenu(Transform ui, System.Text.StringBuilder log)
        {
            var menuUi = ui.GetComponentInChildren<BuildingContextMenuUI>(true);
            if (menuUi == null) return;

            var so = new SerializedObject(menuUi);
            var menuRect = so.FindProperty("_menuRect").objectReferenceValue as RectTransform;
            if (menuRect != null)
            {
                menuRect.sizeDelta = new Vector2(270f, 196f);
                menuRect.pivot = new Vector2(0f, 0.5f);
                var bg = GetOrCreateBackgroundImage(menuRect);
                ApplySlicedSprite(bg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.10f, 0.12f, 0.16f, 0.96f));
                EditorUtility.SetDirty(menuRect);
            }

            Sprite greenBtn = LoadProcessedSprite("btn_start_wave.png");
            Sprite slotFrame = LoadProcessedSprite("slot_frame.png");

            var upgradeBtn = so.FindProperty("_upgradeButton").objectReferenceValue as Button;
            if (upgradeBtn != null)
            {
                ApplySlicedSprite(upgradeBtn.GetComponent<Image>(), greenBtn != null ? greenBtn : slotFrame, new Color(0.16f, 0.50f, 0.24f, 1f));
                AttachButtonIcon(upgradeBtn, LoadProcessedSprite("icon_upgrade.png"));
            }

            var moveBtn = so.FindProperty("_moveButton").objectReferenceValue as Button;
            if (moveBtn != null)
            {
                ApplySlicedSprite(moveBtn.GetComponent<Image>(), slotFrame, new Color(0.22f, 0.28f, 0.40f, 1f));
                AttachButtonIcon(moveBtn, LoadProcessedSprite("icon_move.png"));
            }

            var destroyBtn = so.FindProperty("_destroyButton").objectReferenceValue as Button;
            if (destroyBtn != null)
            {
                ApplySlicedSprite(destroyBtn.GetComponent<Image>(), slotFrame, new Color(0.48f, 0.18f, 0.18f, 1f));
                AttachButtonIcon(destroyBtn, LoadProcessedSprite("icon_sell.png"));
            }

            EditorUtility.SetDirty(menuUi);
            log.AppendLine("[HUD] Styled BuildingContextMenuUI (Dark Fantasy frame + edge pivot + button icons).");
        }

        private static void AttachButtonIcon(Button btn, Sprite icon)
        {
            if (btn == null || icon == null) return;
            var btnRt = btn.GetComponent<RectTransform>();
            RectTransform iconRt = GigaAssetUtility.GetOrCreateRect(btnRt, "Icon");
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(8f, 0f);
            iconRt.sizeDelta = new Vector2(22f, 22f);
            var img = GigaAssetUtility.GetOrAddComponent<Image>(iconRt);
            img.sprite = icon;
            img.preserveAspect = true;
            img.raycastTarget = false;

            TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                var trt = label.rectTransform;
                trt.offsetMin = new Vector2(34f, trt.offsetMin.y);
            }
        }

        private static InRunShopUI.OfferCardWidgets CreateShopOfferCard(Transform parent, string name, Vector2 anchor, Vector2 size, Color cardColor, TMP_FontAsset font)
        {
            RectTransform rt = GigaAssetUtility.GetOrCreateRect(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var bg = GigaAssetUtility.GetOrAddComponent<Image>(rt);
            ApplySlicedSprite(bg, LoadProcessedSprite("slot_frame.png"), cardColor);

            RectTransform iconRt = GigaAssetUtility.GetOrCreateRect(rt, "Icon");
            iconRt.anchorMin = new Vector2(0.5f, 0.78f);
            iconRt.anchorMax = new Vector2(0.5f, 0.78f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(44f, 44f);
            var iconImg = GigaAssetUtility.GetOrAddComponent<Image>(iconRt);
            iconImg.preserveAspect = true;

            TMP_Text title = GigaAssetUtility.CreateOrUpdateLabel(rt, "Title", "Название",
                new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(size.x - 16f, 28f),
                15f, Color.white, font);

            TMP_Text desc = GigaAssetUtility.CreateOrUpdateLabel(rt, "Desc", "Описание",
                new Vector2(0.5f, 0.40f), new Vector2(0.5f, 0.40f), Vector2.zero, new Vector2(size.x - 16f, 48f),
                12f, new Color(0.82f, 0.85f, 0.90f, 1f), font);

            var (buyBtn, priceText) = GigaAssetUtility.CreateOrUpdateButton(
                rt, "BuyBtn", "50 мон.",
                new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(size.x - 28f, 38f),
                15f, new Color(0.18f, 0.48f, 0.28f, 1f), font);
            ApplySlicedSprite(buyBtn.GetComponent<Image>(), LoadProcessedSprite("btn_start_wave.png"), new Color(0.18f, 0.48f, 0.28f, 1f));

            return new InRunShopUI.OfferCardWidgets
            {
                BuyButton = buyBtn,
                TitleText = title,
                DescriptionText = desc,
                PriceText = priceText,
                IconImage = iconImg
            };
        }

        private static void WireSampleScene(GigaContentDataGenerator.GeneratedContent data, System.Text.StringBuilder log)
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

            var rpm = Object.FindFirstObjectByType<RunProgressionManager>(FindObjectsInactive.Include);
            var upgDb = AssetDatabase.LoadAssetAtPath<UpgradeDatabase>("Assets/ScriptbleObjects/Upgrades/UpgradeDatabase.asset");
            if (rpm != null && upgDb != null)
            {
                var so = new SerializedObject(rpm);
                so.FindProperty("_upgradeDatabase").objectReferenceValue = upgDb;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rpm);
            }

            // Ensure SpellScrollManager & SpellCaster exist cleanly on Managers or Bootstrapper root
            var bootstrapper = Object.FindFirstObjectByType<SceneBootstrapper>(FindObjectsInactive.Include);
            GameObject host = rpm != null ? rpm.gameObject : (bootstrapper != null ? bootstrapper.gameObject : null);
            if (host == null) host = new GameObject("SpellSystems");

            if (Object.FindFirstObjectByType<SpellScrollManager>(FindObjectsInactive.Include) == null)
            {
                host.AddComponent<SpellScrollManager>();
                log.AppendLine("[SampleScene] Added SpellScrollManager.");
            }
            if (Object.FindFirstObjectByType<SpellCaster>(FindObjectsInactive.Include) == null)
            {
                host.AddComponent<SpellCaster>();
                log.AppendLine("[SampleScene] Added SpellCaster.");
            }

            BuildingPoolConfig poolConfig = data.PoolConfig != null
                ? data.PoolConfig
                : GigaContentDataGenerator.LoadPoolConfig();
            var inRunShop = Object.FindFirstObjectByType<InRunShopUI>(FindObjectsInactive.Include);
            if (inRunShop != null && poolConfig != null && inRunShop.PoolConfig == null)
            {
                var so = new SerializedObject(inRunShop);
                so.FindProperty("_poolConfig").objectReferenceValue = poolConfig;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(inRunShop);
            }

            var waveCtrl = Object.FindFirstObjectByType<WaveController>(FindObjectsInactive.Include);
            if (waveCtrl != null)
            {
                var so = new SerializedObject(waveCtrl);
                SerializedProperty autoStart = so.FindProperty("_autoStartFirstWave");
                if (autoStart != null)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(waveCtrl) && autoStart.prefabOverride)
                    {
                        PrefabUtility.RevertPropertyOverride(autoStart, InteractionMode.AutomatedAction);
                    }
                    so.Update();
                    autoStart.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(waveCtrl);
                log.AppendLine("[SampleScene] Ensured WaveController._autoStartFirstWave = false.");
            }

            var selUi = Object.FindFirstObjectByType<UpgradeSelectionUI>(FindObjectsInactive.Include);
            if (selUi != null)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(selUi.gameObject))
                {
                    var goSo = new SerializedObject(selUi.gameObject);
                    SerializedProperty activeProp = goSo.FindProperty("m_IsActive");
                    if (activeProp != null && activeProp.prefabOverride)
                    {
                        PrefabUtility.RevertPropertyOverride(activeProp, InteractionMode.AutomatedAction);
                    }
                }
                selUi.gameObject.SetActive(true);
                var cg = selUi.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 0f;
                    cg.interactable = false;
                    cg.blocksRaycasts = false;
                }
                EditorUtility.SetDirty(selUi.gameObject);
                log.AppendLine("[SampleScene] Activated UpgradeSelectionPanel in scene.");
            }

            var castle = Object.FindFirstObjectByType<Castle>(FindObjectsInactive.Include);
            if (castle != null)
            {
                SetAimVisualSortingLayers(castle.transform, revertPrefabOverrides: true);
                log.AppendLine("[SampleScene] Updated Castle WeaponAimVisuals sorting layers to Effects.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("[SampleScene] Saved SampleScene.unity.");
        }

        private static void WireBottomHudLayout(Transform ui, System.Text.StringBuilder log)
        {
            var aimUi = ui.GetComponentInChildren<WeaponAimUI>(true);
            if (aimUi != null)
            {
                var aimRt = aimUi.GetComponent<RectTransform>();
                aimRt.anchorMin = new Vector2(1f, 0f);
                aimRt.anchorMax = new Vector2(1f, 0f);
                aimRt.pivot = new Vector2(1f, 0f);
                aimRt.anchoredPosition = new Vector2(-18f, 16f);
                aimRt.sizeDelta = new Vector2(132f, 132f);

                Sprite fireSprite = LoadProcessedSprite("btn_fire_aim.png");
                var aimBg = aimUi.GetComponent<Image>();
                if (aimBg != null)
                {
                    aimBg.raycastTarget = true;
                    if (fireSprite != null)
                    {
                        aimBg.sprite = fireSprite;
                        aimBg.type = Image.Type.Simple;
                        aimBg.preserveAspect = true;
                        aimBg.color = Color.white;
                    }
                    else
                    {
                        aimBg.color = new Color(0.68f, 0.16f, 0.16f, 0.96f);
                    }
                }

                // Hide legacy text on the fire button
                TMP_Text[] texts = aimUi.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    texts[i].raycastTarget = false;
                    texts[i].text = string.Empty;
                    texts[i].gameObject.SetActive(false);
                }

                // Radial dark-to-light cooldown overlay
                RectTransform maskRt = GigaAssetUtility.GetOrCreateRect(aimRt, "CooldownMask");
                maskRt.anchorMin = Vector2.zero;
                maskRt.anchorMax = Vector2.one;
                maskRt.offsetMin = Vector2.zero;
                maskRt.offsetMax = Vector2.zero;
                maskRt.SetAsLastSibling();

                var maskImg = GigaAssetUtility.GetOrAddComponent<Image>(maskRt);
                maskImg.sprite = fireSprite != null ? fireSprite : (aimBg != null ? aimBg.sprite : null);
                maskImg.preserveAspect = true;
                maskImg.type = Image.Type.Filled;
                maskImg.fillMethod = Image.FillMethod.Radial360;
                maskImg.fillOrigin = (int)Image.Origin360.Top;
                maskImg.fillClockwise = true;
                maskImg.fillAmount = 0f;
                maskImg.color = new Color(0.04f, 0.05f, 0.08f, 0.76f);
                maskImg.raycastTarget = false;
                maskImg.enabled = false;

                var fireView = GigaAssetUtility.GetOrAddComponent<WeaponFireButtonView>(aimRt);
                fireView.InitializeReferences(aimBg, maskImg, texts.Length > 0 ? texts[0] : null);
                EditorUtility.SetDirty(fireView);

                var aimSo = new SerializedObject(aimUi);
                aimSo.FindProperty("_fireButtonView").objectReferenceValue = fireView;
                aimSo.ApplyModifiedPropertiesWithoutUndo();

                SetTutorialTarget(aimUi, TutorialTargetId.BottomBar_WeaponFireButton);
                EditorUtility.SetDirty(aimUi);
                EditorUtility.SetDirty(aimRt);
                log.AppendLine("[HUD] Wired WeaponAimUI + WeaponFireButtonView (132x132, radial cooldown reveal, hidden text).");
            }

            var slotBar = ui.GetComponentInChildren<BuildingSlotBarUI>(true);
            if (slotBar != null)
            {
                var barRt = slotBar.GetComponent<RectTransform>();
                barRt.anchorMin = new Vector2(0f, 0f);
                barRt.anchorMax = new Vector2(0f, 0f);
                barRt.pivot = new Vector2(0f, 0f);
                barRt.anchoredPosition = new Vector2(18f, 16f);

                var barBg = GetOrCreateBackgroundImage(barRt);
                ApplySlicedSprite(barBg, LoadProcessedSprite("panel_frame_dark.png"), new Color(0.08f, 0.10f, 0.14f, 0.90f));

                Sprite slotFrame = LoadProcessedSprite("slot_frame.png");
                var slotButtons = slotBar.GetComponentsInChildren<BuildingSlotButton>(true);
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    var slotRt = slotButtons[i].GetComponent<RectTransform>();
                    if (slotRt != null) slotRt.sizeDelta = new Vector2(116f, 108f);

                    if (slotFrame != null)
                    {
                        var slotImg = slotButtons[i].GetComponent<Image>();
                        if (slotImg != null)
                        {
                            slotImg.sprite = slotFrame;
                            slotImg.type = Image.Type.Sliced;
                        }
                    }

                    TMP_Text[] slotTexts = slotButtons[i].GetComponentsInChildren<TMP_Text>(true);
                    for (int t = 0; t < slotTexts.Length; t++)
                    {
                        if (slotTexts[t].fontSize < 16f) slotTexts[t].fontSize = 15f;
                    }
                }

                SetTutorialTarget(slotBar, TutorialTargetId.BottomBar_BuildingSlots);

                var hlg = GigaAssetUtility.GetOrAddComponent<HorizontalLayoutGroup>(barRt);
                hlg.padding = new RectOffset(12, 12, 10, 10);
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                var csf = GigaAssetUtility.GetOrAddComponent<ContentSizeFitter>(barRt);
                csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

                EditorUtility.SetDirty(slotBar);
                EditorUtility.SetDirty(barRt);
                log.AppendLine("[HUD] Configured BuildingSlotBar HorizontalLayoutGroup + ContentSizeFitter.");
            }
        }

        private static void WireMainGamePrefab(System.Text.StringBuilder log)
        {
            const string mainGamePath = "Assets/Prefabs/MainGame.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(mainGamePath);
            if (root == null)
            {
                log.AppendLine($"[WARN] Could not load {mainGamePath}");
                return;
            }

            try
            {
                var waveCtrl = root.GetComponentInChildren<WaveController>(true);
                if (waveCtrl != null)
                {
                    var so = new SerializedObject(waveCtrl);
                    SerializedProperty autoStart = so.FindProperty("_autoStartFirstWave");
                    if (autoStart != null)
                    {
                        autoStart.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(waveCtrl);
                    }
                }

                SetAimVisualSortingLayers(root.transform, revertPrefabOverrides: false);

                PrefabUtility.SaveAsPrefabAsset(root, mainGamePath);
                log.AppendLine("[MainGame] Saved MainGame.prefab (_autoStartFirstWave=false, AimVisuals=Effects).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetAimVisualSortingLayers(Transform searchRoot, bool revertPrefabOverrides)
        {
            if (searchRoot == null) return;
            Transform[] all = searchRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t.name != "AimLine" && t.name != "AimReticle" && t.name != "AimRangeCircle") continue;

                var lr = t.GetComponent<LineRenderer>();
                if (lr == null) continue;

                if (revertPrefabOverrides && PrefabUtility.IsPartOfPrefabInstance(lr))
                {
                    PrefabUtility.RevertObjectOverride(lr, InteractionMode.AutomatedAction);
                }

                lr.sortingLayerName = "Effects";
                lr.sortingOrder = t.name == "AimLine" ? 100 : (t.name == "AimReticle" ? 101 : 99);
                EditorUtility.SetDirty(lr);
            }
        }

        private static void WireMainMenuScene(GigaContentDataGenerator.GeneratedContent data, System.Text.StringBuilder log)
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            GameObject canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null)
            {
                log.AppendLine("[WARN] MainMenu Canvas not found!");
                return;
            }

            Transform canvas = canvasGo.transform;
            TMP_FontAsset font = GigaAssetUtility.FindCyrillicFont(canvas);
            var menuMgr = canvasGo.GetComponent<MainMenuManager>();

            // Reload after OpenScene(Single) because scene switching can unload unreferenced SOs from memory.
            List<KnightData> knights = GigaContentDataGenerator.LoadAllKnights();
            List<WeaponSelectionData> weapons = GigaContentDataGenerator.LoadAllWeapons();

            // 1. Update Knight & Weapon lists in Selection UIs
            var kui = canvas.GetComponentInChildren<KnightSelectionUI>(true);
            if (kui != null)
            {
                SetObjectListProperty(kui, "_allKnights", knights, log);
                EditorUtility.SetDirty(kui);
            }
            var wui = canvas.GetComponentInChildren<WeaponSelectionUI>(true);
            if (wui != null)
            {
                SetObjectListProperty(wui, "_allWeapons", weapons, log);
                EditorUtility.SetDirty(wui);
            }

            // 2. TitlePanel -> Settings button + lower Quit button
            Transform titlePanel = canvas.Find("TitlePanel");
            Button settingsBtn = null;
            if (titlePanel != null)
            {
                GigaAssetUtility.SetAnchorY(titlePanel.Find("QuitBtn"), 0.18f);
                (settingsBtn, _) = GigaAssetUtility.CreateOrUpdateButton(
                    titlePanel, "SettingsBtn", "Настройки",
                    new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(340f, 60f),
                    24f, new Color(0.22f, 0.30f, 0.42f, 1f), font);
            }

            // 3. SettingsPanel
            RectTransform settingsPanel = GigaAssetUtility.GetOrCreateRect(canvas, "SettingsPanel");
            settingsPanel.anchorMin = Vector2.zero;
            settingsPanel.anchorMax = Vector2.one;
            settingsPanel.offsetMin = Vector2.zero;
            settingsPanel.offsetMax = Vector2.zero;
            var spBg = GigaAssetUtility.GetOrAddComponent<Image>(settingsPanel);
            spBg.color = new Color(0.08f, 0.09f, 0.13f, 0.96f);

            GigaAssetUtility.CreateOrUpdateLabel(settingsPanel, "Header", "НАСТРОЙКИ ЗВУКА",
                new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600f, 55f), 34f, Color.white, font);
            GigaAssetUtility.CreateOrUpdateLabel(settingsPanel, "MusicLabel", "Громкость музыки",
                new Vector2(0.32f, 0.62f), new Vector2(0.32f, 0.62f), Vector2.zero, new Vector2(260f, 40f), 22f, Color.white, font, TextAlignmentOptions.Right);
            Slider mSlider = GigaAssetUtility.CreateOrUpdateSlider(settingsPanel, "MusicSlider",
                new Vector2(0.52f, 0.62f), new Vector2(0.52f, 0.62f), new Vector2(320f, 32f), new Color(0.25f, 0.72f, 0.95f, 1f));
            TMP_Text mVal = GigaAssetUtility.CreateOrUpdateLabel(settingsPanel, "MusicValue", "80%",
                new Vector2(0.68f, 0.62f), new Vector2(0.68f, 0.62f), Vector2.zero, new Vector2(90f, 40f), 22f, Color.white, font, TextAlignmentOptions.Left);

            GigaAssetUtility.CreateOrUpdateLabel(settingsPanel, "SfxLabel", "Громкость звуков",
                new Vector2(0.32f, 0.48f), new Vector2(0.32f, 0.48f), Vector2.zero, new Vector2(260f, 40f), 22f, Color.white, font, TextAlignmentOptions.Right);
            Slider sSlider = GigaAssetUtility.CreateOrUpdateSlider(settingsPanel, "SfxSlider",
                new Vector2(0.52f, 0.48f), new Vector2(0.52f, 0.48f), new Vector2(320f, 32f), new Color(0.95f, 0.68f, 0.22f, 1f));
            TMP_Text sVal = GigaAssetUtility.CreateOrUpdateLabel(settingsPanel, "SfxValue", "80%",
                new Vector2(0.68f, 0.48f), new Vector2(0.68f, 0.48f), Vector2.zero, new Vector2(90f, 40f), 22f, Color.white, font, TextAlignmentOptions.Left);

            var (spBackBtn, _) = GigaAssetUtility.CreateOrUpdateButton(
                settingsPanel, "BackBtn", "Назад",
                new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(260f, 55f),
                24f, new Color(0.30f, 0.32f, 0.38f, 1f), font);

            var settingsUi = GigaAssetUtility.GetOrAddComponent<SettingsUI>(settingsPanel);
            settingsUi.ConfigureReferences(mSlider, sSlider, mVal, sVal, spBackBtn, menuMgr);
            EditorUtility.SetDirty(settingsUi);
            settingsPanel.gameObject.SetActive(false);

            // Wire MainMenuManager Settings links
            if (menuMgr != null)
            {
                var mgrSo = new SerializedObject(menuMgr);
                mgrSo.FindProperty("_settingsPanel").objectReferenceValue = settingsPanel.gameObject;
                if (settingsBtn != null) mgrSo.FindProperty("_settingsButton").objectReferenceValue = settingsBtn;
                mgrSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menuMgr);
            }

            // 4. ShopPanel 3-tab rebuild
            WireMainMenuShopPanel(canvas.Find("ShopPanel"), knights, weapons, menuMgr, font, log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("[MainMenu] Saved MainMenu.unity.");
        }

        [MenuItem("Tools/UI/Apply Dark Fantasy Style to MainMenu", false, 212)]
        public static void ApplyDarkFantasyMainMenuMenu()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            GameObject canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null)
            {
                Debug.LogWarning("[MainMenu] Canvas not found in MainMenu.unity!");
                return;
            }

            Sprite panelFrame = LoadProcessedSprite("panel_frame_dark.png");
            Sprite slotFrame = LoadProcessedSprite("slot_frame.png");
            Sprite greenBtn = LoadProcessedSprite("btn_start_wave.png");
            Sprite diamondIcon = LoadProcessedSprite("icon_diamond.png");

            Transform canvas = canvasGo.transform;

            // Dark slate backdrop on Canvas if it has an Image
            var canvasBg = canvas.GetComponent<Image>();
            if (canvasBg != null) canvasBg.color = new Color(0.06f, 0.07f, 0.11f, 1f);

            // Restyle all panels
            string[] panelNames = { "TitlePanel", "KnightPanel", "ArenaPanel", "WeaponPanel", "ShopPanel", "SettingsPanel" };
            for (int i = 0; i < panelNames.Length; i++)
            {
                Transform p = canvas.Find(panelNames[i]);
                if (p == null) continue;

                var pImg = p.GetComponent<Image>();
                if (pImg != null)
                {
                    pImg.color = new Color(0.05f, 0.06f, 0.10f, 0.96f);
                }

                // Style Header text in gold
                Transform headerTf = p.Find("Header");
                if (headerTf != null)
                {
                    var hdrTmp = headerTf.GetComponent<TMP_Text>();
                    if (hdrTmp != null) hdrTmp.color = new Color(0.96f, 0.78f, 0.26f, 1f);
                }

                // Style all buttons inside this panel
                Button[] btns = p.GetComponentsInChildren<Button>(true);
                for (int b = 0; b < btns.Length; b++)
                {
                    Button btn = btns[b];
                    string bName = btn.name;
                    bool isPrimary = bName.Contains("Play") || bName.Contains("Next") || bName.Contains("StartRun") || bName.Contains("Action");
                    bool isDanger = bName.Contains("Quit");

                    Image btnImg = btn.GetComponent<Image>();
                    if (isPrimary && greenBtn != null)
                    {
                        ApplySlicedSprite(btnImg, greenBtn, new Color(0.16f, 0.50f, 0.24f, 1f));
                    }
                    else if (slotFrame != null)
                    {
                        ApplySlicedSprite(btnImg, slotFrame, isDanger ? new Color(0.55f, 0.24f, 0.24f, 1f) : Color.white);
                        if (isDanger && btnImg != null) btnImg.color = new Color(0.85f, 0.55f, 0.55f, 1f);
                    }
                    EditorUtility.SetDirty(btn);
                }
            }

            // Style ShopScrollView frame
            Transform shopPanel = canvas.Find("ShopPanel");
            if (shopPanel != null)
            {
                Transform scrollTf = shopPanel.Find("ShopScrollView");
                if (scrollTf != null)
                {
                    ApplySlicedSprite(scrollTf.GetComponent<Image>(), panelFrame, new Color(0.08f, 0.09f, 0.12f, 0.90f));
                }
            }

            // Style SettingsPanel center window frame
            Transform settingsPanel = canvas.Find("SettingsPanel");
            if (settingsPanel != null)
            {
                RectTransform winRt = GigaAssetUtility.GetOrCreateRect(settingsPanel, "SettingsWindowBg");
                winRt.anchorMin = new Vector2(0.5f, 0.5f);
                winRt.anchorMax = new Vector2(0.5f, 0.5f);
                winRt.pivot = new Vector2(0.5f, 0.5f);
                winRt.anchoredPosition = new Vector2(0f, 20f);
                winRt.sizeDelta = new Vector2(820f, 560f);
                winRt.SetAsFirstSibling();
                var winImg = GigaAssetUtility.GetOrAddComponent<Image>(winRt);
                ApplySlicedSprite(winImg, panelFrame, new Color(0.10f, 0.12f, 0.16f, 0.96f));
                winImg.raycastTarget = false;
            }

            // Style Diamond balance badge if present
            var menuMgr = canvasGo.GetComponent<MainMenuManager>();
            if (menuMgr != null)
            {
                var mgrSo = new SerializedObject(menuMgr);
                var diaText = mgrSo.FindProperty("_diamondBalanceText").objectReferenceValue as TMP_Text;
                if (diaText != null)
                {
                    diaText.color = new Color(0.45f, 0.88f, 1f, 1f);
                    diaText.fontStyle = FontStyles.Bold;
                    var diaRt = diaText.rectTransform;
                    if (diaRt.parent != null)
                    {
                        RectTransform bgRt = GigaAssetUtility.GetOrCreateRect(diaRt.parent, "DiamondBalanceBg");
                        bgRt.anchorMin = diaRt.anchorMin;
                        bgRt.anchorMax = diaRt.anchorMax;
                        bgRt.pivot = diaRt.pivot;
                        bgRt.anchoredPosition = diaRt.anchoredPosition;
                        bgRt.sizeDelta = new Vector2(Mathf.Max(220f, diaRt.sizeDelta.x), Mathf.Max(46f, diaRt.sizeDelta.y));
                        int diaIndex = diaRt.GetSiblingIndex();
                        bgRt.SetSiblingIndex(Mathf.Max(0, diaIndex));
                        var bgImg = GigaAssetUtility.GetOrAddComponent<Image>(bgRt);
                        ApplySlicedSprite(bgImg, panelFrame, new Color(0.08f, 0.10f, 0.14f, 0.90f));
                        bgImg.raycastTarget = false;

                        if (diamondIcon != null)
                        {
                            RectTransform iconRt = GigaAssetUtility.GetOrCreateRect(bgRt, "DiamondIcon");
                            iconRt.anchorMin = new Vector2(0f, 0.5f);
                            iconRt.anchorMax = new Vector2(0f, 0.5f);
                            iconRt.pivot = new Vector2(0f, 0.5f);
                            iconRt.anchoredPosition = new Vector2(12f, 0f);
                            iconRt.sizeDelta = new Vector2(28f, 28f);
                            var iconImg = GigaAssetUtility.GetOrAddComponent<Image>(iconRt);
                            iconImg.sprite = diamondIcon;
                            iconImg.preserveAspect = true;
                            iconImg.raycastTarget = false;
                        }
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[MainMenu] Applied Dark Fantasy Pixel style to MainMenu.unity (Core scene untouched).");

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != "Assets/Scenes/MainMenu.unity")
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("Tools/UI/Apply New Castle Sprite", false, 213)]
        public static void ApplyNewCastleSpriteMenu()
        {
            const string castlePath = "Assets/Visual/Sprite/Castle_New.png";
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(castlePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.spritePixelsPerUnit = 76f;
                importer.SaveAndReimport();
            }

            Sprite castleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(castlePath);
            if (castleSprite == null)
            {
                Debug.LogWarning($"[Castle] Could not load {castlePath}");
                return;
            }

            // Update Castle in active scene (SampleScene)
            var castle = Object.FindFirstObjectByType<Castle>(FindObjectsInactive.Include);
            if (castle != null)
            {
                var sr = castle.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    sr.sprite = castleSprite;
                    EditorUtility.SetDirty(sr);
                }
                EditorSceneManager.MarkSceneDirty(castle.gameObject.scene);
                EditorSceneManager.SaveScene(castle.gameObject.scene);
            }

            // Also update MainGame.prefab if it contains Castle
            const string mainGamePath = "Assets/Prefabs/MainGame.prefab";
            GameObject mgRoot = PrefabUtility.LoadPrefabContents(mainGamePath);
            if (mgRoot != null)
            {
                try
                {
                    var mgCastle = mgRoot.GetComponentInChildren<Castle>(true);
                    if (mgCastle != null)
                    {
                        var sr = mgCastle.GetComponentInChildren<SpriteRenderer>(true);
                        if (sr != null)
                        {
                            sr.sprite = castleSprite;
                            PrefabUtility.SaveAsPrefabAsset(mgRoot, mainGamePath);
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(mgRoot);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Castle] Applied Castle_New.png (122x128, Point, PPU=76) to SampleScene & MainGame.prefab.");
        }

        private static void WireMainMenuShopPanel(Transform shopPanel, List<KnightData> knights, List<WeaponSelectionData> weapons, MainMenuManager mgr, TMP_FontAsset font, System.Text.StringBuilder log)
        {
            if (shopPanel == null) return;
            var shopUi = shopPanel.GetComponent<ShopUI>();
            if (shopUi == null) return;

            GigaAssetUtility.SetAnchorY(shopPanel.Find("Header"), 0.90f);
            GigaAssetUtility.SetAnchorY(shopPanel.Find("Balance"), 0.81f);
            GigaAssetUtility.SetAnchorY(shopPanel.Find("BackBtn"), 0.09f);

            Transform addDia = shopPanel.Find("AddTestDiaBtn");
            if (addDia != null) addDia.gameObject.SetActive(false);

            var (bonusesBtn, _) = GigaAssetUtility.CreateOrUpdateButton(shopPanel, "TabBonusesBtn", "Бонусы",
                new Vector2(0.28f, 0.71f), new Vector2(0.28f, 0.71f), Vector2.zero, new Vector2(220f, 46f), 20f, new Color(0.24f, 0.27f, 0.34f, 1f), font);
            var (knightsBtn, _) = GigaAssetUtility.CreateOrUpdateButton(shopPanel, "TabKnightsBtn", "Рыцари",
                new Vector2(0.50f, 0.71f), new Vector2(0.50f, 0.71f), Vector2.zero, new Vector2(220f, 46f), 20f, new Color(0.24f, 0.27f, 0.34f, 1f), font);
            var (weaponsBtn, _) = GigaAssetUtility.CreateOrUpdateButton(shopPanel, "TabWeaponsBtn", "Орудия",
                new Vector2(0.72f, 0.71f), new Vector2(0.72f, 0.71f), Vector2.zero, new Vector2(220f, 46f), 20f, new Color(0.24f, 0.27f, 0.34f, 1f), font);

            // ScrollRect container for spawned rows
            RectTransform scrollRt = GigaAssetUtility.GetOrCreateRect(shopPanel, "ShopScrollView");
            scrollRt.anchorMin = new Vector2(0.14f, 0.16f);
            scrollRt.anchorMax = new Vector2(0.86f, 0.65f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;
            var scrollBg = GigaAssetUtility.GetOrAddComponent<Image>(scrollRt);
            scrollBg.color = new Color(0.08f, 0.09f, 0.12f, 0.75f);
            var scrollRect = GigaAssetUtility.GetOrAddComponent<ScrollRect>(scrollRt);
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            RectTransform vp = GigaAssetUtility.GetOrCreateRect(scrollRt, "Viewport");
            vp.anchorMin = Vector2.zero;
            vp.anchorMax = Vector2.one;
            vp.offsetMin = new Vector2(8f, 8f);
            vp.offsetMax = new Vector2(-8f, -8f);
            GigaAssetUtility.GetOrAddComponent<RectMask2D>(vp);
            scrollRect.viewport = vp;

            RectTransform content = GigaAssetUtility.GetOrCreateRect(vp, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 400f);

            var vlg = GigaAssetUtility.GetOrAddComponent<VerticalLayoutGroup>(content);
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = GigaAssetUtility.GetOrAddComponent<ContentSizeFitter>(content);
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = content;

            var so = new SerializedObject(shopUi);
            so.FindProperty("_bonusesTabButton").objectReferenceValue = bonusesBtn;
            so.FindProperty("_knightsTabButton").objectReferenceValue = knightsBtn;
            so.FindProperty("_weaponsTabButton").objectReferenceValue = weaponsBtn;
            so.FindProperty("_itemsContainer").objectReferenceValue = content;
            if (mgr != null) so.FindProperty("_mainMenuManager").objectReferenceValue = mgr;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetObjectListProperty(shopUi, "_allKnights", knights, log);
            SetObjectListProperty(shopUi, "_allWeapons", weapons, log);
            EditorUtility.SetDirty(shopUi);
            log.AppendLine($"[MainMenu] Wired ShopUI 3 tabs + ScrollView + {knights.Count} Knights & {weapons.Count} Weapons.");
        }

        private static void SetObjectListProperty<T>(Object target, string propertyName, List<T> items, System.Text.StringBuilder log = null) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propertyName);
            if (prop != null && prop.isArray)
            {
                prop.ClearArray();
                prop.arraySize = items.Count;
                int nullCount = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] == null) nullCount++;
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
                if (nullCount > 0)
                    log?.AppendLine($"[WARN] {target.name}.{propertyName}: {nullCount}/{items.Count} entries were null!");
            }
        }
    }
}
#endif
