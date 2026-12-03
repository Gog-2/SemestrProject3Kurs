using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;
using Game.Core;
using Game.Data;

namespace Game.UI.MainMenu
{
    public class ArenaSelectionUI : MonoBehaviour
    {
        [Title("References")]
        [SerializeField] private List<ArenaData> _allArenas = new();
        [SerializeField] private Image _previewImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _descriptionText;

        [Title("Controls")]
        [SerializeField] private Button _prevButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionButtonText;

        [Title("Arena Cards Strip")]
        [SerializeField] private Transform _cardsContainer;
        [SerializeField] private SelectionCardView _cardPrefab;

        private readonly List<SelectionCardView> _cards = new();
        private int _currentIndex = 0;

        public ArenaData SelectedArena => _allArenas.Count > 0 ? _allArenas[_currentIndex] : null;

        private void Awake()
        {
            _prevButton.onClick.AddListener(OnPrevClicked);
            _nextButton.onClick.AddListener(OnNextClicked);
            _actionButton.onClick.AddListener(OnActionClicked);

            SelectionCardStripHelper.BuildCards(_cardsContainer, _cardPrefab, _allArenas.Count, _cards, OnCardClicked);
        }

        private void OnEnable()
        {
            MetaSaveManager.UnlocksChanged += RefreshDisplay;
            RefreshDisplay();
        }

        private void OnDisable()
        {
            MetaSaveManager.UnlocksChanged -= RefreshDisplay;
        }

        public void RefreshDisplay()
        {
            if (_allArenas.Count == 0) return;

            _currentIndex = Mathf.Clamp(_currentIndex, 0, _allArenas.Count - 1);
            ArenaData arena = _allArenas[_currentIndex];
            if (arena == null) return;

            _nameText.text = arena.ArenaName;
            _descriptionText.text = arena.Description;

            if (_previewImage != null)
            {
                Sprite icon = ResolveArenaIcon(arena);
                _previewImage.sprite = icon;
                _previewImage.enabled = icon != null;
            }

            bool isUnlocked = MetaSaveManager.IsArenaUnlocked(arena.Id);

            if (isUnlocked)
            {
                bool isSelected = MetaSaveManager.Data.SelectedArenaId == arena.Id;
                _actionButtonText.text = isSelected ? "ВЫБРАНА" : "ВЫБРАТЬ";
            }
            else
            {
                _actionButtonText.text = $"ОТКРЫТЬ ({arena.DiamondCost} алм.)";
            }

            if (RunConfig.Instance != null && isUnlocked)
            {
                RunConfig.Instance.SelectedArena = arena;
            }

            RefreshCards();
        }

        private void RefreshCards()
        {
            string savedId = MetaSaveManager.Data?.SelectedArenaId;
            for (int i = 0; i < _cards.Count && i < _allArenas.Count; i++)
            {
                ArenaData a = _allArenas[i];
                if (a == null) continue;
                bool unlocked = MetaSaveManager.IsArenaUnlocked(a.Id);
                string sub = a.WaveConfigs != null && a.WaveConfigs.Count > 0 ? $"Волн: {a.WaveConfigs.Count}" : string.Empty;
                _cards[i].Render(
                    ResolveArenaIcon(a),
                    a.ArenaName,
                    sub,
                    unlocked,
                    unlocked && savedId == a.Id,
                    i == _currentIndex,
                    a.DiamondCost,
                    "ВЫБРАНА",
                    "ОТКРЫТА");
            }
        }

        private void OnCardClicked(int index)
        {
            if (index < 0 || index >= _allArenas.Count) return;
            _currentIndex = index;
            ArenaData arena = _allArenas[index];
            if (arena != null && MetaSaveManager.IsArenaUnlocked(arena.Id))
            {
                SelectArena(arena);
            }
            else
            {
                RefreshDisplay();
            }
        }

        private static Sprite ResolveArenaIcon(ArenaData arena)
        {
            if (arena == null) return null;
            if (arena.Preview != null) return arena.Preview;
            if (arena.PropSprites != null && arena.PropSprites.Length > 0 && arena.PropSprites[0] != null)
            {
                return arena.PropSprites[0];
            }
            return null;
        }

        private void OnPrevClicked()
        {
            if (_allArenas.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _allArenas.Count) % _allArenas.Count;
            RefreshDisplay();
        }

        private void OnNextClicked()
        {
            if (_allArenas.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _allArenas.Count;
            RefreshDisplay();
        }

        private void OnActionClicked()
        {
            if (_allArenas.Count == 0) return;
            ArenaData arena = _allArenas[_currentIndex];
            if (arena == null) return;

            if (!MetaSaveManager.IsArenaUnlocked(arena.Id))
            {
                if (MetaSaveManager.TryUnlockArena(arena.Id, arena.DiamondCost))
                {
                    SelectArena(arena);
                }
                else
                {
                    Debug.Log("[ArenaSelectionUI] Недостаточно алмазов для открытия арены!");
                }
            }
            else
            {
                SelectArena(arena);
            }
        }

        private void SelectArena(ArenaData arena)
        {
            MetaSaveManager.SetSelected(null, arena.Id, null);
            if (RunConfig.Instance != null)
            {
                RunConfig.Instance.SelectedArena = arena;
            }
            RefreshDisplay();
        }
    }
}
