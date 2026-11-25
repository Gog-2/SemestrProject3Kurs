using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Alchemy.Inspector;
using Game.UI;

namespace Game.Core
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Title("State")]
        [ShowInInspector, ReadOnly]
        private GameState _currentState = GameState.Playing;

        [Title("UI Connections")]
        [SerializeField] private PauseUI _pauseUI;
        [SerializeField] private GameOverUI _gameOverUI;

        [Title("Pause Settings")]
        [SerializeField] private bool _allowPauseKey = true;

        private GameState _previousStateBeforePause = GameState.Playing;
        private bool _metaResultsCommitted;

        public GameState CurrentState => _currentState;
        public bool IsPaused => _currentState == GameState.Paused;
        public bool CanTogglePause => _currentState == GameState.Playing || _currentState == GameState.Paused;
        public float GameSpeedMultiplier { get; private set; } = 1f;

        public event Action<GameState> StateChanged;
        public event Action<bool> PauseToggled;
        public event Action<float> GameSpeedChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _metaResultsCommitted = false;
            Time.timeScale = 1f;

            if (_pauseUI == null) _pauseUI = FindAnyObjectByType<PauseUI>();
            if (_gameOverUI == null) _gameOverUI = FindAnyObjectByType<GameOverUI>();
        }

        private void Start()
        {
            RegisterInput();
        }

        private void OnEnable()
        {
            RegisterInput();
        }

        private void OnDisable()
        {
            UnregisterInput();
        }

        private void OnDestroy()
        {
            UnregisterInput();

            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void RegisterInput()
        {
            UnregisterInput();
            if (InputManager.Instance == null) return;
            InputManager.Instance.PausePressed += OnPausePressed;
        }

        private void UnregisterInput()
        {
            if (InputManager.Instance == null) return;
            InputManager.Instance.PausePressed -= OnPausePressed;
        }

        private void OnPausePressed()
        {
            if (_allowPauseKey && CanTogglePause)
            {
                TogglePause();
            }
        }

        public void SetState(GameState newState)
        {
            if (_currentState == newState) return;

            _currentState = newState;

            if (_currentState == GameState.Paused)
            {
                Time.timeScale = 0f;
                _pauseUI?.SetVisible(true);
                PauseToggled?.Invoke(true);
            }
            else if (_currentState == GameState.GameOver || _currentState == GameState.Victory)
            {
                bool isVictory = _currentState == GameState.Victory;
                CommitRunMetaResults(isVictory);

                Time.timeScale = 0f;
                _pauseUI?.SetVisible(false);
                PauseToggled?.Invoke(false);

                _gameOverUI?.Show(isVictory: isVictory);
            }
            else if (_currentState == GameState.Playing)
            {
                Time.timeScale = GameSpeedMultiplier;
                _pauseUI?.SetVisible(false);
                PauseToggled?.Invoke(false);
            }

            StateChanged?.Invoke(_currentState);
        }

        public void SetGameSpeed(float speed)
        {
            float clamped = Mathf.Clamp(speed, 1f, 3f);
            if (Mathf.Approximately(GameSpeedMultiplier, clamped)) return;

            GameSpeedMultiplier = clamped;
            if (_currentState == GameState.Playing)
            {
                Time.timeScale = GameSpeedMultiplier;
            }
            GameSpeedChanged?.Invoke(GameSpeedMultiplier);
        }

        public void CycleGameSpeed()
        {
            float next = GameSpeedMultiplier < 1.5f ? 2f : (GameSpeedMultiplier < 2.5f ? 3f : 1f);
            SetGameSpeed(next);
        }

        [Button]
        public void TogglePause()
        {
            if (_currentState == GameState.Paused)
            {
                ResumeGame();
            }
            else if (_currentState == GameState.Playing)
            {
                PauseGame();
            }
        }

        [Button]
        public void PauseGame()
        {
            if (_currentState == GameState.Paused || _currentState == GameState.GameOver || _currentState == GameState.Victory)
            {
                return;
            }

            _previousStateBeforePause = _currentState;
            SetState(GameState.Paused);
        }

        [Button]
        public void ResumeGame()
        {
            if (_currentState != GameState.Paused) return;

            SetState(_previousStateBeforePause == GameState.Paused ? GameState.Playing : _previousStateBeforePause);
        }

        [Button]
        public void RestartCurrentScene()
        {
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
        }

        [Button]
        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            // Checks if scene "MainMenu" exists in BuildSettings, otherwise load index 0 or log
            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
            else
            {
                Debug.LogWarning("[GameManager] 'MainMenu' scene not found in Build Settings! Loading scene index 0.");
                SceneManager.LoadScene(0);
            }
        }

        private void CommitRunMetaResults(bool isVictory)
        {
            if (_metaResultsCommitted) return;
            _metaResultsCommitted = true;

            int diamondsEarned = RunStatistics.Instance != null
                ? RunStatistics.Instance.DiamondsEarned
                : (PlayerWallet.Instance != null ? PlayerWallet.Instance.Diamonds : 0);

            if (diamondsEarned > 0)
            {
                MetaSaveManager.AddDiamonds(diamondsEarned);
            }

            if (isVictory)
            {
                MetaSaveManager.UnlockNextDifficultyAfterVictory(RunConfig.ActiveDifficulty);
            }
        }
    }
}
