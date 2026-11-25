using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;
using Game.Core;
using Game.UI.WorldHealthBars;

namespace Game.UI
{
    /// <summary>
    /// Top-right utility control bar on the HUD: Game Speed (1x/2x/3x), Health Bar mode, and Pause button.
    /// </summary>
    public class HUDControlBarUI : MonoBehaviour
    {
        [Title("Buttons")]
        [SerializeField] private Button _speedButton;
        [SerializeField] private TMP_Text _speedButtonText;
        [SerializeField] private Image _speedButtonImage;

        [SerializeField] private Button _hpModeButton;
        [SerializeField] private TMP_Text _hpModeButtonText;
        [SerializeField] private Image _hpModeButtonImage;

        [SerializeField] private Button _pauseButton;

        [Title("Colors")]
        [SerializeField] private Color _normalSpeedColor = new(0.18f, 0.22f, 0.30f, 0.94f);
        [SerializeField] private Color _fastSpeedColor = new(0.76f, 0.52f, 0.14f, 0.96f);
        [SerializeField] private Color _hpActiveColor = new(0.18f, 0.28f, 0.36f, 0.94f);
        [SerializeField] private Color _hpHiddenColor = new(0.22f, 0.18f, 0.20f, 0.85f);

        public void InitializeReferences(
            Button speedButton,
            TMP_Text speedButtonText,
            Image speedButtonImage,
            Button hpModeButton,
            TMP_Text hpModeButtonText,
            Image hpModeButtonImage,
            Button pauseButton)
        {
            _speedButton = speedButton;
            _speedButtonText = speedButtonText;
            _speedButtonImage = speedButtonImage;
            _hpModeButton = hpModeButton;
            _hpModeButtonText = hpModeButtonText;
            _hpModeButtonImage = hpModeButtonImage;
            _pauseButton = pauseButton;

            BindButtons();
            RefreshAll();
        }

        private void Awake()
        {
            BindButtons();
        }

        private void OnEnable()
        {
            Subscribe();
            RefreshAll();
        }

        private void Start()
        {
            Subscribe();
            RefreshAll();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameSpeedChanged -= OnGameSpeedChanged;
            }

            if (WorldHealthBarManager.Instance != null)
            {
                WorldHealthBarManager.Instance.DisplayModeChanged -= OnDisplayModeChanged;
            }
        }

        private void BindButtons()
        {
            if (_speedButton != null)
            {
                _speedButton.onClick.RemoveListener(OnSpeedClicked);
                _speedButton.onClick.AddListener(OnSpeedClicked);
            }

            if (_hpModeButton != null)
            {
                _hpModeButton.onClick.RemoveListener(OnHpModeClicked);
                _hpModeButton.onClick.AddListener(OnHpModeClicked);
            }

            if (_pauseButton != null)
            {
                _pauseButton.onClick.RemoveListener(OnPauseClicked);
                _pauseButton.onClick.AddListener(OnPauseClicked);
            }
        }

        private void Subscribe()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameSpeedChanged -= OnGameSpeedChanged;
                GameManager.Instance.GameSpeedChanged += OnGameSpeedChanged;
            }

            if (WorldHealthBarManager.Instance != null)
            {
                WorldHealthBarManager.Instance.DisplayModeChanged -= OnDisplayModeChanged;
                WorldHealthBarManager.Instance.DisplayModeChanged += OnDisplayModeChanged;
            }
        }

        public void RefreshAll()
        {
            float speed = GameManager.Instance != null ? GameManager.Instance.GameSpeedMultiplier : 1f;
            OnGameSpeedChanged(speed);

            HealthBarDisplayMode mode = WorldHealthBarManager.Instance != null
                ? WorldHealthBarManager.Instance.DisplayMode
                : HealthBarDisplayMode.OnDamageTimer;
            OnDisplayModeChanged(mode);
        }

        private void OnSpeedClicked()
        {
            GameManager.Instance?.CycleGameSpeed();
        }

        private void OnHpModeClicked()
        {
            WorldHealthBarManager.Instance?.CycleDisplayMode();
        }

        private void OnPauseClicked()
        {
            if (GameManager.Instance != null && GameManager.Instance.CanTogglePause)
            {
                GameManager.Instance.TogglePause();
            }
        }

        private void OnGameSpeedChanged(float speed)
        {
            if (_speedButtonText != null)
            {
                _speedButtonText.text = $"{Mathf.RoundToInt(speed)}x";
            }

            if (_speedButtonImage != null)
            {
                _speedButtonImage.color = speed > 1.1f ? _fastSpeedColor : _normalSpeedColor;
            }
        }

        private void OnDisplayModeChanged(HealthBarDisplayMode mode)
        {
            if (_hpModeButtonText != null)
            {
                _hpModeButtonText.text = WorldHealthBarManager.GetDisplayModeShortLabel(mode);
            }

            if (_hpModeButtonImage != null)
            {
                _hpModeButtonImage.color = mode == HealthBarDisplayMode.Hidden ? _hpHiddenColor : _hpActiveColor;
            }
        }
    }
}
