using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;
using Game.Core;

namespace Game.UI.MainMenu
{
    public class DifficultySelectionUI : MonoBehaviour
    {
        [Title("Difficulty Buttons")]
        [SerializeField] private Button _baseButton;
        [SerializeField] private Button _hardButton;
        [SerializeField] private Button _legendaryButton;
        [SerializeField] private Image _baseButtonImage;
        [SerializeField] private Image _hardButtonImage;
        [SerializeField] private Image _legendaryButtonImage;

        [Title("Labels & Description")]
        [SerializeField] private TMP_Text _baseButtonText;
        [SerializeField] private TMP_Text _hardButtonText;
        [SerializeField] private TMP_Text _legendaryButtonText;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private Image _previewImage;

        [Title("Difficulty Icons (Assign Generated Sprites)")]
        [SerializeField] private Sprite _baseIcon;
        [SerializeField] private Sprite _hardIcon;
        [SerializeField] private Sprite _legendaryIcon;

        [Title("Difficulty Cards Strip")]
        [SerializeField] private Transform _cardsContainer;
        [SerializeField] private SelectionCardView _cardPrefab;

        [Title("Colors")]
        [SerializeField] private Color _selectedColor = new(0.22f, 0.58f, 0.32f, 1f);
        [SerializeField] private Color _unlockedColor = new(0.20f, 0.35f, 0.55f, 1f);
        [SerializeField] private Color _lockedColor = new(0.22f, 0.22f, 0.26f, 0.70f);

        private static readonly DifficultyMode[] Modes =
        {
            DifficultyMode.Base,
            DifficultyMode.Hard,
            DifficultyMode.Legendary
        };

        private readonly List<SelectionCardView> _cards = new();

        private void Awake()
        {
            BindButtons();
            if (_cardsContainer != null)
            {
                SelectionCardStripHelper.BuildCards(_cardsContainer, _cardPrefab, Modes.Length, _cards, OnCardClicked);
            }
        }

        private void OnEnable()
        {
            MetaSaveManager.UnlocksChanged += RefreshDisplay;
            MetaSaveManager.SelectedDifficultyChanged += OnSelectedDifficultyChanged;
            RefreshDisplay();
        }

        private void OnDisable()
        {
            MetaSaveManager.UnlocksChanged -= RefreshDisplay;
            MetaSaveManager.SelectedDifficultyChanged -= OnSelectedDifficultyChanged;
        }

        public void InitializeReferences(
            Button baseButton,
            Button hardButton,
            Button legendaryButton,
            TMP_Text baseText,
            TMP_Text hardText,
            TMP_Text legendaryText,
            TMP_Text descriptionText)
        {
            _baseButton = baseButton;
            _hardButton = hardButton;
            _legendaryButton = legendaryButton;
            _baseButtonText = baseText;
            _hardButtonText = hardText;
            _legendaryButtonText = legendaryText;
            _descriptionText = descriptionText;
            BindButtons();
        }

        private void BindButtons()
        {
            if (_baseButton != null)
            {
                _baseButton.onClick.RemoveListener(SelectBase);
                _baseButton.onClick.AddListener(SelectBase);
            }

            if (_hardButton != null)
            {
                _hardButton.onClick.RemoveListener(SelectHard);
                _hardButton.onClick.AddListener(SelectHard);
            }

            if (_legendaryButton != null)
            {
                _legendaryButton.onClick.RemoveListener(SelectLegendary);
                _legendaryButton.onClick.AddListener(SelectLegendary);
            }
        }

