using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Alchemy.Inspector;
using Game.UI.Tutorial;
using Game.UI.Views;

namespace Game.Spells
{
    /// <summary>
    /// MVC Controller for the spell scroll bar: binds to SpellScrollManager and updates SpellSlotView instances.
    /// </summary>
    public class SpellPanelUI : MonoBehaviour
    {
        [Title("References")]
        [SerializeField] private SpellScrollManager _scrollManager;
        [SerializeField] private Transform _slotsContainer;
        [SerializeField] private TMP_FontAsset _fontOverride;
        [SerializeField] private Sprite _slotFrameSprite;

        private readonly List<SpellSlotView> _slotViews = new(SpellScrollManager.MaxScrollSlots);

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

            EnsureSlotsCreated();
            Refresh();
        }

        private void EnsureSlotsCreated()
        {
            if (_slotsContainer == null) _slotsContainer = transform;

            var panelTarget = gameObject.GetComponent<TutorialTarget>() ?? gameObject.AddComponent<TutorialTarget>();
            panelTarget.SetTargetId(TutorialTargetId.BottomBar_SpellPanel);

            if (_slotViews.Count >= SpellScrollManager.MaxScrollSlots) return;

            for (int i = _slotViews.Count; i < SpellScrollManager.MaxScrollSlots; i++)
            {
                Transform existing = _slotsContainer.Find($"ScrollSlot_{i}");
                GameObject go = existing != null
                    ? existing.gameObject
                    : new GameObject($"ScrollSlot_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));

                if (existing == null)
                {
                    go.transform.SetParent(_slotsContainer, false);
                }

                var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                le.flexibleHeight = 1f;
                le.minWidth = 72f;
                le.minHeight = 72f;

                var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
                var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();

                Transform iconTf = go.transform.Find("Icon");
                GameObject iconGo = iconTf != null
                    ? iconTf.gameObject
                    : new GameObject("Icon", typeof(RectTransform), typeof(Image));
                if (iconTf == null) iconGo.transform.SetParent(go.transform, false);

                var iconImg = iconGo.GetComponent<Image>() ?? iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                var iconRt = iconImg.rectTransform;
                iconRt.anchorMin = new Vector2(0.5f, 0.58f);
                iconRt.anchorMax = new Vector2(0.5f, 0.58f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = Vector2.zero;
                iconRt.sizeDelta = new Vector2(56f, 56f);

                Transform labelTf = go.transform.Find("Label");
                GameObject labelGo = labelTf != null
                    ? labelTf.gameObject
                    : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                if (labelTf == null) labelGo.transform.SetParent(go.transform, false);

                var tmp = labelGo.GetComponent<TextMeshProUGUI>() ?? labelGo.AddComponent<TextMeshProUGUI>();
                if (_fontOverride != null) tmp.font = _fontOverride;
                tmp.fontSize = 13f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                tmp.enableWordWrapping = true;

                var rt = tmp.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(4f, 4f);
                rt.offsetMax = new Vector2(-4f, -4f);

                var slotView = go.GetComponent<SpellSlotView>() ?? go.AddComponent<SpellSlotView>();
                slotView.Initialize(i, btn, img, iconImg, tmp, _slotFrameSprite, OnSlotClicked);
                _slotViews.Add(slotView);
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
            EnsureSlotsCreated();

            var scrolls = _scrollManager != null ? _scrollManager.Scrolls : null;
            int selected = _scrollManager != null ? _scrollManager.SelectedIndex : -1;

            for (int i = 0; i < _slotViews.Count; i++)
            {
                SpellScrollInstance scroll = (scrolls != null && i < scrolls.Count) ? scrolls[i] : default;
                _slotViews[i].Render(scroll, selected == i, _slotFrameSprite);
            }
        }
    }
}
