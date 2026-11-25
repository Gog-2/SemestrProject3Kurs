using System;
using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.Buildings;
using Game.Core;
using Game.Enemies;
using Game.Units;

namespace Game.UI.WorldHealthBars
{
    /// <summary>
    /// Centralized, pooled manager that renders health bars underneath Enemies, Buildings, and AllyUnits.
    /// Runs a single LateUpdate loop over tracked entities with zero per-frame allocations.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class WorldHealthBarManager : MonoBehaviour
    {
        private const string PrefKeyDisplayMode = "WorldHealthBar_DisplayMode";

        public static WorldHealthBarManager Instance { get; private set; }

        private enum EntityKind
        {
            Enemy,
            Building,
            AllyUnit
        }

        private sealed class TrackedEntry
        {
            public IDamageable Damageable;
            public MonoBehaviour Behaviour;
            public EntityKind Kind;
            public float BottomOffset;
            public float BarWidth;
            public float HideTimer;
            public int LastHP;
            public WorldHealthBarView ActiveView;
            public Action<IDamageable> OnHealthChangedHandler;
            public Action<IDamageable> OnDestroyedHandler;
        }

        [Title("Display Settings")]
        [SerializeField] private HealthBarDisplayMode _displayMode = HealthBarDisplayMode.OnDamageTimer;
        [SerializeField] private float _hideAfterDamageSeconds = 4.0f;
        [SerializeField] private float _fadeOutDuration = 0.45f;

        [Title("Colors")]
        [SerializeField] private Color _enemyColor = new(0.90f, 0.28f, 0.28f, 1f);
        [SerializeField] private Color _buildingColor = new(0.28f, 0.65f, 0.92f, 1f);
        [SerializeField] private Color _allyUnitColor = new(0.28f, 0.82f, 0.44f, 1f);

        private readonly Dictionary<IDamageable, TrackedEntry> _trackedByDamageable = new(128);
        private readonly List<TrackedEntry> _trackedList = new(128);
        private readonly Stack<WorldHealthBarView> _viewPool = new(64);
        private Transform _poolRoot;

        public HealthBarDisplayMode DisplayMode => _displayMode;
        public event Action<HealthBarDisplayMode> DisplayModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _poolRoot = new GameObject("WorldHealthBars_Pool").transform;
            _poolRoot.SetParent(transform, false);

            if (PlayerPrefs.HasKey(PrefKeyDisplayMode))
            {
                int saved = PlayerPrefs.GetInt(PrefKeyDisplayMode, (int)_displayMode);
                if (Enum.IsDefined(typeof(HealthBarDisplayMode), saved))
                {
                    _displayMode = (HealthBarDisplayMode)saved;
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            for (int i = 0; i < _trackedList.Count; i++)
            {
                UnsubscribeEntry(_trackedList[i]);
            }
            _trackedList.Clear();
            _trackedByDamageable.Clear();
        }

        public void SetDisplayMode(HealthBarDisplayMode mode)
        {
            if (_displayMode == mode) return;
            _displayMode = mode;
            PlayerPrefs.SetInt(PrefKeyDisplayMode, (int)_displayMode);
            PlayerPrefs.Save();
            DisplayModeChanged?.Invoke(_displayMode);
        }

        public void CycleDisplayMode()
        {
            int next = ((int)_displayMode + 1) % 4;
            SetDisplayMode((HealthBarDisplayMode)next);
        }

        public static string GetDisplayModeShortLabel(HealthBarDisplayMode mode)
        {
            return mode switch
            {
                HealthBarDisplayMode.OnDamageTimer => "HP: Урон",
                HealthBarDisplayMode.WhenDamaged => "HP: Раненые",
                HealthBarDisplayMode.Always => "HP: Всегда",
                HealthBarDisplayMode.Hidden => "HP: Скрыто",
                _ => "HP"
            };
        }

        private void LateUpdate()
        {
            SyncActiveEntities();
            UpdateTrackedBars();
        }

        private void SyncActiveEntities()
        {
            var enemies = Enemy.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (e != null && !_trackedByDamageable.ContainsKey(e))
                {
                    RegisterEntity(e, e, EntityKind.Enemy, 0.86f, 0.56f);
                }
            }

            var buildings = Building.ActiveBuildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b != null && (b.Data == null || b.Data.IsDestructible) && !_trackedByDamageable.ContainsKey(b))
                {
                    float width = b.Size.x > 1 ? 1.35f : 1.05f;
                    RegisterEntity(b, b, EntityKind.Building, width, 0.68f);
                }
            }

