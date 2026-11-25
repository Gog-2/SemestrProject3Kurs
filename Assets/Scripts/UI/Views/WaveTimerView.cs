using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Alchemy.Inspector;

namespace Game.UI.Views
{
    /// <summary>
    /// Pure MVC View for the wave timer banner and Start Wave button.
    /// </summary>
    public class WaveTimerView : MonoBehaviour
    {
        [Title("Visual Elements")]
        [SerializeField] private TMP_Text _timerText;
        [SerializeField] private Button _startWaveButton;

        [Title("Animation")]
        [SerializeField] private Vector3 _pulseStrength = new(0.10f, 0.10f, 0f);

        private Tweener _pulseTween;

        public TMP_Text TimerText => _timerText;
        public Button StartWaveButton => _startWaveButton;

        public void InitializeReferences(TMP_Text timerText, Button startWaveButton)
        {
            _timerText = timerText;
            _startWaveButton = startWaveButton;
        }

        private void OnDisable()
        {
            KillPulse();
        }

        public void SetDisplay(string text, Color color, bool pulse = false)
        {
            if (_timerText == null) return;
            _timerText.text = text;
            _timerText.color = color;

            if (pulse)
            {
                PlayPulse();
            }
        }

        public void SetStartButtonVisible(bool visible)
        {
            if (_startWaveButton != null)
            {
                _startWaveButton.gameObject.SetActive(visible);
            }
        }

        public void PlayPulse()
        {
            if (_timerText == null) return;
            _pulseTween?.Complete();
            _timerText.transform.localScale = Vector3.one;
            _pulseTween = _timerText.transform.DOPunchScale(_pulseStrength, 0.25f, 8, 1f)
                .SetLink(gameObject)
                .SetUpdate(true);
        }

        public void KillPulse()
        {
            if (_pulseTween.IsActive()) _pulseTween.Kill();
            if (_timerText != null) _timerText.transform.localScale = Vector3.one;
        }
    }
}
