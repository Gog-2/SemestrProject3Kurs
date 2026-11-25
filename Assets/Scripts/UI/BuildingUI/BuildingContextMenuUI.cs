using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using Alchemy.Inspector;
using Game.Buildings;
using Game.UI.Tutorial;

namespace Game.UI.BuildingUI
{
    public class PointerHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Entered;
        public Action Exited;

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => Exited?.Invoke();
    }

    [RequireComponent(typeof(CanvasGroup))]
    public class BuildingContextMenuUI : MonoBehaviour
    {
        [Title("UI Elements")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _menuRect;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _combatXpText;

        [Title("Buttons")]
        [SerializeField] private Button _destroyButton;
        [SerializeField] private TMP_Text _destroyButtonText;
        [SerializeField] private Button _moveButton;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private TMP_Text _upgradeButtonText;

        [Title("Screen Positioning")]
        [SerializeField] private Vector2 _screenOffset = new(16f, 0f);

        [Title("Expand Animation")]
        [SerializeField] private float _expandDuration = 0.22f;
        [SerializeField] private float _collapseDuration = 0.12f;
        [SerializeField] private float _slideOffsetX = 18f;
        [SerializeField] private Vector3 _collapsedScale = new(0.22f, 0.86f, 1f);

        private Camera _mainCamera;
        private Building _currentBuilding;
        private Sequence _visibilitySequence;
        private float _currentSlideOffsetX;
        private int _sideSign = 1;
        private bool _isShowing;

        public void InitializeReferences(
            GameObject panelRoot,
            RectTransform menuRect,
            TMP_Text titleText,
            TMP_Text hpText,
            TMP_Text combatXpText,
            Button upgradeButton,
            TMP_Text upgradeButtonText,
            Button moveButton,
            Button destroyButton,
            TMP_Text destroyButtonText)
        {
            _panelRoot = panelRoot;
            _menuRect = menuRect;
            _titleText = titleText;
            _hpText = hpText;
            _combatXpText = combatXpText;
            _upgradeButton = upgradeButton;
            _upgradeButtonText = upgradeButtonText;
            _moveButton = moveButton;
            _destroyButton = destroyButton;
            _destroyButtonText = destroyButtonText;

            BindButtons();

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void Awake()
        {
            _mainCamera = Camera.main;

            Debug.Assert(_canvasGroup != null, "[BuildingContextMenuUI] _canvasGroup is not assigned!", this);
            Debug.Assert(_destroyButton != null, "[BuildingContextMenuUI] _destroyButton is not assigned!", this);
            Debug.Assert(_moveButton != null, "[BuildingContextMenuUI] _moveButton is not assigned!", this);
            Debug.Assert(_upgradeButton != null, "[BuildingContextMenuUI] _upgradeButton is not assigned!", this);
            Debug.Assert(_menuRect != null, "[BuildingContextMenuUI] _menuRect is not assigned!", this);

            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            BindButtons();
        }

        private void BindButtons()
        {
            if (_menuRect != null)
            {
                var panelTarget = _menuRect.GetComponent<TutorialTarget>() ?? _menuRect.gameObject.AddComponent<TutorialTarget>();
                panelTarget.SetTargetId(TutorialTargetId.ContextMenu_Panel);
            }

            if (_destroyButton != null)
            {
                _destroyButton.onClick.RemoveListener(OnDestroyClicked);
                _destroyButton.onClick.AddListener(OnDestroyClicked);

                var relay = _destroyButton.GetComponent<PointerHoverRelay>();
                if (relay == null) relay = _destroyButton.gameObject.AddComponent<PointerHoverRelay>();
                relay.Entered = OnDestroyHoverEnter;
                relay.Exited = OnDestroyHoverExit;

                var t = _destroyButton.GetComponent<TutorialTarget>() ?? _destroyButton.gameObject.AddComponent<TutorialTarget>();
                t.SetTargetId(TutorialTargetId.ContextMenu_SellBtn);
            }

            if (_moveButton != null)
            {
                _moveButton.onClick.RemoveListener(OnMoveClicked);
                _moveButton.onClick.AddListener(OnMoveClicked);

                var t = _moveButton.GetComponent<TutorialTarget>() ?? _moveButton.gameObject.AddComponent<TutorialTarget>();
                t.SetTargetId(TutorialTargetId.ContextMenu_MoveBtn);
            }

            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
                _upgradeButton.onClick.AddListener(OnUpgradeClicked);

                var t = _upgradeButton.GetComponent<TutorialTarget>() ?? _upgradeButton.gameObject.AddComponent<TutorialTarget>();
                t.SetTargetId(TutorialTargetId.ContextMenu_UpgradeBtn);
            }
        }

        private void Start()
        {
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Subscribe()
        {
            if (BuildingManager.Instance == null) return;
            BuildingManager.Instance.SelectedBuildingChanged -= OnBuildingSelected;
            BuildingManager.Instance.SelectedBuildingChanged += OnBuildingSelected;
        }

        private void OnDisable()
        {
            if (BuildingManager.Instance != null)
            {
                BuildingManager.Instance.SelectedBuildingChanged -= OnBuildingSelected;
            }
            _visibilitySequence?.Kill();
            _isShowing = false;
            WalletUI.Instance?.HideSellPreview();
        }

        private void LateUpdate()
        {
            if (_currentBuilding == null) return;
            if (_canvasGroup.alpha <= 0.01f && !_isShowing) return;
            if (_panelRoot != null && !_panelRoot.activeSelf) return;

            UpdateScreenPosition();
        }

        public void UpdateScreenPosition()
        {
            if (_currentBuilding == null) return;

            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            float halfExtentX = GetBuildingHalfWidthWorld(_currentBuilding);
            Vector3 centerWorld = _currentBuilding.transform.position;
            Vector3 rightEdgeScreen = _mainCamera.WorldToScreenPoint(centerWorld + new Vector3(halfExtentX, 0f, 0f));
            Vector3 leftEdgeScreen = _mainCamera.WorldToScreenPoint(centerWorld - new Vector3(halfExtentX, 0f, 0f));

            float menuWidth = _menuRect.rect.width > 1f ? _menuRect.rect.width : _menuRect.sizeDelta.x;
            float menuHeight = _menuRect.rect.height > 1f ? _menuRect.rect.height : _menuRect.sizeDelta.y;
            float gap = Mathf.Abs(_screenOffset.x) > 0.1f ? Mathf.Abs(_screenOffset.x) : 14f;

            bool fitsRight = (rightEdgeScreen.x + gap + menuWidth) <= (Screen.width - 12f);
            _sideSign = fitsRight ? 1 : -1;

            _menuRect.pivot = fitsRight ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);

            float anchorX = fitsRight
                ? rightEdgeScreen.x + gap + _currentSlideOffsetX
                : leftEdgeScreen.x - gap - _currentSlideOffsetX;
            float anchorY = rightEdgeScreen.y + _screenOffset.y;

            float minY = menuHeight * 0.5f + 12f;
            float maxY = Screen.height - menuHeight * 0.5f - 12f;
            anchorY = Mathf.Clamp(anchorY, minY, Mathf.Max(minY, maxY));

            if (fitsRight)
            {
                anchorX = Mathf.Clamp(anchorX, 12f, Screen.width - menuWidth - 12f);
            }
            else
            {
                anchorX = Mathf.Clamp(anchorX, menuWidth + 12f, Screen.width - 12f);
            }

            _menuRect.position = new Vector3(anchorX, anchorY, 0f);
        }

        private static float GetBuildingHalfWidthWorld(Building building)
        {
            var sr = building.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null && sr.bounds.extents.x > 0.1f)
            {
                return sr.bounds.extents.x;
            }
            return Mathf.Max(0.5f, building.Size.x * 0.5f);
        }

        public void OnBuildingSelected(Building building)
        {
            _currentBuilding = building;

            if (_currentBuilding == null)
            {
                Hide();
                return;
            }

            RefreshInfo();
            Show();
        }

        public void Show()
        {
            if (_panelRoot != null && _panelRoot != gameObject)
            {
                _panelRoot.SetActive(true);
            }

            _visibilitySequence?.Kill();
            _isShowing = true;

            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;

            // Start collapsed at the building's edge, then unfold outward smoothly
            _canvasGroup.alpha = 0f;
            _currentSlideOffsetX = -_slideOffsetX;
            if (_menuRect != null)
            {
                _menuRect.localScale = _collapsedScale;
            }

            UpdateScreenPosition();

            _visibilitySequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject);

            _visibilitySequence.Join(_canvasGroup.DOFade(1f, _expandDuration * 0.75f).SetEase(Ease.OutQuad));
            if (_menuRect != null)
            {
                _visibilitySequence.Join(_menuRect.DOScale(Vector3.one, _expandDuration).SetEase(Ease.OutBack));
            }
            _visibilitySequence.Join(DOTween.To(
                () => _currentSlideOffsetX,
                x =>
                {
                    _currentSlideOffsetX = x;
                    UpdateScreenPosition();
                },
                0f,
                _expandDuration).SetEase(Ease.OutCubic));
        }

        public void Hide()
        {
            WalletUI.Instance?.HideSellPreview();

            _visibilitySequence?.Kill();
            _isShowing = false;

            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            if (!gameObject.activeInHierarchy || (_panelRoot != null && !_panelRoot.activeSelf))
            {
                _canvasGroup.alpha = 0f;
                if (_panelRoot != null && _panelRoot != gameObject) _panelRoot.SetActive(false);
                return;
            }

            _visibilitySequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject);

            _visibilitySequence.Join(_canvasGroup.DOFade(0f, _collapseDuration).SetEase(Ease.InQuad));
            if (_menuRect != null)
            {
                _visibilitySequence.Join(_menuRect.DOScale(_collapsedScale, _collapseDuration).SetEase(Ease.InBack));
            }
            _visibilitySequence.Join(DOTween.To(
                () => _currentSlideOffsetX,
                x =>
                {
                    _currentSlideOffsetX = x;
                    UpdateScreenPosition();
                },
                -_slideOffsetX * 0.6f,
                _collapseDuration).SetEase(Ease.InQuad));

            _visibilitySequence.OnComplete(() =>
            {
                if (_panelRoot != null && _panelRoot != gameObject)
                {
                    _panelRoot.SetActive(false);
                }
            });
        }

        private void RefreshInfo()
        {
            if (_currentBuilding == null) return;

            string displayName = _currentBuilding.Data != null ? _currentBuilding.Data.DisplayName : "Постройка";
            if (_titleText != null)
            {
                _titleText.text = $"{displayName} (Ур. {_currentBuilding.CurrentLevel})";
            }

            if (_hpText != null)
            {
                _hpText.text = $"HP: {_currentBuilding.CurrentHP}/{_currentBuilding.MaxHP}";
            }

            if (_combatXpText != null)
            {
                int req = _currentBuilding.NextLevelCombatXpRequirement;
                if (_currentBuilding.IsCombatXpReady)
                {
                    _combatXpText.text = "Опыт: ГОТОВО (-25% и лечение)";
                }
                else if (req > 0)
                {
                    _combatXpText.text = $"Боевой опыт: {_currentBuilding.CombatXP}/{req}";
                }
                else
                {
                    _combatXpText.text = $"Боевой опыт: {_currentBuilding.CombatXP}";
                }
            }

            if (_destroyButtonText != null)
            {
                int refund = BuildingManager.Instance != null
                    ? BuildingManager.Instance.GetPlacedSellRefund(_currentBuilding)
                    : 0;
                _destroyButtonText.text = $"Снести [Q] (+{refund} м.)";
            }

            if (_upgradeButton != null && _upgradeButtonText != null)
            {
                if (_currentBuilding.CanUpgrade(out int upgradeCost))
                {
                    _upgradeButton.interactable = true;
                    string badge = _currentBuilding.IsCombatXpReady ? " ★" : "";
                    _upgradeButtonText.text = $"Улучшить [C] ({upgradeCost} м.){badge}";
                }
                else
                {
                    _upgradeButton.interactable = false;
                    _upgradeButtonText.text = "МАКС. УРОВЕНЬ";
                }
            }
        }

        private void OnDestroyHoverEnter()
        {
            if (_currentBuilding == null || BuildingManager.Instance == null || WalletUI.Instance == null) return;
            int refund = BuildingManager.Instance.GetPlacedSellRefund(_currentBuilding);
            if (refund > 0)
            {
                WalletUI.Instance.ShowSellPreview(refund);
            }
        }

        private void OnDestroyHoverExit()
        {
            WalletUI.Instance?.HideSellPreview();
        }

        private void OnDestroyClicked()
        {
            if (_currentBuilding != null)
            {
                WalletUI.Instance?.HideSellPreview();
                BuildingManager.Instance.SellBuilding(_currentBuilding);
            }
        }

        private void OnMoveClicked()
        {
            if (_currentBuilding != null)
            {
                BuildingManager.Instance.StartMoving(_currentBuilding);
            }
        }

        private void OnUpgradeClicked()
        {
            if (_currentBuilding != null)
            {
                BuildingManager.Instance.UpgradeBuilding(_currentBuilding);
                RefreshInfo();
            }
        }
    }
}
