using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI.MainMenu
{
    public class ShopItemRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private Image _actionButtonImage;
        [SerializeField] private TMP_Text _actionButtonText;

        public void Setup(string title, string description, string actionText, bool interactable, TMP_FontAsset fontOverride, Action onClick)
        {
            if (fontOverride != null)
            {
                _titleText.font = fontOverride;
                _descriptionText.font = fontOverride;
                _actionButtonText.font = fontOverride;
            }

            _titleText.text = title;
            _descriptionText.text = description;
            _actionButtonText.text = actionText;

            _actionButtonImage.color = interactable
                ? new Color(0.22f, 0.62f, 0.3f, 1f)
                : new Color(0.32f, 0.34f, 0.38f, 1f);

            _actionButton.interactable = interactable;
            _actionButton.onClick.RemoveAllListeners();
            _actionButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}
