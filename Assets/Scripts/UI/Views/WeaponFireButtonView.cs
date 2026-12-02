using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;

namespace Game.UI.Views
{
    public class WeaponFireButtonView : MonoBehaviour
    {
        [Title("Visual Elements")]
        [SerializeField] private Image _buttonImage;
        [SerializeField] private Image _cooldownMaskImage;
        [SerializeField] private TMP_Text _legacyCooldownText;

        [Title("Colors")]
        [SerializeField] private Color _readyColor = Color.white;
        [SerializeField] private Color _aimingColor = new(1f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _cooldownMaskColor = new(0.04f, 0.05f, 0.08f, 0.76f);

        private bool _isAiming;
        private float _cooldownRatio;

        public void InitializeReferences(Image buttonImage, Image cooldownMaskImage, TMP_Text legacyCooldownText = null)
        {
            _buttonImage = buttonImage;
            _cooldownMaskImage = cooldownMaskImage;
            _legacyCooldownText = legacyCooldownText;
            HideLegacyText();
            ConfigureMask();
            ApplyVisuals();
        }

        private void Awake()
        {
            HideLegacyText();
            ConfigureMask();
            ApplyVisuals();
        }

        public void SetCooldownProgress(float remaining, float total)
        {
            _cooldownRatio = total > 0.001f ? Mathf.Clamp01(remaining / total) : 0f;
            ApplyVisuals();
        }

        public void SetAiming(bool isAiming)
        {
            _isAiming = isAiming;
            ApplyVisuals();
        }

        private void HideLegacyText()
        {
            if (_legacyCooldownText != null)
            {
                _legacyCooldownText.text = string.Empty;
                _legacyCooldownText.gameObject.SetActive(false);
            }
        }

        private void ConfigureMask()
        {
            _cooldownMaskImage.type = Image.Type.Filled;
            _cooldownMaskImage.fillMethod = Image.FillMethod.Radial360;
            _cooldownMaskImage.fillOrigin = (int)Image.Origin360.Top;
            _cooldownMaskImage.fillClockwise = true;
            _cooldownMaskImage.color = _cooldownMaskColor;
            _cooldownMaskImage.raycastTarget = false;
        }

        private void ApplyVisuals()
        {
            bool onCooldown = _cooldownRatio > 0.002f;
            _cooldownMaskImage.enabled = onCooldown;
            _cooldownMaskImage.fillAmount = _cooldownRatio;
            _buttonImage.color = _isAiming ? _aimingColor : _readyColor;
        }
    }
}
