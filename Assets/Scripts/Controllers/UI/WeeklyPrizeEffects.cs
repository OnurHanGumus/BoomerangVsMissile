using DG.Tweening;
using UnityEngine;

namespace Controllers.UI
{
    internal sealed class WeeklyPrizeEffects
    {
        private readonly RectTransform _reward;
        private readonly RectTransform _buttonVisual;
        private readonly Vector3 _buttonScale;
        private readonly WeeklyGoldSweep _goldSweep;
        private readonly WeeklyPrizeCoins _prizeCoins;
        private Sequence _sequence;

        public WeeklyPrizeEffects(RectTransform banner, RectTransform reward, RectTransform buttonVisual, Sprite coinSprite)
        {
            _reward = reward;
            _buttonVisual = buttonVisual;
            _buttonScale = buttonVisual.localScale;

            _goldSweep = new WeeklyGoldSweep(banner);
            _prizeCoins = new WeeklyPrizeCoins(banner, coinSprite);
        }

        public void PlayUnlocked()
        {
            Stop();
            _buttonVisual.localScale = _buttonScale * 0.9f;

            _sequence = DOTween.Sequence().SetUpdate(true)
                .Append(_buttonVisual.DOScale(_buttonScale, 0.22f).SetEase(Ease.OutBack))
                .OnComplete(ResetVisuals)
                .OnKill(() => _sequence = null);
            _goldSweep.AddTo(_sequence);
        }

        public void PlayClaimed()
        {
            Stop();
            _sequence = DOTween.Sequence().SetUpdate(true)
                .OnComplete(ResetVisuals)
                .OnKill(() => _sequence = null);
            _prizeCoins.AddTo(_sequence, _reward);
        }

        public void Stop()
        {
            _sequence.Kill();
            ResetVisuals();
        }

        private void ResetVisuals()
        {
            _goldSweep.Hide();
            _buttonVisual.localScale = _buttonScale;
            _prizeCoins.Hide();
        }
    }
}
