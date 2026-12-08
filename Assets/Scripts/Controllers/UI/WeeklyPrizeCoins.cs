using DG.Tweening;
using Enums;
using Signals;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class WeeklyPrizeCoins
    {
        private readonly RectTransform _parent;
        private readonly Image[] _coins = new Image[3];

        public WeeklyPrizeCoins(RectTransform parent, Sprite coinSprite)
        {
            _parent = parent;
            for (int i = 0; i < _coins.Length; i++)
            {
                var coin = new GameObject("Prize Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                coin.rectTransform.SetParent(parent, false);
                coin.rectTransform.anchorMin = parent.pivot;
                coin.rectTransform.anchorMax = parent.pivot;
                coin.rectTransform.sizeDelta = Vector2.one * 36f;
                coin.sprite = coinSprite;
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                coin.gameObject.SetActive(false);
                _coins[i] = coin;
            }
        }

        public void AddTo(Sequence sequence, RectTransform source)
        {
            Vector2 origin = _parent.InverseTransformPoint(source.TransformPoint(source.rect.center));
            sequence.InsertCallback(0f, () =>
            {
                AudioSignals.Instance.onPlaySound(AudioSoundEnums.CollectCoin);
                PitchSignals.Instance.onPlayPitch(PitchEnums.CollectCoin);
            });
            for (int i = 0; i < _coins.Length; i++)
            {
                Image coin = _coins[i];
                float delay = i * 0.045f;
                float lane = i - 1f;
                coin.color = Color.white;
                coin.rectTransform.anchoredPosition = origin;

                Vector2 target = origin + new Vector2(lane * 55f, 58f - 12f * Mathf.Abs(lane));
                sequence.InsertCallback(delay, () => coin.gameObject.SetActive(true))
                    .Insert(delay, coin.rectTransform.DOAnchorPos(target, 0.35f).SetEase(Ease.OutCubic))
                    .Insert(delay + 0.13f, coin.DOFade(0f, 0.22f).SetEase(Ease.InQuad));
            }
        }

        public void Hide()
        {
            foreach (Image coin in _coins)
            {
                coin.gameObject.SetActive(false);
            }
        }
    }
}