        public void SelectDifficulty(DifficultyMode mode)
        {
            if (!MetaSaveManager.IsDifficultyUnlocked(mode))
            {
                RefreshDisplay();
                return;
            }

            MetaSaveManager.SetSelectedDifficulty(mode);
            SyncRunConfig(mode);
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            DifficultyMode selected = MetaSaveManager.Data.SelectedDifficulty;
            if (!MetaSaveManager.IsDifficultyUnlocked(selected))
            {
                selected = DifficultyMode.Base;
                MetaSaveManager.SetSelectedDifficulty(selected);
            }

            SyncRunConfig(selected);

            UpdateButtonVisual(_baseButton, _baseButtonImage, _baseButtonText, DifficultyMode.Base, selected);
            UpdateButtonVisual(_hardButton, _hardButtonImage, _hardButtonText, DifficultyMode.Hard, selected);
            UpdateButtonVisual(_legendaryButton, _legendaryButtonImage, _legendaryButtonText, DifficultyMode.Legendary, selected);

            if (_descriptionText != null)
            {
                string desc = DifficultyModifiers.GetDescription(selected);
                if (!MetaSaveManager.IsDifficultyUnlocked(DifficultyMode.Hard))
                {
                    desc += "\n[Усложнённая: победите на Базовой • Легендарная: победите на Усложнённой]";
                }
                else if (!MetaSaveManager.IsDifficultyUnlocked(DifficultyMode.Legendary))
                {
                    desc += "\n[Легендарная: победите на Усложнённой для открытия]";
                }
                _descriptionText.text = desc;
            }

            if (_titleText != null)
            {
                _titleText.text = GetTitle(selected);
            }

            if (_previewImage != null)
            {
                Sprite icon = GetIcon(selected);
                _previewImage.sprite = icon;
                _previewImage.enabled = icon != null;
            }

            RefreshCards(selected);
        }

        private void RefreshCards(DifficultyMode selected)
        {
            for (int i = 0; i < _cards.Count && i < Modes.Length; i++)
            {
                DifficultyMode mode = Modes[i];
                bool unlocked = MetaSaveManager.IsDifficultyUnlocked(mode);
                string sub = mode switch
                {
                    DifficultyMode.Base => "x1.0 наград",
                    DifficultyMode.Hard => "x1.25 наград",
                    DifficultyMode.Legendary => "x1.5 наград",
                    _ => string.Empty
                };

                _cards[i].Render(
                    GetIcon(mode),
                    GetTitle(mode),
                    sub,
                    unlocked,
                    unlocked && selected == mode,
                    selected == mode,
                    0,
                    "ВЫБРАНА",
                    "ОТКРЫТА");
            }
        }

        private void OnCardClicked(int index)
        {
            if (index < 0 || index >= Modes.Length) return;
            SelectDifficulty(Modes[index]);
        }

        private static string GetTitle(DifficultyMode mode)
        {
            return mode switch
            {
                DifficultyMode.Base => "Базовая",
                DifficultyMode.Hard => "Усложнённая",
                DifficultyMode.Legendary => "Легендарная",
                _ => mode.ToString()
            };
        }

        private Sprite GetIcon(DifficultyMode mode)
        {
            return mode switch
            {
                DifficultyMode.Base => _baseIcon,
                DifficultyMode.Hard => _hardIcon,
                DifficultyMode.Legendary => _legendaryIcon,
                _ => null
            };
        }

        private void UpdateButtonVisual(Button button, Image buttonImage, TMP_Text label, DifficultyMode mode, DifficultyMode selected)
        {
            bool unlocked = MetaSaveManager.IsDifficultyUnlocked(mode);
            bool isSelected = selected == mode;

            if (button != null)
            {
                button.interactable = unlocked;
            }

            if (buttonImage != null)
            {
                buttonImage.color = !unlocked
                    ? _lockedColor
                    : (isSelected ? _selectedColor : _unlockedColor);
            }

            if (label != null)
            {
                string title = DifficultyModifiers.GetDisplayName(mode);
                label.text = unlocked ? title : $"{title} (Закрыто)";
            }
        }

        private void OnSelectedDifficultyChanged(DifficultyMode mode)
        {
            SyncRunConfig(mode);
            RefreshDisplay();
        }

        private static void SyncRunConfig(DifficultyMode mode)
        {
            if (RunConfig.Instance != null)
            {
                RunConfig.Instance.SelectedDifficulty = mode;
            }
        }

        private void SelectBase() => SelectDifficulty(DifficultyMode.Base);
        private void SelectHard() => SelectDifficulty(DifficultyMode.Hard);
        private void SelectLegendary() => SelectDifficulty(DifficultyMode.Legendary);
    }
}
