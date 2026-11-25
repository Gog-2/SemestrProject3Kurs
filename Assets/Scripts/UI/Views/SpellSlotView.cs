using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Spells;
using Game.UI.Tutorial;

namespace Game.UI.Views
{
    /// <summary>
    /// Pure MVC View representing a single spell scroll slot in SpellPanel.
    /// </summary>
    public class SpellSlotView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _frameImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _labelText;

        private Sprite _frameSprite;

        public void Initialize(
            int index,
            Button button,
            Image frameImage,
            Image iconImage,
            TMP_Text labelText,
            Sprite frameSprite,
            Action<int> onClicked)
        {
            _button = button;
            _frameImage = frameImage;
            _iconImage = iconImage;
            _labelText = labelText;
            _frameSprite = frameSprite;

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(() => onClicked?.Invoke(index));
            }

            if (index >= 0 && index < 5)
            {
                var target = GetComponent<TutorialTarget>() ?? gameObject.AddComponent<TutorialTarget>();
                target.SetTargetId(TutorialTargetId.BottomBar_SpellSlot_0 + index);
            }
        }

        public void Render(SpellScrollInstance scroll, bool isSelected, Sprite frameSpriteOverride = null)
        {
            if (frameSpriteOverride != null) _frameSprite = frameSpriteOverride;
            if (_frameImage != null && _frameSprite != null && _frameImage.sprite != _frameSprite)
            {
                _frameImage.sprite = _frameSprite;
                _frameImage.type = Image.Type.Sliced;
            }

            bool hasScroll = scroll.Data != null;
            if (_button != null) _button.interactable = hasScroll;

            if (hasScroll)
            {
                bool hasIcon = scroll.Data.Icon != null;
                if (_iconImage != null)
                {
                    _iconImage.sprite = scroll.Data.Icon;
                    _iconImage.enabled = hasIcon;
                }

                if (_labelText != null)
                {
                    _labelText.text = hasIcon
                        ? $"Ур. {scroll.Level}"
                        : $"{scroll.Data.SpellName}\nУр. {scroll.Level}";
                    _labelText.alignment = hasIcon ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
                }

                if (_frameImage != null)
                {
                    if (_frameSprite != null)
                    {
                        _frameImage.color = isSelected ? new Color(1f, 0.88f, 0.35f, 1f) : Color.white;
                    }
                    else
                    {
                        Color accent = scroll.Data.AccentColor;
                        _frameImage.color = isSelected
                            ? new Color(1f, 0.85f, 0.2f, 1f)
                            : new Color(accent.r * 0.45f, accent.g * 0.45f, accent.b * 0.45f, 0.92f);
                    }
                }
            }
            else
            {
                if (_iconImage != null)
                {
                    _iconImage.sprite = null;
                    _iconImage.enabled = false;
                }

                if (_labelText != null)
                {
                    _labelText.text = "+";
                    _labelText.alignment = TextAlignmentOptions.Center;
                }

                if (_frameImage != null)
                {
                    _frameImage.color = _frameSprite != null
                        ? new Color(0.75f, 0.75f, 0.80f, 0.72f)
                        : new Color(0.14f, 0.15f, 0.18f, 0.6f);
                }
            }
        }
    }
}
