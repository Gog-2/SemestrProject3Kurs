using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;
using Game.UI.Views;

namespace Game.Spells
{
    public class SpellPanelUI : MonoBehaviour
    {
        [Title("References")]
        [SerializeField] private SpellScrollManager _scrollManager;
        [SerializeField] private SpellSlotView[] _slotViews = new SpellSlotView[SpellScrollManager.MaxScrollSlots];
        [SerializeField] private Sprite _slotFrameSprite;

        private bool _slotsBound;

        private void Awake()
        {
            BindSlotClicks();
        }

        private void Start()
        {
            Bind(_scrollManager != null ? _scrollManager : SpellScrollManager.Instance);
        }

        private void OnEnable()
        {
            Bind(_scrollManager != null ? _scrollManager : SpellScrollManager.Instance);
        }

        private void OnDisable()
        {
            if (_scrollManager != null)
            {
                _scrollManager.ScrollsChanged -= Refresh;
                _scrollManager.SelectionChanged -= OnSelectionChanged;
            }
        }

        public void Bind(SpellScrollManager manager)
        {
            if (_scrollManager != null)
            {
                _scrollManager.ScrollsChanged -= Refresh;
                _scrollManager.SelectionChanged -= OnSelectionChanged;
            }

            _scrollManager = manager;

            if (_scrollManager != null)
            {
                _scrollManager.ScrollsChanged += Refresh;
                _scrollManager.SelectionChanged += OnSelectionChanged;
            }

            BindSlotClicks();
            Refresh();
        }

        private void BindSlotClicks()
        {
            if (_slotsBound) return;
            _slotsBound = true;

            for (int i = 0; i < _slotViews.Length; i++)
            {
                _slotViews[i].BindClick(i, OnSlotClicked);
            }
        }

        private void OnSlotClicked(int idx)
        {
            _scrollManager?.SelectScroll(idx);
        }

        private void OnSelectionChanged(int _)
        {
            Refresh();
        }

        public void Refresh()
        {
            var scrolls = _scrollManager != null ? _scrollManager.Scrolls : null;
            int selected = _scrollManager != null ? _scrollManager.SelectedIndex : -1;

            for (int i = 0; i < _slotViews.Length; i++)
            {
                SpellScrollInstance scroll = (scrolls != null && i < scrolls.Count) ? scrolls[i] : default;
                _slotViews[i].Render(scroll, selected == i, _slotFrameSprite);
            }
        }
    }
}
