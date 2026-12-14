using Data.ValueObject;
using DG.Tweening;
using Localization;
using TMPro;
using UnityEngine;

namespace Controllers.UI
{
    public sealed class ThrowBonusFeedback : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        public const string ResourcePath = "Prefabs/ThrowBonus";
        #endregion

        #region Serialized Variables
        [Header("Text templates use {0} for count and {1} for coins")]
        [SerializeField] private TextMeshProUGUI exploder;
        [SerializeField] private TextMeshProUGUI returnHit;
        [SerializeField] private TextMeshProUGUI closeCall;
        [Tooltip("Position relative to the canvas center on win and fail screens.")]
        [SerializeField] private Vector2 resultsPosition = new Vector2(0f, -25f);

        [Header("Animation")]
        [SerializeField, Min(0f)] private float stagger = 0.08f;
        [SerializeField, Min(0f)] private float popDuration = 0.2f;
        [SerializeField, Min(0f)] private float fadeDelay = 1.35f;
        [SerializeField, Min(0f)] private float fadeDuration = 0.3f;
        #endregion

        #region Private Variables
        private RectTransform _rect;
        private Vector2 _gameplayAnchorMin;
        private Vector2 _gameplayAnchorMax;
        private Vector2 _gameplayPosition;
        private Row _exploder;
        private Row _returnHit;
        private Row _closeCall;
        private Sequence _animation;
        private int _visibleCount;
        #endregion

        #endregion

        private readonly struct Row
        {
            public readonly TextMeshProUGUI Label;
            public readonly string LocalizationKey;
            public readonly Vector3 Scale;
            public readonly Color Color;

            public Row(TextMeshProUGUI label, string localizationKey)
            {
                Label = label;
                LocalizationKey = localizationKey;
                Scale = label.rectTransform.localScale;
                Color = label.color;
            }
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _gameplayAnchorMin = _rect.anchorMin;
            _gameplayAnchorMax = _rect.anchorMax;
            _gameplayPosition = _rect.anchoredPosition;
            _exploder = new Row(exploder, "bonus.exploder");
            _returnHit = new Row(returnHit, "bonus.return_hit");
            _closeCall = new Row(closeCall, "bonus.close_call");
            HideLabels();
        }

        public void Show(ThrowBonusData bonus)
        {
            Hide();
            _animation = DOTween.Sequence().SetUpdate(true).OnComplete(HideLabels);
            AddRow(_exploder, bonus.ExploderKills, bonus.ExploderCoins);
            AddRow(_returnHit, bonus.ReturnHits, bonus.ReturnHitCoins);
            AddRow(_closeCall, bonus.CloseCalls, bonus.CloseCallCoins);
        }

        private void AddRow(Row row, int count, int coins)
        {
            if (coins <= 0) return;

            TextMeshProUGUI label = row.Label;
            label.font = L10n.GetCurrentFont();
            label.text = L10n.Gameplay(row.LocalizationKey, count, coins);
            label.color = row.Color;
            label.rectTransform.localScale = row.Scale * 0.8f;
            label.gameObject.SetActive(true);
            float delay = _visibleCount * stagger;
            _animation.Insert(delay, label.rectTransform.DOScale(row.Scale, popDuration).SetEase(Ease.OutBack));
            _animation.Insert(delay + fadeDelay, label.DOFade(0f, fadeDuration));
            _visibleCount++;
        }

        public void SetResultsVisible(bool visible)
        {
            _rect.anchorMin = visible ? Vector2.one * 0.5f : _gameplayAnchorMin;
            _rect.anchorMax = visible ? Vector2.one * 0.5f : _gameplayAnchorMax;
            _rect.anchoredPosition = visible ? resultsPosition : _gameplayPosition;
        }

        public void Hide()
        {
            _animation.Kill();
            HideLabels();
        }

        private void HideLabels()
        {
            exploder.gameObject.SetActive(false);
            returnHit.gameObject.SetActive(false);
            closeCall.gameObject.SetActive(false);
            _visibleCount = 0;
        }

        private void OnDestroy()
        {
            _animation.Kill();
        }
    }
}
