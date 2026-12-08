using DG.Tweening;
using Enums;
using Signals;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal sealed class WinRewardCoinFlight
    {
        private const int CoinCount = 3;
        private const float LaunchInterval = 0.075f;
        private const float TravelDuration = 0.43f;

        private readonly RectTransform _layer;
        private readonly Image _source;
        private readonly RectTransform _destination;
        private readonly Image[] _coins = new Image[CoinCount];
        private Sequence _flightSequence;

        public WinRewardCoinFlight(RectTransform layer, Image source, RectTransform destination)
        {
            _layer = layer;
            _source = source;
            _destination = destination;

            for (int i = 0; i < _coins.Length; i++)
            {
                GameObject coinObject = new GameObject("Win Reward Coin", typeof(RectTransform), typeof(Image));
                coinObject.SetActive(false);
                coinObject.layer = layer.gameObject.layer;

                Image coin = coinObject.GetComponent<Image>();
                coin.rectTransform.SetParent(layer, false);
                coin.rectTransform.anchorMin = layer.pivot;
                coin.rectTransform.anchorMax = layer.pivot;
                coin.sprite = source.sprite;
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                _coins[i] = coin;
            }
        }

        public void Play(TweenCallback onLanded)
        {
            Stop();

            Vector2 origin = GetCenterInLayer(_source.rectTransform);
            Vector2 target = GetCenterInLayer(_destination);
            float lift = Mathf.Clamp(Vector2.Distance(origin, target) * 0.32f, 48f, 132f);
            Vector2 iconSize = _source.rectTransform.rect.size * 0.58f;

            _flightSequence = DOTween.Sequence()
                .SetUpdate(true)
                .InsertCallback(0f, () =>
                {
                    AudioSignals.Instance.onPlaySound(AudioSoundEnums.CollectCoin);
                    PitchSignals.Instance.onPlayPitch(PitchEnums.CollectCoin);
                })
                .OnComplete(onLanded)
                .OnKill(() => _flightSequence = null);
            for (int i = 0; i < _coins.Length; i++)
            {
                float lane = i - 1f;
                Vector2 control = (origin + target) * 0.5f + new Vector2(lane * 40f, lift + lane * 35f);
                control.y = Mathf.Min(control.y, _layer.rect.yMax - iconSize.y * 0.5f);
                _flightSequence.Insert(i * LaunchInterval, CreateFlight(_coins[i], origin, control, target, iconSize));
            }
        }

        private Sequence CreateFlight(Image coin, Vector2 origin, Vector2 control, Vector2 target, Vector2 iconSize)
        {
            RectTransform rect = coin.rectTransform;
            rect.sizeDelta = iconSize;
            rect.anchoredPosition = origin;
            rect.localScale = Vector3.one;

            Color sourceColor = _source.color;
            coin.color = sourceColor;

            Tween travel = DOVirtual.Float(0f, 1f, TravelDuration, progress =>
            {
                Vector2 from = Vector2.Lerp(origin, control, progress);
                Vector2 to = Vector2.Lerp(control, target, progress);
                rect.anchoredPosition = Vector2.Lerp(from, to, progress);
                rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.58f, progress);

                Color color = sourceColor;
                color.a *= 1f - Mathf.InverseLerp(0.78f, 1f, progress);
                coin.color = color;
            }).SetEase(Ease.InOutSine);

            return DOTween.Sequence()
                .AppendCallback(() => coin.gameObject.SetActive(true))
                .Append(travel)
                .AppendCallback(() => coin.gameObject.SetActive(false));
        }

        private Vector2 GetCenterInLayer(RectTransform icon) =>
            _layer.InverseTransformPoint(icon.TransformPoint(icon.rect.center));

        public void Stop()
        {
            _flightSequence.Kill();
            foreach (Image coin in _coins)
            {
                coin.gameObject.SetActive(false);
            }
        }
    }
}
