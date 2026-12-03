using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Alchemy.Inspector;
using Game.Weapons;
using Game.Core;
using Game.UI.Views;

namespace Game.UI
{
    public class WeaponAimUI : MonoBehaviour, IPointerClickHandler
    {
        [Title("References")]
        [SerializeField] private CastleWeapon _weapon;
        [SerializeField] private Camera _mainCamera;

        [Title("Aim Visuals")]
        [SerializeField] private LineRenderer _aimLine;
        [SerializeField] private Transform _aimReticle;
        [SerializeField] private LineRenderer _reticleLine;
        [SerializeField] private LineRenderer _rangeLine;
        [SerializeField] private Color _aimColor = new(1f, 0.85f, 0.2f, 0.9f);

        [Title("Cooldown Display (MVC View)")]
        [SerializeField] private TMP_Text _cooldownText;
        [SerializeField] private WeaponFireButtonView _fireButtonView;

        private bool _inputRegistered;
        private bool _visualsVisible;
        private Material _aimMaterial;
        private float _lastBuiltRange = -1f;
        private float _lastBuiltReticleRadius = -1f;

        private void Awake()
        {
            _cooldownText.raycastTarget = false;
            _cooldownText.gameObject.SetActive(false);

            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader != null)
            {
                _aimMaterial = new Material(shader) { color = _aimColor };
                _aimLine.material = _aimMaterial;
                _reticleLine.material = _aimMaterial;
                _rangeLine.material = _aimMaterial;
            }

            _aimLine.sortingLayerName = "Effects";
            _aimLine.sortingOrder = 100;
            _reticleLine.sortingLayerName = "Effects";
            _reticleLine.sortingOrder = 101;
            _rangeLine.sortingLayerName = "Effects";
            _rangeLine.sortingOrder = 99;
        }

        private void Start()
        {
            _weapon.CooldownChanged -= OnCooldownChanged;
            _weapon.CooldownChanged += OnCooldownChanged;
            _weapon.AimingToggled -= SetAimVisuals;
            _weapon.AimingToggled += SetAimVisuals;

            SetAimVisuals(false);
            RegisterInput();
            UpdateCooldownText();
        }

        public void BindWeapon(CastleWeapon weapon)
        {
            if (_weapon == weapon && _weapon != null)
            {
                UpdateCooldownText();
                return;
            }

            if (_weapon != null)
            {
                _weapon.CooldownChanged -= OnCooldownChanged;
                _weapon.AimingToggled -= SetAimVisuals;
            }

            _weapon = weapon;

            _weapon.CooldownChanged -= OnCooldownChanged;
            _weapon.CooldownChanged += OnCooldownChanged;
            _weapon.AimingToggled -= SetAimVisuals;
            _weapon.AimingToggled += SetAimVisuals;

            _cooldownText.raycastTarget = false;
            _cooldownText.gameObject.SetActive(false);

            SetAimVisuals(_weapon.IsAiming);
            UpdateCooldownText();
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += OnGameStateChanged;
            }

            if (_weapon != null)
            {
                _weapon.CooldownChanged -= OnCooldownChanged;
                _weapon.CooldownChanged += OnCooldownChanged;
                _weapon.AimingToggled -= SetAimVisuals;
                _weapon.AimingToggled += SetAimVisuals;
            }

