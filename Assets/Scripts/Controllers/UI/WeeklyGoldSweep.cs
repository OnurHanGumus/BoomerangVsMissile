using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class WeeklyGoldSweep
    {
        private readonly RectTransform _surface;
        private readonly Image _shine;

        public WeeklyGoldSweep(RectTransform surface)
        {
            _surface = surface;
            var mask = new GameObject("Gold Sweep Mask", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            mask.SetParent(surface, false);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.offsetMin = Vector2.zero;
            mask.offsetMax = Vector2.zero;

            _shine = new GameObject("Gold Sweep", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _shine.raycastTarget = false;
            RectTransform stripe = _shine.rectTransform;
            stripe.SetParent(mask, false);
            stripe.anchorMin = new Vector2(0f, 0.5f);
            stripe.anchorMax = stripe.anchorMin;
            stripe.localRotation = Quaternion.Euler(0f, 0f, -20f);
            Hide();
        }

        public void AddTo(Sequence sequence)
        {
            RectTransform stripe = _shine.rectTransform;
            stripe.sizeDelta = new Vector2(72f, Mathf.Max(96f, _surface.rect.height * 1.6f));
            stripe.anchoredPosition = new Vector2(-90f, 0f);
            _shine.color = new Color(1f, 0.82f, 0.36f, 0f);
            _shine.gameObject.SetActive(true);

            sequence.Insert(0f, stripe.DOAnchorPosX(_surface.rect.width + 90f, 0.37f).SetEase(Ease.InOutSine))
                .Insert(0.02f, _shine.DOFade(0.34f, 0.08f).SetEase(Ease.OutQuad))
                .Insert(0.22f, _shine.DOFade(0f, 0.15f).SetEase(Ease.InQuad));
        }

        public void Hide() => _shine.gameObject.SetActive(false);
    }
}
