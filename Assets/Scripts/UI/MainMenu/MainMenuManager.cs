using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Alchemy.Inspector;
using Game.Core;

namespace Game.UI.MainMenu
{
    public class MainMenuManager : MonoBehaviour
    {
        [Title("Panels")]
        [SerializeField] private GameObject _titlePanel;
        [SerializeField] private GameObject _knightSelectionPanel;
        [SerializeField] private GameObject _arenaSelectionPanel;
        [SerializeField] private GameObject _weaponSelectionPanel;
        [SerializeField] private GameObject _difficultySelectionPanel;
        [SerializeField] private GameObject _shopPanel;
        [SerializeField] private GameObject _settingsPanel;

        [Title("Header")]
        [SerializeField] private TMP_Text _diamondBalanceText;

        [Title("Title Screen Buttons")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _quitButton;

        [Title("Wizard Flow Buttons")]
        [SerializeField] private Button _knightToArenaButton;
        [SerializeField] private Button _arenaToWeaponButton;
        [SerializeField] private Button _weaponToDifficultyButton;
        [SerializeField] private Button _startRunButton;
        [SerializeField] private Button _backToTitleButton;

        private void Awake()
        {
            MetaSaveManager.ApplyAudioVolumes();

            _playButton.onClick.AddListener(OpenKnightSelection);
            _shopButton.onClick.AddListener(OpenShop);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(OnQuitClicked);

            _knightToArenaButton.onClick.AddListener(OpenArenaSelection);
            _arenaToWeaponButton.onClick.AddListener(OpenWeaponSelection);
            _weaponToDifficultyButton.onClick.AddListener(OpenDifficultySelection);
            _startRunButton.onClick.AddListener(StartRun);
            _backToTitleButton.onClick.AddListener(OpenTitle);

            OpenTitle();
        }

        private void Start()
        {
            var audio = Game.Audio.AudioManager.Instance;
            if (audio != null && audio.Catalog != null && audio.Catalog.MainMenuMusic != null)
            {
                audio.PlayMusic(audio.Catalog.MainMenuMusic);
            }
        }

        private void OnEnable()
        {
            MetaSaveManager.DiamondsChanged += UpdateBalance;
            UpdateBalance();
        }

        private void OnDisable()
        {
            MetaSaveManager.DiamondsChanged -= UpdateBalance;
        }

        private void UpdateBalance()
        {
            _diamondBalanceText.text = $"Алмазы: {MetaSaveManager.Data.Diamonds}";
        }

        public void OpenTitle()
        {
            HideAllPanels();
            _titlePanel.SetActive(true);
        }

        public void OpenKnightSelection()
        {
            HideAllPanels();
            _knightSelectionPanel.SetActive(true);
        }

        public void OpenArenaSelection()
        {
            HideAllPanels();
            _arenaSelectionPanel.SetActive(true);
        }

        public void OpenWeaponSelection()
        {
            HideAllPanels();
            _weaponSelectionPanel.SetActive(true);
        }

        public void OpenDifficultySelection()
        {
            HideAllPanels();
            if (_difficultySelectionPanel != null)
            {
                _difficultySelectionPanel.SetActive(true);
            }
        }

        public void OpenShop()
        {
            HideAllPanels();
            _shopPanel.SetActive(true);
        }

        public void OpenSettings()
        {
            HideAllPanels();
            if (_settingsPanel != null)
            {
                _settingsPanel.SetActive(true);
            }
        }

        public void StartRun()
        {
            string sceneToLoad = "SampleScene";

            if (RunConfig.Instance != null && RunConfig.Instance.SelectedArena != null && !string.IsNullOrEmpty(RunConfig.Instance.SelectedArena.SceneName))
            {
                sceneToLoad = RunConfig.Instance.SelectedArena.SceneName;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneToLoad);
        }

        private void HideAllPanels()
        {
            _titlePanel.SetActive(false);
            _knightSelectionPanel.SetActive(false);
            _arenaSelectionPanel.SetActive(false);
            _weaponSelectionPanel.SetActive(false);
            if (_difficultySelectionPanel != null) _difficultySelectionPanel.SetActive(false);
            _shopPanel.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
