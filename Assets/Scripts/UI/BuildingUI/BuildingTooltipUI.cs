using UnityEngine;
using TMPro;
using DG.Tweening;
using Alchemy.Inspector;
using Game.Buildings;

namespace Game.UI.BuildingUI
{
    /// <summary>
    /// Compact hover tooltip shown above the building slot bar with stats and sell hint.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BuildingTooltipUI : MonoBehaviour
    {
        public static BuildingTooltipUI Instance { get; private set; }

        [Title("References")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _rootRect;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statsText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _hintText;

        [Title("Animation")]
        [SerializeField] private float _fadeDuration = 0.14f;

        private Tween _fadeTween;

        public void InitializeReferences(
            CanvasGroup canvasGroup,
            RectTransform rootRect,
            TMP_Text titleText,
            TMP_Text statsText,
            TMP_Text descriptionText,
            TMP_Text hintText)
        {
            _canvasGroup = canvasGroup;
            _rootRect = rootRect;
            _titleText = titleText;
            _statsText = statsText;
            _descriptionText = descriptionText;
            _hintText = hintText;

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }

            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_rootRect == null) _rootRect = GetComponent<RectTransform>();

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            _fadeTween?.Kill();
        }

        public void Show(BuildingData data, int effectiveCost, int sellRefund)
        {
            if (data == null || _canvasGroup == null) return;

            BuildingLevelStats stats = data.GetStats(1);

            if (_titleText != null)
            {
                _titleText.text = $"{data.DisplayName}  <color=#F5C542>({effectiveCost} м.)</color>";
            }

            if (_statsText != null)
            {
                string dmgPart = stats.damage > 0 ? $"  •  Урон: {stats.damage}" : "";
                string rangePart = stats.attackRange > 0.1f ? $"  •  Дальность: {stats.attackRange:0.#}" : "";
                _statsText.text = $"HP: {stats.maxHP}{dmgPart}{rangePart}";
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = data.Description;
            }

            if (_hintText != null)
            {
                _hintText.text = sellRefund > 0
                    ? $"ЛКМ — выбрать  •  ПКМ / 2xЛКМ — продать (+{sellRefund} м.)"
                    : "ЛКМ — выбрать место постройки";
            }

            _fadeTween?.Kill();
            _fadeTween = _canvasGroup.DOFade(1f, _fadeDuration)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        public void Hide()
        {
            if (_canvasGroup == null) return;
            _fadeTween?.Kill();
            _fadeTween = _canvasGroup.DOFade(0f, _fadeDuration * 0.8f)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }
}
