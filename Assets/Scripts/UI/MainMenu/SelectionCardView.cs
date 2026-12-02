using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI.MainMenu
{
    public class SelectionCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Outline _border;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _subtitleText;
        [SerializeField] private TMP_Text _statusText;

        public void BindClick(int index, Action<int> onClicked)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onClicked?.Invoke(index));
        }

        public void Render(
            Sprite icon,
            string title,
            string subtitle,
            bool unlocked,
            bool isSavedSelected,
            bool isInspected,
            int diamondCost,
            string selectedLabel = "ВЫБРАНО",
            string unlockedLabel = "ДОСТУПНО")
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _icon.preserveAspect = true;
            _icon.color = Color.white;

            _titleText.text = title;

            _subtitleText.text = subtitle;
            _subtitleText.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));

            _statusText.text = isSavedSelected
                ? selectedLabel
                : (unlocked ? unlockedLabel : $"{diamondCost} алм.");
            _statusText.color = isSavedSelected
                ? new Color(1f, 0.86f, 0.30f)
                : (unlocked ? new Color(0.65f, 0.85f, 1f) : new Color(0.95f, 0.55f, 0.45f));

            _background.color = isSavedSelected
                ? new Color(0.18f, 0.24f, 0.32f, 0.96f)
                : (isInspected ? new Color(0.15f, 0.18f, 0.26f, 0.94f) : new Color(0.09f, 0.11f, 0.16f, 0.88f));

            _border.effectColor = isSavedSelected
                ? new Color(1f, 0.82f, 0.25f, 1f)
                : (isInspected ? new Color(0.55f, 0.78f, 1f, 0.9f) : new Color(0.30f, 0.34f, 0.42f, 0.6f));
        }
    }
}
