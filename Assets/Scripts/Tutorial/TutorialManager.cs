using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.Buildings;
using Game.CameraSystem;
using Game.Core;
using Game.Spells;
using Game.UI.Tutorial;
using Game.WaveSystem;
using Game.Weapons;

namespace Game.Tutorial
{
    public class TutorialManager : MonoBehaviour
    {
        [Title("Scenario")]
        [SerializeField] private TutorialScenarioData _scenario;
        [SerializeField] private TutorialOverlayUI _overlayUI;
        [SerializeField] private bool _autoStartOnFirstPlay = true;

        private IReadOnlyList<TutorialStepData> _steps;
        private int _currentStepIndex = -1;
        private bool _isRunning;

        private BuildingManager _buildingManager;
        private WaveController _waveController;
        private CastleWeapon _castleWeapon;
        private SpellScrollManager _scrollManager;
        private CameraController _cameraController;
        private Vector3 _cameraStartPos;
        private bool _hasCameraStartPos;
        private Building _trackedUpgradeBuilding;

        public bool IsRunning => _isRunning;
        public int CurrentStepIndex => _currentStepIndex;

        public void Initialize(
            BuildingManager buildingManager,
            WaveController waveController,
            CastleWeapon castleWeapon,
            SpellScrollManager scrollManager,
            CameraController cameraController)
        {
            _buildingManager = buildingManager;
            _waveController = waveController;
            _castleWeapon = castleWeapon;
            _scrollManager = scrollManager;
            _cameraController = cameraController;

            if (_autoStartOnFirstPlay && !MetaSaveManager.Data.HasCompletedTutorial)
            {
                StartTutorial();
            }
        }

        [Button]
        public void StartTutorial()
        {
            _steps = _scenario != null && _scenario.Steps != null && _scenario.Steps.Count > 0
                ? _scenario.Steps
                : TutorialScenarioData.CreateDefaultSteps();

            if (_steps.Count == 0) return;

            _overlayUI.NextClicked -= AdvanceStep;
            _overlayUI.NextClicked += AdvanceStep;
            _overlayUI.SkipClicked -= SkipTutorial;
            _overlayUI.SkipClicked += SkipTutorial;

            _isRunning = true;
            _currentStepIndex = -1;
            AdvanceStep();
        }

        public void SkipTutorial()
        {
            CompleteTutorial();
        }

        private void OnDisable()
        {
            UnsubscribeStepTriggers();
        }

        private void Update()
        {
            if (!_isRunning || _currentStepIndex < 0 || _currentStepIndex >= _steps.Count) return;

            if (_steps[_currentStepIndex].Trigger == TutorialCompletionTrigger.CameraMoved && _cameraController != null)
            {
                if (!_hasCameraStartPos)
                {
                    _cameraStartPos = _cameraController.transform.position;
                    _hasCameraStartPos = true;
                }
                else if (Vector3.SqrMagnitude(_cameraController.transform.position - _cameraStartPos) > 1.0f)
                {
                    AdvanceStep();
                }
            }
        }

        private void AdvanceStep()
        {
            UnsubscribeStepTriggers();

            _currentStepIndex++;
            if (_steps == null || _currentStepIndex >= _steps.Count)
            {
                CompleteTutorial();
                return;
            }

            TutorialStepData step = _steps[_currentStepIndex];
            _overlayUI?.ShowStep(step, _currentStepIndex, _steps.Count);
            SubscribeStepTrigger(step.Trigger);
        }

        private void CompleteTutorial()
        {
            UnsubscribeStepTriggers();
            _isRunning = false;
            _currentStepIndex = -1;
            _overlayUI?.Hide();
            MetaSaveManager.CompleteTutorial();
        }

