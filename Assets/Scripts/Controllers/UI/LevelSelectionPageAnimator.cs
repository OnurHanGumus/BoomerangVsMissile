using System.Collections.Generic;
using DG.Tweening;
using Enums;
using UnityEngine;

namespace Controllers.UI
{
    internal sealed class LevelSelectionPageAnimator
    {
        private const float ButtonDelay = 0.019f;
        private const float RowDelay = 0.031f;
        private const float CascadeRowDelay = 0.033f;

        private readonly RectTransform _viewport;
        private readonly IReadOnlyList<LevelSelectionTileUI> _tiles;

        public LevelSelectionPageAnimator(RectTransform viewport, IReadOnlyList<LevelSelectionTileUI> tiles)
        {
            _viewport = viewport;
            _tiles = tiles;
        }

        public Sequence CreateTransition(int direction, LevelSelectionPageTransition transition)
        {
            Sequence sequence = DOTween.Sequence().SetUpdate(true);
            bool isCascade = transition == LevelSelectionPageTransition.Cascade;
            float rowDelay = isCascade ? CascadeRowDelay : RowDelay;
            float buttonDelay = isCascade ? 0f : ButtonDelay;
            int row = -1;
            int column = 0;
            float rowY = float.PositiveInfinity;
            Rect viewportRect = _viewport.rect;

            for (int i = 0; i < _tiles.Count; i++)
            {
                LevelSelectionTileUI tile = _tiles[i];
                RectTransform gridSlot = tile.GridSlot;
                if (!gridSlot.gameObject.activeSelf)
                {
                    continue;
                }

                Rect rect = gridSlot.rect;
                float centerY = _viewport.InverseTransformPoint(gridSlot.TransformPoint(rect.center)).y;
                float halfHeight = rect.height * 0.5f;
                if (centerY + halfHeight <= viewportRect.yMin || centerY - halfHeight >= viewportRect.yMax)
                {
                    continue;
                }

                if (!Mathf.Approximately(centerY, rowY))
                {
                    rowY = centerY;
                    row++;
                    column = 0;
                }

                float delay = row * rowDelay + column * buttonDelay;
                InsertTileTransition(sequence, tile, transition, direction, delay);
                column++;
            }

            return sequence;
        }

        private static void InsertTileTransition(Sequence sequence, LevelSelectionTileUI tile,
            LevelSelectionPageTransition transition, int direction, float delay)
        {
            switch (transition)
            {
                case LevelSelectionPageTransition.Fade:
                    sequence.Insert(delay, tile.CreatePageFade(0.12f, 0.24f, Ease.OutQuad));
                    break;
                case LevelSelectionPageTransition.Pop:
                    InsertPop(sequence, tile, delay);
                    break;
                case LevelSelectionPageTransition.Cascade:
                    sequence.Insert(delay, tile.CreatePageFade(0.18f, 0.16f, Ease.OutCubic));
                    break;
                default:
                    InsertGlide(sequence, tile, direction, delay);
                    break;
            }
        }

        private static void InsertGlide(Sequence sequence, LevelSelectionTileUI tile, int direction, float delay)
        {
            RectTransform buttonRect = tile.RectTransform;
            float restX = buttonRect.anchoredPosition.x;
            buttonRect.anchoredPosition += Vector2.right * (32f * direction);

            sequence.Insert(delay, buttonRect.DOAnchorPosX(restX, 0.17f).SetEase(Ease.OutCubic))
                .Insert(delay, tile.CreatePageFade(0.55f, 0.17f, Ease.OutQuad));
        }

        private static void InsertPop(Sequence sequence, LevelSelectionTileUI tile, float delay)
        {
            const float growDuration = 0.16f;
            RectTransform gridSlot = tile.GridSlot;
            Vector3 restScale = gridSlot.localScale;
            gridSlot.localScale = restScale * 0.90f;

            // The button's own scale remains available for its press and release feedback.
            sequence.Insert(delay, gridSlot.DOScale(restScale * 1.045f, growDuration).SetEase(Ease.OutCubic))
                .Insert(delay + growDuration, gridSlot.DOScale(restScale, 0.11f).SetEase(Ease.InOutSine))
                .Insert(delay, tile.CreatePageFade(0.62f, 0.19f, Ease.OutQuad));
        }
    }
}
