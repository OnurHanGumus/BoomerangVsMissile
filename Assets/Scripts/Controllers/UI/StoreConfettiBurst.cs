using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class StoreConfettiBurst
    {
        private static readonly Color32[] Colors =
        {
            new Color32(255, 202, 76, 255),
            new Color32(99, 232, 231, 255),
            new Color32(255, 246, 197, 255)
        };

        private readonly Image[] _pieces = new Image[18];
        private readonly RectTransform _origin;
        private readonly GameObject _layer;

        public StoreConfettiBurst(RectTransform origin)
        {
            _origin = origin;
            _layer = new GameObject("Unlock Confetti", typeof(RectTransform));
            _layer.SetActive(false);
            _layer.layer = origin.gameObject.layer;
            _layer.transform.SetParent(origin, false);
            for (int i = 0; i < _pieces.Length; i++)
            {
                var piece = new GameObject("Confetti", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                piece.gameObject.layer = _layer.layer;
                piece.rectTransform.SetParent(_layer.transform, false);
                piece.rectTransform.sizeDelta = new Vector2(5f + i % 3, 12f + i % 4);
                piece.raycastTarget = false;
                _pieces[i] = piece;
            }
        }

        public void AddTo(Sequence sequence, float startTime)
        {
            float radius = Mathf.Min(_origin.rect.width, _origin.rect.height) * 0.52f;
            sequence.InsertCallback(startTime, () => _layer.SetActive(true));
            for (int i = 0; i < _pieces.Length; i++)
            {
                Image piece = _pieces[i];
                RectTransform rect = piece.rectTransform;
                float angle = i * (360f / _pieces.Length);
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                Vector2 end = direction * radius * (0.88f + 0.12f * (i % 3));
                float duration = 0.48f + 0.06f * (i % 4);
                rect.anchoredPosition = end * 0.28f;
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                piece.color = Colors[i % Colors.Length];
                sequence.Insert(startTime, rect.DOJumpAnchorPos(end, radius * 0.34f, 1, duration))
                    .Insert(startTime, rect.DOLocalRotate(new Vector3(0f, 0f, angle + 145f), duration))
                    .Insert(startTime + duration - 0.2f, piece.DOFade(0f, 0.2f));
            }
            sequence.OnComplete(Hide);
        }

        public void Hide() => _layer.SetActive(false);
    }
}