            var units = AllyUnit.ActiveUnits;
            for (int i = 0; i < units.Count; i++)
            {
                AllyUnit u = units[i];
                if (u != null && !_trackedByDamageable.ContainsKey(u))
                {
                    RegisterEntity(u, u, EntityKind.AllyUnit, 0.78f, 0.50f);
                }
            }
        }

        private void RegisterEntity(
            IDamageable damageable,
            MonoBehaviour behaviour,
            EntityKind kind,
            float barWidth,
            float fallbackBottomOffset)
        {
            float bottomOffset = CalculateBottomOffset(behaviour, fallbackBottomOffset);
            var entry = new TrackedEntry
            {
                Damageable = damageable,
                Behaviour = behaviour,
                Kind = kind,
                BarWidth = barWidth,
                BottomOffset = bottomOffset,
                HideTimer = 0f,
                LastHP = damageable.CurrentHP
            };

            entry.OnHealthChangedHandler = _ => HandleHealthChanged(entry);
            entry.OnDestroyedHandler = _ => HandleDestroyed(entry);

            damageable.HealthChanged += entry.OnHealthChangedHandler;
            damageable.Destroyed += entry.OnDestroyedHandler;

            _trackedByDamageable.Add(damageable, entry);
            _trackedList.Add(entry);
        }

        private void HandleHealthChanged(TrackedEntry entry)
        {
            if (entry.Damageable == null || entry.Behaviour == null) return;

            int currentHP = entry.Damageable.CurrentHP;
            int maxHP = entry.Damageable.MaxHP;

            // Show bar on damage or when damaged (ignore initial spawn full-HP notifications)
            if (currentHP < entry.LastHP || currentHP < maxHP)
            {
                entry.HideTimer = _hideAfterDamageSeconds;
            }
            entry.LastHP = currentHP;
        }

        private void HandleDestroyed(TrackedEntry entry)
        {
            entry.HideTimer = 0f;
            ReleaseView(entry);
        }

        private void UpdateTrackedBars()
        {
            float dt = Time.unscaledDeltaTime;
            Building selectedBuilding = BuildingManager.Instance != null ? BuildingManager.Instance.SelectedBuilding : null;

            for (int i = _trackedList.Count - 1; i >= 0; i--)
            {
                TrackedEntry entry = _trackedList[i];
                if (entry.Behaviour == null || !entry.Behaviour.gameObject.activeInHierarchy)
                {
                    ReleaseView(entry);
                    UnsubscribeEntry(entry);
                    _trackedByDamageable.Remove(entry.Damageable);
                    _trackedList.RemoveAt(i);
                    continue;
                }

                if (entry.Damageable.IsDead || entry.Damageable.MaxHP <= 0)
                {
                    entry.HideTimer = 0f;
                    ReleaseView(entry);
                    continue;
                }

                if (entry.HideTimer > 0f)
                {
                    entry.HideTimer = Mathf.Max(0f, entry.HideTimer - dt);
                }

                bool isSelectedBuilding = entry.Kind == EntityKind.Building && ReferenceEquals(entry.Behaviour, selectedBuilding);
                bool shouldShow = ShouldShowBar(entry, isSelectedBuilding);

                if (!shouldShow)
                {
                    ReleaseView(entry);
                    continue;
                }

                WorldHealthBarView view = EnsureView(entry);
                view.transform.position = entry.Behaviour.transform.position + Vector3.down * entry.BottomOffset;

                float ratio = (float)entry.Damageable.CurrentHP / entry.Damageable.MaxHP;
                view.SetFill(ratio);

                float alpha = 1f;
                if (_displayMode == HealthBarDisplayMode.OnDamageTimer && !isSelectedBuilding && entry.HideTimer < _fadeOutDuration)
                {
                    alpha = Mathf.Clamp01(entry.HideTimer / Mathf.Max(0.01f, _fadeOutDuration));
                }
                view.SetAlpha(alpha);

                if (entry.Kind == EntityKind.Building && entry.Behaviour is Building building)
                {
                    int req = building.NextLevelCombatXpRequirement;
                    bool showXp = req > 0 && building.CombatXP > 0;
                    view.SetXpFill(showXp ? (float)building.CombatXP / req : 0f, showXp);
                }
                else
                {
                    view.SetXpFill(0f, false);
                }
            }
        }

        private bool ShouldShowBar(TrackedEntry entry, bool isSelectedBuilding)
        {
            if (isSelectedBuilding && _displayMode != HealthBarDisplayMode.Hidden)
            {
                return true;
            }

            return _displayMode switch
            {
                HealthBarDisplayMode.OnDamageTimer => entry.HideTimer > 0f,
                HealthBarDisplayMode.WhenDamaged => entry.Damageable.CurrentHP < entry.Damageable.MaxHP,
                HealthBarDisplayMode.Always => true,
                HealthBarDisplayMode.Hidden => false,
                _ => false
            };
        }

        private WorldHealthBarView EnsureView(TrackedEntry entry)
        {
            if (entry.ActiveView != null) return entry.ActiveView;

            WorldHealthBarView view = _viewPool.Count > 0 ? _viewPool.Pop() : CreateNewView();
            view.gameObject.SetActive(true);
            view.EnsureInitialized(entry.BarWidth);
            view.SetColor(GetColorForKind(entry.Kind));
            view.SetAlpha(1f);
            entry.ActiveView = view;
            return view;
        }

        private void ReleaseView(TrackedEntry entry)
        {
            if (entry.ActiveView == null) return;
            entry.ActiveView.SetXpFill(0f, false);
            entry.ActiveView.gameObject.SetActive(false);
            _viewPool.Push(entry.ActiveView);
            entry.ActiveView = null;
        }

        private WorldHealthBarView CreateNewView()
        {
            var go = new GameObject("WorldHealthBar");
            go.transform.SetParent(_poolRoot, false);
            var view = go.AddComponent<WorldHealthBarView>();
            view.EnsureInitialized();
            return view;
        }

        private Color GetColorForKind(EntityKind kind)
        {
            return kind switch
            {
                EntityKind.Enemy => _enemyColor,
                EntityKind.Building => _buildingColor,
                EntityKind.AllyUnit => _allyUnitColor,
                _ => _enemyColor
            };
        }

        private static float CalculateBottomOffset(MonoBehaviour behaviour, float fallback)
        {
            var sr = behaviour.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                float halfHeight = sr.bounds.extents.y;
                if (halfHeight > 0.1f && halfHeight < 3f)
                {
                    return halfHeight + 0.14f;
                }
            }
            return fallback;
        }

        private static void UnsubscribeEntry(TrackedEntry entry)
        {
            if (entry.Damageable == null) return;
            entry.Damageable.HealthChanged -= entry.OnHealthChangedHandler;
            entry.Damageable.Destroyed -= entry.OnDestroyedHandler;
        }
    }
}