        private void SubscribeStepTrigger(TutorialCompletionTrigger trigger)
        {
            switch (trigger)
            {
                case TutorialCompletionTrigger.CameraMoved:
                    _hasCameraStartPos = false;
                    break;
                case TutorialCompletionTrigger.BuildingPlaced:
                    if (_buildingManager != null) _buildingManager.SlotsChanged += OnBuildingPlaced;
                    break;
                case TutorialCompletionTrigger.WaveStarted:
                    if (_waveController != null) _waveController.OnWaveStarted += OnWaveStarted;
                    break;
                case TutorialCompletionTrigger.WeaponFired:
                    if (_castleWeapon != null) _castleWeapon.Fired += OnWeaponFired;
                    break;
                case TutorialCompletionTrigger.SpellCast:
                    if (_scrollManager != null) _scrollManager.ScrollsChanged += OnSpellCast;
                    break;
                case TutorialCompletionTrigger.BuildingUpgraded:
                    if (_buildingManager != null)
                    {
                        _buildingManager.SelectedBuildingChanged += OnBuildingSelectedForUpgrade;
                        if (_buildingManager.SelectedBuilding != null)
                        {
                            OnBuildingSelectedForUpgrade(_buildingManager.SelectedBuilding);
                        }
                        else
                        {
                            HighlightFirstPlacedTower();
                        }
                    }
                    break;
                case TutorialCompletionTrigger.ShopOpened:
                    if (Game.UI.Shop.InRunShopUI.Instance != null)
                    {
                        Game.UI.Shop.InRunShopUI.Instance.ShopOpened += OnShopOpened;
                    }
                    break;
                case TutorialCompletionTrigger.ShopItemPurchased:
                    if (Game.UI.Shop.InRunShopUI.Instance != null)
                    {
                        Game.UI.Shop.InRunShopUI.Instance.ItemPurchased += OnShopItemPurchased;
                    }
                    break;
                case TutorialCompletionTrigger.ShopClosed:
                    if (Game.UI.Shop.InRunShopUI.Instance != null)
                    {
                        if (!Game.UI.Shop.InRunShopUI.IsAnyShopOpen)
                        {
                            AdvanceStep();
                            return;
                        }
                        Game.UI.Shop.InRunShopUI.Instance.ShopClosed += OnShopClosed;
                    }
                    break;
            }
        }

        private void UnsubscribeStepTriggers()
        {
            if (_buildingManager != null)
            {
                _buildingManager.SlotsChanged -= OnBuildingPlaced;
                _buildingManager.SelectedBuildingChanged -= OnBuildingSelectedForUpgrade;
            }
            if (_waveController != null) _waveController.OnWaveStarted -= OnWaveStarted;
            if (_castleWeapon != null) _castleWeapon.Fired -= OnWeaponFired;
            if (_scrollManager != null) _scrollManager.ScrollsChanged -= OnSpellCast;
            if (Game.UI.Shop.InRunShopUI.Instance != null)
            {
                Game.UI.Shop.InRunShopUI.Instance.ShopOpened -= OnShopOpened;
                Game.UI.Shop.InRunShopUI.Instance.ItemPurchased -= OnShopItemPurchased;
                Game.UI.Shop.InRunShopUI.Instance.ShopClosed -= OnShopClosed;
            }
            if (_trackedUpgradeBuilding != null)
            {
                _trackedUpgradeBuilding.LevelChanged -= OnBuildingLevelChanged;
                _trackedUpgradeBuilding = null;
            }
        }

        private void OnBuildingPlaced() => AdvanceStep();
        private void OnWaveStarted() => AdvanceStep();
        private void OnWeaponFired() => AdvanceStep();
        private void OnSpellCast() => AdvanceStep();
        private void OnShopOpened() => AdvanceStep();
        private void OnShopItemPurchased() => AdvanceStep();
        private void OnShopClosed() => AdvanceStep();

        private void OnBuildingSelectedForUpgrade(Building building)
        {
            if (_trackedUpgradeBuilding != null)
            {
                _trackedUpgradeBuilding.LevelChanged -= OnBuildingLevelChanged;
            }
            _trackedUpgradeBuilding = building;
            if (_trackedUpgradeBuilding != null)
            {
                _trackedUpgradeBuilding.LevelChanged += OnBuildingLevelChanged;
                _overlayUI?.SetUITarget(TutorialTargetId.ContextMenu_UpgradeBtn);
            }
            else
            {
                HighlightFirstPlacedTower();
            }
        }

        private void HighlightFirstPlacedTower()
        {
            var active = Building.ActiveBuildings;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && active[i].Data != null)
                {
                    _overlayUI?.SetWorldTarget(active[i].transform, new Vector2(105f, 105f));
                    return;
                }
            }
        }

        private void OnBuildingLevelChanged(int newLevel)
        {
            AdvanceStep();
        }
    }
}