            RegisterInput();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= OnGameStateChanged;
            }

            if (_weapon != null)
            {
                _weapon.CooldownChanged -= OnCooldownChanged;
                _weapon.AimingToggled -= SetAimVisuals;
            }

            UnregisterInput();
            SetAimVisuals(false);
        }

        private void OnDestroy()
        {
            UnregisterInput();

            if (_aimMaterial != null)
            {
                Destroy(_aimMaterial);
            }
        }

        private void RegisterInput()
        {
            if (_inputRegistered) return;
            if (InputManager.Instance == null) return;

            InputManager.Instance.ToggleAimPressed += OnToggleAimPressed;
            InputManager.Instance.CancelPressed += OnCancelPressed;
            InputManager.Instance.SecondaryClicked += OnCancelPressed;
            InputManager.Instance.PrimaryClicked += OnPrimaryClicked;
            _inputRegistered = true;
        }

        private void UnregisterInput()
        {
            if (!_inputRegistered) return;

            if (InputManager.Instance == null)
            {
                _inputRegistered = false;
                return;
            }

            InputManager.Instance.ToggleAimPressed -= OnToggleAimPressed;
            InputManager.Instance.CancelPressed -= OnCancelPressed;
            InputManager.Instance.SecondaryClicked -= OnCancelPressed;
            InputManager.Instance.PrimaryClicked -= OnPrimaryClicked;
            _inputRegistered = false;
        }

        private void Update()
        {
            if (_weapon == null) return;

            bool aiming = _weapon.IsAiming &&
                          (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing);

            if (aiming)
            {
                if (!_visualsVisible)
                {
                    SetAimVisuals(true);
                }

                UpdateAimVisuals();
            }
            else if (_visualsVisible)
            {
                SetAimVisuals(false);
            }
        }

        private void OnToggleAimPressed()
        {
#if UNITY_EDITOR
            Debug.Log("[WeaponAimUI] ToggleAim pressed.", this);
#endif
            ToggleAiming();
        }

        public void ToggleAiming()
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.CurrentState != GameState.Playing) return;
            if (_weapon == null) return;

            _weapon.ToggleAiming();
            if (_weapon.IsAiming)
            {
                Game.Buildings.BuildingManager.Instance?.CancelAction();
                Game.Spells.SpellScrollManager.Instance?.CancelSelection();
            }
        }

        private void OnCancelPressed()
        {
            if (_weapon != null && _weapon.IsAiming)
            {
                _weapon.CancelAiming();
            }
        }

        private void OnPrimaryClicked(Vector2 screenPos)
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.CurrentState != GameState.Playing) return;
            if (_weapon == null || !_weapon.IsAiming) return;
            if (InputManager.Instance == null) return;
            if (InputManager.Instance.IsPointerOverUI(screenPos)) return;

            Vector3 mouseWorldPos = GetPointerWorldPosition();
            _weapon.TryFire(mouseWorldPos);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            ToggleAiming();
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Playing)
            {
                if (_weapon != null && _weapon.IsAiming)
                {
                    _weapon.CancelAiming();
                }

                SetAimVisuals(false);
            }
        }

        private Vector3 GetPointerWorldPosition()
        {
            if (InputManager.Instance == null) return Vector3.zero;

            return InputManager.Instance.GetPointerWorldPosition(_mainCamera);
        }

        private void OnCooldownChanged(float current, float max)
        {
            _fireButtonView.SetCooldownProgress(current, max);
            UpdateCooldownText();
        }

        private void UpdateCooldownText()
        {
            if (_weapon == null) return;

            _fireButtonView.SetAiming(_weapon.IsAiming);
            _fireButtonView.SetCooldownProgress(_weapon.CooldownTimer, _weapon.MaxCooldown);
        }

        private void SetAimVisuals(bool active)
        {
            _visualsVisible = active;

            _aimLine.enabled = active;
            _aimReticle.gameObject.SetActive(active);
            _rangeLine.enabled = active && _weapon != null && _weapon.MaxRange > 0.01f;

            if (active)
            {
                UpdateAimVisuals();
            }

            UpdateCooldownText();
        }

        private void UpdateAimVisuals()
        {
            if (InputManager.Instance == null || _weapon == null) return;

            Vector3 target = GetPointerWorldPosition();
            target.z = 0f;

            _weapon.RotateTowardsWorldPoint(target);

            bool inRange = _weapon.IsTargetInRange(target);
            Color currentColor = inRange ? _aimColor : new Color(1f, 0.25f, 0.25f, 0.9f);

            float targetReticleRadius = Mathf.Max(0.25f, _weapon.AoERadius);
            if (!Mathf.Approximately(_lastBuiltReticleRadius, targetReticleRadius))
            {
                BuildCirclePoints(_reticleLine, targetReticleRadius);
                _lastBuiltReticleRadius = targetReticleRadius;
            }

            _aimReticle.position = target;
            _reticleLine.startColor = currentColor;
            _reticleLine.endColor = currentColor;

            Vector3 origin = _weapon.AimOrigin;
            origin.z = 0f;

            _aimLine.positionCount = 2;
            _aimLine.SetPosition(0, origin);
            _aimLine.SetPosition(1, target);
            _aimLine.startColor = currentColor;
            _aimLine.endColor = currentColor;

            float maxRange = _weapon.MaxRange;
            if (maxRange > 0.01f)
            {
                _rangeLine.enabled = true;
                _rangeLine.transform.position = origin;
                if (!Mathf.Approximately(_lastBuiltRange, maxRange))
                {
                    BuildCirclePoints(_rangeLine, maxRange);
                    _lastBuiltRange = maxRange;
                }
            }
            else
            {
                _rangeLine.enabled = false;
            }
        }

        private static void BuildCirclePoints(LineRenderer line, float radius)
        {
            int segments = line.positionCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0f));
            }
        }
    }
}
