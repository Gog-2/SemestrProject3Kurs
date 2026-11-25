using UnityEngine;
using Alchemy.Inspector;
using Game.Core;

namespace Game.Buildings
{
    public class BuildingGhostView : MonoBehaviour
    {
        [Title("Visuals")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _validColor = new(0.2f, 0.9f, 0.2f, 0.65f);
        [SerializeField] private Color _invalidColor = new(0.9f, 0.2f, 0.2f, 0.65f);

        private BuildingData _currentData;
        private GridMap _gridMap;

        private void Awake()
        {
            Debug.Assert(_spriteRenderer != null, "[BuildingGhostView] _spriteRenderer is not assigned!", this);
            _spriteRenderer.sortingLayerName = "Ghost";
            _spriteRenderer.sortingOrder = 25;

            gameObject.SetActive(false);
        }

        public void Show(BuildingData data, GridMap map)
        {
            _currentData = data;
            _gridMap = map;

            if (data == null)
            {
                Hide();
                return;
            }

            if (data.Icon != null)
            {
                _spriteRenderer.sprite = data.Icon;
            }
            else if (data.Prefab != null)
            {
                var prefabSr = data.Prefab.GetComponentInChildren<SpriteRenderer>();
                if (prefabSr != null) _spriteRenderer.sprite = prefabSr.sprite;
            }

            _spriteRenderer.color = _validColor;
            _spriteRenderer.drawMode = SpriteDrawMode.Tiled;
            _spriteRenderer.size = new Vector2(data.Size.x, data.Size.y);
            transform.localScale = Vector3.one;

            gameObject.SetActive(true);
        }

        public void UpdatePosition(Vector2Int cell, bool isValid)
        {
            if (_gridMap == null || _currentData == null) return;

            Vector2Int size = _currentData.Size;
            Vector3 worldPos = _gridMap.CellToWorld(cell.x, cell.y) +
                               new Vector3((size.x - 1) * 0.5f, (size.y - 1) * 0.5f, 0f);

            transform.position = worldPos;

            _spriteRenderer.color = isValid ? _validColor : _invalidColor;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            _currentData = null;
        }
    }
}
