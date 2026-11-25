using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.Tutorial
{
    /// <summary>
    /// Marks a UI RectTransform so a future TutorialManager can locate and spotlight it
    /// in O(1) without reparenting or fragile hierarchy path lookups.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class TutorialTarget : MonoBehaviour
    {
        private static readonly Dictionary<TutorialTargetId, RectTransform> s_targets = new(32);

        [SerializeField] private TutorialTargetId _targetId = TutorialTargetId.None;

        private RectTransform _rectTransform;

        public TutorialTargetId TargetId => _targetId;

        public static bool TryGet(TutorialTargetId id, out RectTransform rect)
        {
            if (id != TutorialTargetId.None && s_targets.TryGetValue(id, out rect) && rect != null)
            {
                return true;
            }

            rect = null;
            return false;
        }

        public void SetTargetId(TutorialTargetId id)
        {
            if (_targetId == id) return;
            Unregister();
            _targetId = id;
            Register();
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            Unregister();
        }

        private void Register()
        {
            if (!isActiveAndEnabled || _targetId == TutorialTargetId.None) return;
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_rectTransform != null)
            {
                s_targets[_targetId] = _rectTransform;
            }
        }

        private void Unregister()
        {
            if (_targetId == TutorialTargetId.None) return;
            if (s_targets.TryGetValue(_targetId, out RectTransform existing) && existing == _rectTransform)
            {
                s_targets.Remove(_targetId);
            }
        }
    }
}
