using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class BoomerangStorePreview
    {
        private const float EntranceDuration = 0.24f;

        private readonly Image _icon;
        private readonly Image _outgoingIcon;
        private readonly Vector2 _restPosition;
        private readonly Quaternion _restRotation;
        private readonly Vector3 _restScale;
        private readonly Color _restColor;
        private readonly StoreConfettiBurst _confetti;
        private Sequence _transition;

        public BoomerangStorePreview(Image icon)
        {
            _icon = icon;
            RectTransform rect = icon.rectTransform;
            _restPosition = rect.anchoredPosition;
            _restRotation = rect.localRotation;
            _restScale = rect.localScale;
            _restColor = icon.color;

            _outgoingIcon = Object.Instantiate(icon, rect.parent);
            _outgoingIcon.name = "Outgoing Boomerang Preview";
            _outgoingIcon.rectTransform.SetSiblingIndex(rect.GetSiblingIndex());
            _outgoingIcon.raycastTarget = false;
            _outgoingIcon.gameObject.SetActive(false);
            _confetti = new StoreConfettiBurst(rect);
        }

        public void Show(Sprite sprite, bool animate)
        {
            if (!animate)
            {
                Stop();
                _icon.sprite = sprite;
                _icon.preserveAspect = true;
                return;
            }

            _transition.Kill();
            _confetti.Hide();
            RectTransform rect = _icon.rectTransform;
            rect.localScale = _restScale;
            if (!_outgoingIcon.gameObject.activeSelf || _icon.color.a >= _outgoingIcon.color.a)
            {
                _outgoingIcon.sprite = _icon.sprite;
                _outgoingIcon.preserveAspect = _icon.preserveAspect;
                _outgoingIcon.color = _icon.color;
                _outgoingIcon.rectTransform.anchoredPosition = rect.anchoredPosition;
                _outgoingIcon.rectTransform.localRotation = rect.localRotation;
            }

            _outgoingIcon.gameObject.SetActive(true);
            _icon.sprite = sprite;
            _icon.preserveAspect = true;
            _icon.color = new Color(_restColor.r, _restColor.g, _restColor.b, 0f);
            Vector2 start = _restPosition + new Vector2(-32f, -16f);
            Vector2 bend = _restPosition + new Vector2(-18f, 30f);
            Quaternion startRotation = _restRotation * Quaternion.Euler(0f, 0f, -15f);
            rect.anchoredPosition = start;
            rect.localRotation = startRotation;

            _transition = DOTween.Sequence().SetUpdate(true)
                .Append(DOVirtual.Float(0f, 1f, EntranceDuration, progress =>
                {
                    Vector2 from = Vector2.LerpUnclamped(start, bend, progress);
                    Vector2 to = Vector2.LerpUnclamped(bend, _restPosition, progress);
                    rect.anchoredPosition = Vector2.LerpUnclamped(from, to, progress);
                    rect.localRotation = Quaternion.Slerp(startRotation, _restRotation, progress);
                }).SetEase(Ease.OutCubic))
                .Join(_icon.DOFade(_restColor.a, 0.14f).SetEase(Ease.OutQuad))
                .Join(_outgoingIcon.DOFade(0f, 0.10f).SetEase(Ease.OutQuad))
                .InsertCallback(0.10f, HideOutgoing)
                .OnKill(() => _transition = null);
        }

        public void Celebrate(TweenCallback onReveal)
        {
            Stop();
            RectTransform rect = _icon.rectTransform;
            Vector3 restAngles = _restRotation.eulerAngles;
            _transition = DOTween.Sequence().SetUpdate(true)
                .Append(rect.DOScale(_restScale * 0.86f, 0.14f).SetEase(Ease.InQuad))
                .Join(rect.DOLocalRotate(restAngles + Vector3.forward * -16f, 0.14f))
                .AppendCallback(onReveal)
                .Append(rect.DOScale(_restScale * 1.16f, 0.22f).SetEase(Ease.OutBack))
                .Join(rect.DOLocalRotate(restAngles + Vector3.forward * 9f, 0.22f).SetEase(Ease.OutCubic))
                .Append(rect.DOScale(_restScale, 0.23f).SetEase(Ease.InOutSine))
                .Join(rect.DOLocalRotate(restAngles, 0.23f).SetEase(Ease.InOutSine))
                .OnKill(() => _transition = null);
            _confetti.AddTo(_transition, 0.14f);
        }

        public void Stop()
        {
            _transition.Kill();
            _confetti.Hide();
            HideOutgoing();
            _icon.color = _restColor;
            _icon.rectTransform.anchoredPosition = _restPosition;
            _icon.rectTransform.localRotation = _restRotation;
            _icon.rectTransform.localScale = _restScale;
        }

        private void HideOutgoing() => _outgoingIcon.gameObject.SetActive(false);
    }
}
