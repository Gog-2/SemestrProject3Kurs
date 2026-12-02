using System;
using UnityEngine;
using Alchemy.Inspector;
using Game.Audio;
using Game.Buildings;
using Game.CameraSystem;
using Game.Data;
using Game.Environment;
using Game.Spells;
using Game.Tutorial;
using Game.UI;
using Game.UI.WorldHealthBars;
using Game.WaveSystem;
using Game.Weapons;

namespace Game.Core
{
    [DefaultExecutionOrder(-200)]
    public class SceneBootstrapper : MonoBehaviour
    {
        public static SceneBootstrapper Instance { get; private set; }
        public static event Action SceneBootstrapped;

        [Title("Scene Systems")]
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private PlayerWallet _wallet;
        [SerializeField] private RunProgressionManager _progression;
        [SerializeField] private BuildingManager _buildingManager;
        [SerializeField] private Castle _castle;
        [SerializeField] private GridMap _gridMap;
        [SerializeField] private WaveController _waveController;
        [SerializeField] private CastleWeapon _defaultWeapon;
        [SerializeField] private SpellScrollManager _scrollManager;
        [SerializeField] private WorldHealthBarManager _healthBarManager;
        [SerializeField] private EnvironmentPropGenerator _environmentPropGenerator;
        [SerializeField] private TutorialManager _tutorialManager;
        [SerializeField] private GameAudioBridge _audioBridge;
        [SerializeField] private CameraController _cameraController;

        [Title("UI References")]
        [SerializeField] private WalletUI _walletUI;
        [SerializeField] private WaveTimerUI _waveTimerUI;
        [SerializeField] private WeaponAimUI _weaponAimUI;
        [SerializeField] private SpellPanelUI _spellPanelUI;
        [SerializeField] private HUDControlBarUI _hudControlBarUI;

        [Title("Status")]
        [ShowInInspector, ReadOnly] public bool IsReady { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeScene();
        }

        private void Start()
        {
            _wallet.ForceRefresh();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializeScene()
        {
            if (IsReady) return;

            ArenaData selectedArena = RunConfig.Instance != null ? RunConfig.Instance.SelectedArena : null;

            if (selectedArena != null)
            {
                Vector2Int castleCell = (Vector2Int)_gridMap.WorldToCell(_castle.transform.position);
                _gridMap.GenerateFromArena(selectedArena, castleCell);

                if (selectedArena.WaveConfigs != null && selectedArena.WaveConfigs.Count > 0)
                {
                    _waveController.SetWaveConfigs(selectedArena.WaveConfigs);
                }
            }

            CastleWeapon activeWeapon = ResolveSelectedCastleWeapon();

            _wallet.ForceRefresh();
            _buildingManager.RegisterPlacementValidator(MageTowerBuilding.CanPlaceMageTower);
            _buildingManager.BindWeapon(activeWeapon);

            _scrollManager.BindWeapon(activeWeapon);
            _spellPanelUI.Bind(_scrollManager);
            _hudControlBarUI.RefreshAll();

            if (selectedArena != null)
            {
                _environmentPropGenerator.ApplyArenaConfig(selectedArena, _gridMap, _castle);
            }
            else if (!_environmentPropGenerator.HasGenerated)
            {
                _environmentPropGenerator.Generate(_gridMap, _castle);
            }

            _tutorialManager.Initialize(_buildingManager, _waveController, activeWeapon, _scrollManager, _cameraController);
            _audioBridge.Bind(selectedArena, _buildingManager, _waveController, activeWeapon, _scrollManager, _wallet, _gameManager);

            _walletUI.BindWallet(_wallet);
            _waveTimerUI.BindWaveController(_waveController);
            _weaponAimUI.BindWeapon(activeWeapon);

            IsReady = true;
            SceneBootstrapped?.Invoke();
        }

        private CastleWeapon ResolveSelectedCastleWeapon()
        {
            WeaponSelectionData selected = RunConfig.Instance != null ? RunConfig.Instance.SelectedWeapon : null;

            if (selected == null || selected.WeaponPrefab == null ||
                (_defaultWeapon != null && _defaultWeapon.GetType() == selected.WeaponPrefab.GetType()))
            {
                if (_defaultWeapon is HeavyBallista hb && selected?.BallistaData != null)
                {
                    hb.Configure(selected.BallistaData);
                }
                _defaultWeapon.SetModifiers(_progression);
                _progression.BindWeapon(_defaultWeapon);
                return _defaultWeapon;
            }

            Vector3 spawnPos = _defaultWeapon != null ? _defaultWeapon.transform.position : _castle.transform.position;
            if (_defaultWeapon != null)
            {
                if (_defaultWeapon.gameObject != _castle.gameObject)
                {
                    _defaultWeapon.gameObject.SetActive(false);
                    Destroy(_defaultWeapon.gameObject);
                }
                else
                {
                    _defaultWeapon.enabled = false;
                    Destroy(_defaultWeapon);
                }
            }

            CastleWeapon spawned = Instantiate(selected.WeaponPrefab, spawnPos, Quaternion.identity, _castle.transform);
            spawned.SetCastle(_castle);
            if (spawned is HeavyBallista newHb && selected.BallistaData != null)
            {
                newHb.Configure(selected.BallistaData);
            }

            spawned.SetModifiers(_progression);
            _progression.BindWeapon(spawned);
            return spawned;
        }
    }
}
