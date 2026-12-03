using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;
using Game.Core;
using Game.Data;

namespace Game.UI.MainMenu
{
    public class WeaponSelectionUI : MonoBehaviour
    {
        [Title("References")]
        [SerializeField] private List<WeaponSelectionData> _allWeapons = new();
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _descriptionText;

        [Title("Controls")]
        [SerializeField] private Button _prevButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionButtonText;

        [Title("Weapon Cards Strip")]
        [SerializeField] private Transform _cardsContainer;
        [SerializeField] private SelectionCardView _cardPrefab;

        private readonly List<SelectionCardView> _cards = new();
        private int _currentIndex = 0;

        public WeaponSelectionData SelectedWeapon => _allWeapons.Count > 0 ? _allWeapons[_currentIndex] : null;

        private void Awake()
        {
            _prevButton.onClick.AddListener(OnPrevClicked);
            _nextButton.onClick.AddListener(OnNextClicked);
            _actionButton.onClick.AddListener(OnActionClicked);

            SelectionCardStripHelper.BuildCards(_cardsContainer, _cardPrefab, _allWeapons.Count, _cards, OnCardClicked);
        }

        private void OnEnable()
        {
            MetaSaveManager.UnlocksChanged += RefreshDisplay;
            SyncIndexToSavedWeapon();
            RefreshDisplay();
        }

        private void SyncIndexToSavedWeapon()
        {
            string selectedId = MetaSaveManager.Data?.SelectedWeaponId;
            if (string.IsNullOrEmpty(selectedId)) return;

            for (int i = 0; i < _allWeapons.Count; i++)
            {
                if (_allWeapons[i] != null && _allWeapons[i].Id == selectedId)
                {
                    _currentIndex = i;
                    return;
                }
            }
        }

        private void OnDisable()
        {
            MetaSaveManager.UnlocksChanged -= RefreshDisplay;
        }

        public void RefreshDisplay()
        {
            if (_allWeapons.Count == 0) return;

            _currentIndex = Mathf.Clamp(_currentIndex, 0, _allWeapons.Count - 1);
            WeaponSelectionData weapon = _allWeapons[_currentIndex];
            if (weapon == null) return;

            _nameText.text = weapon.WeaponName;
            _descriptionText.text = weapon.Description;

            if (_iconImage != null)
            {
                _iconImage.sprite = weapon.Icon;
                _iconImage.enabled = weapon.Icon != null;
            }

            bool isUnlocked = MetaSaveManager.IsWeaponUnlocked(weapon.Id);

            if (isUnlocked)
            {
                bool isSelected = MetaSaveManager.Data.SelectedWeaponId == weapon.Id;
                _actionButtonText.text = isSelected ? "ВЫБРАНО" : "ВЫБРАТЬ";
            }
            else
            {
                _actionButtonText.text = $"ОТКРЫТЬ ({weapon.DiamondCost} алм.)";
            }

            if (RunConfig.Instance != null && isUnlocked)
            {
                RunConfig.Instance.SelectedWeapon = weapon;
            }

            RefreshCards();
        }

        private void RefreshCards()
        {
            string savedId = MetaSaveManager.Data?.SelectedWeaponId;
            for (int i = 0; i < _cards.Count && i < _allWeapons.Count; i++)
            {
                WeaponSelectionData w = _allWeapons[i];
                if (w == null) continue;
                bool unlocked = MetaSaveManager.IsWeaponUnlocked(w.Id);
                _cards[i].Render(
                    w.Icon,
                    w.WeaponName,
                    string.Empty,
                    unlocked,
                    unlocked && savedId == w.Id,
                    i == _currentIndex,
                    w.DiamondCost);
            }
        }

        private void OnCardClicked(int index)
        {
            if (index < 0 || index >= _allWeapons.Count) return;
            _currentIndex = index;
            WeaponSelectionData weapon = _allWeapons[index];
            if (weapon != null && MetaSaveManager.IsWeaponUnlocked(weapon.Id))
            {
                SelectWeapon(weapon);
            }
            else
            {
                RefreshDisplay();
            }
        }

        private void OnPrevClicked()
        {
            if (_allWeapons.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _allWeapons.Count) % _allWeapons.Count;
            RefreshDisplay();
        }

        private void OnNextClicked()
        {
            if (_allWeapons.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _allWeapons.Count;
            RefreshDisplay();
        }

        private void OnActionClicked()
        {
            if (_allWeapons.Count == 0) return;
            WeaponSelectionData weapon = _allWeapons[_currentIndex];
            if (weapon == null) return;

            if (!MetaSaveManager.IsWeaponUnlocked(weapon.Id))
            {
                if (MetaSaveManager.TryUnlockWeapon(weapon.Id, weapon.DiamondCost))
                {
                    SelectWeapon(weapon);
                }
                else
                {
                    Debug.Log("[WeaponSelectionUI] Недостаточно алмазов для открытия орудия!");
                }
            }
            else
            {
                SelectWeapon(weapon);
            }
        }

        private void SelectWeapon(WeaponSelectionData weapon)
        {
            MetaSaveManager.SetSelected(null, null, weapon.Id);
            if (RunConfig.Instance != null)
            {
                RunConfig.Instance.SelectedWeapon = weapon;
            }
            RefreshDisplay();
        }
    }
}
