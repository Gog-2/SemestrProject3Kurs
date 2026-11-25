using UnityEngine;

namespace Game.UI.WorldHealthBars
{
    /// <summary>
    /// Lightweight SpriteRenderer-based world health bar positioned under an entity.
    /// Avoids per-entity WorldSpace Canvas overhead and coroutine/UniTask allocations.
    /// </summary>
    public class WorldHealthBarView : MonoBehaviour
    {
        private const float DefaultWidth = 0.96f;
        private const float DefaultHeight = 0.11f;
        private const float FramePaddingX = 0.06f;
        private const float FramePaddingY = 0.05f;
        private const float XpBarHeight = 0.045f;
        private const float XpBarOffsetY = -0.095f;

        private static Sprite s_whitePixelSprite;

        [SerializeField] private SpriteRenderer _backgroundRenderer;
        [SerializeField] private SpriteRenderer _fillRenderer;
        [SerializeField] private SpriteRenderer _xpFillRenderer;

        private Color _fillBaseColor = new(0.89f, 0.29f, 0.29f, 1f);
        private Color _bgBaseColor = new(0.06f, 0.08f, 0.12f, 0.88f);
        private Color _xpBaseColor = new(0.96f, 0.78f, 0.24f, 1f);
        private float _barWidth = DefaultWidth;
        private float _currentRatio = 1f;
        private float _currentAlpha = 1f;

        private static Sprite GetWhitePixelSprite()
        {
            if (s_whitePixelSprite != null) return s_whitePixelSprite;

            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "WorldHealthBar_WhitePixel"
            };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();

            s_whitePixelSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            s_whitePixelSprite.name = "WorldHealthBar_WhiteSprite";
            return s_whitePixelSprite;
        }

        public void EnsureInitialized(float width = DefaultWidth, int baseSortingOrder = 60)
        {
            _barWidth = Mathf.Max(0.35f, width);
            Sprite pixel = GetWhitePixelSprite();

            if (_backgroundRenderer == null)
            {
                var bgGo = new GameObject("Background");
                bgGo.transform.SetParent(transform, false);
                _backgroundRenderer = bgGo.AddComponent<SpriteRenderer>();
            }

            _backgroundRenderer.sprite = pixel;
            _backgroundRenderer.sortingOrder = baseSortingOrder;
            _backgroundRenderer.transform.localPosition = Vector3.zero;
            _backgroundRenderer.transform.localScale = new Vector3(_barWidth + FramePaddingX, DefaultHeight + FramePaddingY, 1f);

            if (_fillRenderer == null)
            {
                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(transform, false);
                _fillRenderer = fillGo.AddComponent<SpriteRenderer>();
            }

            _fillRenderer.sprite = pixel;
            _fillRenderer.sortingOrder = baseSortingOrder + 1;

            if (_xpFillRenderer == null)
            {
                var xpGo = new GameObject("XpFill");
                xpGo.transform.SetParent(transform, false);
                _xpFillRenderer = xpGo.AddComponent<SpriteRenderer>();
            }

            _xpFillRenderer.sprite = pixel;
            _xpFillRenderer.sortingOrder = baseSortingOrder + 1;
            _xpFillRenderer.gameObject.SetActive(false);

            ApplyColors();
            SetFill(_currentRatio);
        }

        public void SetColor(Color fillColor)
        {
            _fillBaseColor = fillColor;
            ApplyColors();
        }

        public void SetFill(float ratio)
        {
            _currentRatio = Mathf.Clamp01(ratio);
            if (_fillRenderer == null) return;

            float width = _barWidth * _currentRatio;
            _fillRenderer.transform.localScale = new Vector3(width, DefaultHeight, 1f);
            _fillRenderer.transform.localPosition = new Vector3(-(_barWidth - width) * 0.5f, 0f, 0f);
        }

        public void SetXpFill(float ratio, bool visible)
        {
            if (_xpFillRenderer == null) return;
            _xpFillRenderer.gameObject.SetActive(visible);
            if (!visible) return;

            float clamped = Mathf.Clamp01(ratio);
            float width = _barWidth * clamped;
            _xpFillRenderer.transform.localScale = new Vector3(width, XpBarHeight, 1f);
            _xpFillRenderer.transform.localPosition = new Vector3(-(_barWidth - width) * 0.5f, XpBarOffsetY, 0f);
        }

        public void SetAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (Mathf.Approximately(_currentAlpha, clamped)) return;
            _currentAlpha = clamped;
            ApplyColors();
        }

        private void ApplyColors()
        {
            if (_backgroundRenderer != null)
            {
                Color bg = _bgBaseColor;
                bg.a *= _currentAlpha;
                _backgroundRenderer.color = bg;
            }

            if (_fillRenderer != null)
            {
                Color fill = _fillBaseColor;
                fill.a *= _currentAlpha;
                _fillRenderer.color = fill;
            }

            if (_xpFillRenderer != null)
            {
                Color xp = _xpBaseColor;
                xp.a *= _currentAlpha;
                _xpFillRenderer.color = xp;
            }
        }
    }
}
