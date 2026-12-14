using System;
using System.Collections.Generic;
using Data.ValueObject;
using Managers;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class BoomerangStoreGrid : IDisposable
    {
        private const int OverscanRows = 1;

        private readonly List<BoomerangGridTileUI> _tiles = new List<BoomerangGridTileUI>();
        private readonly RectTransform _content;
        private readonly RectTransform _viewport;
        private readonly ScrollRect _scroll;
        private readonly GameObject _tilePrefab;
        private readonly Action<int> _onTileClicked;
        private readonly int _columns;
        private readonly Vector2 _cellSize;
        private readonly Vector2 _spacing;
        private readonly RectOffset _padding;

        private BoomerangStoreManager _store;
        private int _playerLevel;
        private int _inspectedId;
        private int _equippedId;
        private float _viewportHeight = -1f;
        private float _contentWidth;
        private int _itemCount = -1;
        private int _rowCount;
        private int _pooledRows;
        private int _slotCount;
        private int _firstIndex = -1;
        private bool _hasOpened;

        public BoomerangStoreGrid(RectTransform content, GameObject tilePrefab, Action<int> onTileClicked)
        {
            _content = content;
            _tilePrefab = tilePrefab;
            _onTileClicked = onTileClicked;
            _scroll = content.GetComponentInParent<ScrollRect>();
            // The ScrollArea itself is the masked viewport in MainScene.
            _viewport = (RectTransform)_scroll.transform;

            var layout = content.GetComponent<GridLayoutGroup>();
            _columns = layout.constraintCount;
            _cellSize = layout.cellSize;
            _spacing = layout.spacing;
            _padding = layout.padding;
            layout.enabled = false;
            content.GetComponent<ContentSizeFitter>().enabled = false;

            _scroll.gameObject.SetActive(false);
            _scroll.onValueChanged.AddListener(OnScroll);
        }

        public void Open(BoomerangStoreManager store, int playerLevel, int equippedId)
        {
            _store = store;
            _playerLevel = playerLevel;
            _equippedId = equippedId;
            _inspectedId = equippedId;
            _hasOpened = true;

            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i].IsBound)
                {
                    _tiles[i].RefreshLocalization();
                }
            }

            _scroll.gameObject.SetActive(true);
            UpdateVisibleTiles(true);

            int animatedCount = Mathf.Min(Mathf.Min(_slotCount, _itemCount - _firstIndex), 12);
            for (int offset = 0; offset < animatedCount; offset++)
            {
                _tiles[(_firstIndex + offset) % _slotCount].PlayEntrance(offset);
            }
        }

        public void RefreshLocalization()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                BoomerangGridTileUI tile = _tiles[i];
                if (!tile.IsBound)
                {
                    continue;
                }

                tile.RefreshLocalization();
                if (_hasOpened && tile.gameObject.activeSelf)
                {
                    RefreshTile(tile);
                }
            }
        }

        public void Close()
        {
            _scroll.StopMovement();
            _scroll.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            _scroll.onValueChanged.RemoveListener(OnScroll);
        }

        public void Select(int id)
        {
            int previousId = _inspectedId;
            _inspectedId = id;
            if (previousId == id)
            {
                return;
            }

            foreach (var tile in _tiles)
            {
                if (tile.gameObject.activeSelf && (tile.BoomerangId == previousId || tile.BoomerangId == id))
                {
                    tile.SetSelected(tile.BoomerangId == id, animate: true);
                }
            }
        }

        public void SetEquipped(int id)
        {
            int previousId = _equippedId;
            _equippedId = id;

            foreach (var tile in _tiles)
            {
                if (tile.gameObject.activeSelf && (tile.BoomerangId == previousId || tile.BoomerangId == id))
                {
                    RefreshTile(tile, animateChanges: true);
                }
            }
        }

        public void RefreshAvailability(int playerLevel)
        {
            _playerLevel = playerLevel;
            UpdateVisibleTiles(true);
        }

        public void RefreshItem(int id)
        {
            foreach (var tile in _tiles)
            {
                if (tile.gameObject.activeSelf && tile.BoomerangId == id)
                {
                    RefreshTile(tile, animateChanges: true);
                    return;
                }
            }
        }

        private void OnScroll(Vector2 position)
        {
            UpdateVisibleTiles(false);
        }

        private void UpdateVisibleTiles(bool refreshState)
        {
            var items = _store.Config.Boomerangs;
            float viewportHeight = _viewport.rect.height;
            float contentWidth = _content.rect.width;
            bool layoutChanged = viewportHeight != _viewportHeight || contentWidth != _contentWidth ||
                                 items.Count != _itemCount;
            if (layoutChanged)
            {
                UpdateLayout(items.Count, viewportHeight, contentWidth);
            }

            float rowHeight = _cellSize.y + _spacing.y;
            float maxOffset = Mathf.Max(0f, _content.rect.height - viewportHeight);
            float scrollOffset = Mathf.Clamp(_content.anchoredPosition.y, 0f, maxOffset);
            int firstVisibleRow = Mathf.FloorToInt((scrollOffset - _padding.top - _cellSize.y) / rowHeight) + 1;
            int firstRow = Mathf.Clamp(firstVisibleRow - OverscanRows, 0, _rowCount - _pooledRows);
            int firstIndex = firstRow * _columns;
            if (!layoutChanged && !refreshState && firstIndex == _firstIndex)
            {
                return;
            }

            _firstIndex = firstIndex;
            for (int offset = 0; offset < _slotCount; offset++)
            {
                int index = firstIndex + offset;
                // An item that stays in the window keeps the same view when a row scrolls out.
                var tile = _tiles[index % _slotCount];
                if (index >= _itemCount)
                {
                    tile.gameObject.SetActive(false);
                    continue;
                }

                BoomerangItemData data = items[index].Data;
                bool bindingChanged = tile.BoundItem != data;
                if (bindingChanged)
                {
                    tile.Bind(data);
                }
                else if (refreshState)
                {
                    tile.RefreshLocalization();
                }
                if (bindingChanged || layoutChanged)
                {
                    PositionTile(tile, index);
                }
                if (bindingChanged || refreshState || !tile.gameObject.activeSelf)
                {
                    RefreshTile(tile);
                    tile.gameObject.SetActive(true);
                }
            }
        }

        private void UpdateLayout(int itemCount, float viewportHeight, float contentWidth)
        {
            _itemCount = itemCount;
            _viewportHeight = viewportHeight;
            _contentWidth = contentWidth;
            _rowCount = (itemCount + _columns - 1) / _columns;
            float contentHeight = _padding.vertical + _rowCount * _cellSize.y +
                                  Mathf.Max(0, _rowCount - 1) * _spacing.y;
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);

            float rowHeight = _cellSize.y + _spacing.y;
            int visibleRows = Mathf.CeilToInt((viewportHeight + _cellSize.y) / rowHeight);
            _pooledRows = Mathf.Min(_rowCount, visibleRows + 2 * OverscanRows);
            _slotCount = Mathf.Min(itemCount, _pooledRows * _columns);
            while (_tiles.Count < _slotCount)
            {
                var tile = UnityEngine.Object.Instantiate(_tilePrefab, _content).GetComponent<BoomerangGridTileUI>();
                tile.SetClickHandler(_onTileClicked);
                _tiles.Add(tile);
            }

            for (int i = _slotCount; i < _tiles.Count; i++)
            {
                _tiles[i].gameObject.SetActive(false);
            }
        }

        private void PositionTile(BoomerangGridTileUI tile, int index)
        {
            var rect = (RectTransform)tile.transform;
            int columns = Mathf.Min(_columns, _itemCount);
            float gridWidth = columns * _cellSize.x + (columns - 1) * _spacing.x;
            float left = _padding.left + (_contentWidth - _padding.horizontal - gridWidth) * 0.5f;
            float x = left + index % _columns * (_cellSize.x + _spacing.x) + _cellSize.x * rect.pivot.x;
            float y = _padding.top + index / _columns * (_cellSize.y + _spacing.y) + _cellSize.y * (1f - rect.pivot.y);
            rect.anchorMin = Vector2.up;
            rect.anchorMax = Vector2.up;
            rect.sizeDelta = _cellSize;
            rect.anchoredPosition = new Vector2(x, -y);
        }

        private void RefreshTile(BoomerangGridTileUI tile, bool animateChanges = false)
        {
            var availability = _store.GetAvailability(tile.BoundItem, _playerLevel);
            int id = tile.BoomerangId;
            tile.SetSelected(id == _inspectedId);
            tile.UpdateAvailability(id == _equippedId, availability.IsOwned,
                !availability.IsUnlocked, availability.UnlockLevel, animateChanges);
        }
    }
}
