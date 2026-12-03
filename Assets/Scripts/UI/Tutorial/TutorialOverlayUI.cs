using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Tutorial;

namespace Game.UI.Tutorial
{
    public class TutorialOverlayUI : MonoBehaviour, ICanvasRaycastFilter
    {
        [SerializeField] private GameObject _rootPanel;
        [SerializeField] private Image _backdropBlocker;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _stepCounterText;
        [SerializeField] private Button _nextButton;
        [SerializeField] private RectTransform _nextButtonRect;
        [SerializeField] private Button _skipButton;
        [SerializeField] private RectTransform _skipButtonRect;
        [SerializeField] private RectTransform _highlightFrame;
        [SerializeField] private RectTransform _pointerArrow;

        private readonly Vector3[] _cornersBuffer = new Vector3[4];
        private RectTransform _activeTargetRect;
        private Transform _activeWorldTarget;
        private Vector2 _worldHighlightSize = new(96f, 96f);
        private bool _lockOtherUI;
        private Vector2 _arrowBasePos;

        public event Action NextClicked;
        public event Action SkipClicked;

        private void Awake()
        {
            _nextButton.onClick.AddListener(() => NextClicked?.Invoke());
            _skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
        }

        private void Update()
        {
            if (!_rootPanel.activeSelf) return;

            if (_activeTargetRect != null)
            {
                PositionHighlight(_activeTargetRect);
            }
            else if (_activeWorldTarget != null)
            {
                PositionWorldHighlight(_activeWorldTarget);
            }

            if (_pointerArrow.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5f) * 8f;
                _pointerArrow.anchoredPosition = _arrowBasePos + new Vector2(0f, bob);
            }
        }

        public void ShowStep(TutorialStepData step, int stepIndex, int totalSteps)
        {
            _rootPanel.SetActive(true);
            gameObject.SetActive(true);

            _lockOtherUI = step.LockOtherUI;
            _backdropBlocker.raycastTarget = _lockOtherUI;
            _backdropBlocker.color = _lockOtherUI
                ? new Color(0f, 0f, 0f, 0.30f)
                : new Color(0f, 0f, 0f, 0.0f);

            _titleText.text = step.Title;
            _descriptionText.text = step.Description;
            _stepCounterText.text = $"Шаг {stepIndex + 1} / {totalSteps}";

            _nextButton.gameObject.SetActive(step.Trigger == TutorialCompletionTrigger.ManualNext);
            _skipButton.gameObject.SetActive(step.ShowSkipButton);

            SetUITarget(step.TargetUI);
        }

        public void SetUITarget(TutorialTargetId targetId)
        {
            _activeWorldTarget = null;
            if (TutorialTarget.TryGet(targetId, out RectTransform targetRect))
            {
                _activeTargetRect = targetRect;
                _highlightFrame.gameObject.SetActive(true);
                _pointerArrow.gameObject.SetActive(true);
                PositionHighlight(targetRect);
            }
            else
            {
                _activeTargetRect = null;
                _highlightFrame.gameObject.SetActive(false);
                _pointerArrow.gameObject.SetActive(false);
            }
        }

        public void SetWorldTarget(Transform worldTarget, Vector2? screenSize = null)
        {
            _activeTargetRect = null;
            _activeWorldTarget = worldTarget;
            if (screenSize.HasValue)
            {
                _worldHighlightSize = screenSize.Value;
            }

            bool hasTarget = _activeWorldTarget != null;
            _highlightFrame.gameObject.SetActive(hasTarget);
            _pointerArrow.gameObject.SetActive(hasTarget);

            if (hasTarget)
            {
                PositionWorldHighlight(_activeWorldTarget);
            }
        }

        public void Hide()
        {
            _activeTargetRect = null;
            _activeWorldTarget = null;
            _lockOtherUI = false;
            _rootPanel.SetActive(false);
            gameObject.SetActive(false);
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            if (!_lockOtherUI) return false;

            if (_skipButton.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(_skipButtonRect, sp, eventCamera))
            {
                return false;
            }

            if (_nextButton.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(_nextButtonRect, sp, eventCamera))
            {
                return false;
            }

            if (_activeTargetRect != null && _activeTargetRect.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(_activeTargetRect, sp, eventCamera))
            {
                return false;
            }

            return true;
        }

        private void PositionHighlight(RectTransform target)
        {
            if (target == null) return;

            target.GetWorldCorners(_cornersBuffer);

            Vector3 center = (_cornersBuffer[0] + _cornersBuffer[2]) * 0.5f;
            float width = Vector3.Distance(_cornersBuffer[0], _cornersBuffer[3]);
            float height = Vector3.Distance(_cornersBuffer[0], _cornersBuffer[1]);

            _highlightFrame.position = center;
            _highlightFrame.sizeDelta = new Vector2(width + 18f, height + 18f);

            _pointerArrow.position = center + new Vector3(0f, height * 0.5f + 36f, 0f);
            _arrowBasePos = _pointerArrow.anchoredPosition;
        }

        private void PositionWorldHighlight(Transform worldTarget)
        {
            if (worldTarget == null) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 screenPos = cam.WorldToScreenPoint(worldTarget.position);
            _highlightFrame.position = screenPos;
            _highlightFrame.sizeDelta = _worldHighlightSize;

            _pointerArrow.position = screenPos + new Vector3(0f, _worldHighlightSize.y * 0.5f + 34f, 0f);
            _arrowBasePos = _pointerArrow.anchoredPosition;
        }
    }
}
