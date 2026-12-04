using Data.UnityObject;
using DG.Tweening;
using Enums;
using Signals;
using TMPro;
using UnityEngine;

namespace Controllers.UI
{
    public class WinPanelController : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        public TextMeshProUGUI RewardText => rewardText;
        #endregion

        #region Serialized Variables
        [SerializeField] private TextMeshProUGUI rewardText;
        [SerializeField] private string rewardFormat = "+{0}";
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button rewardAdButton;
        [SerializeField] private TextMeshProUGUI rewardAdLabel;
        [SerializeField] private ApprovalPanelController approvalPanel;
        [SerializeField] private Color boostedRewardColor = new Color32(255, 226, 132, 255);
        #endregion

        #region Private Variables
        private int _lastRewardAmount;
        private int _boostedRewardTotal;
        private float _rollDuration;
        private Vector3 _initialRewardScale;
        private Color _initialRewardColor;
        private Tween _rollTween;
        private Tween _punchTween;
        private bool _hasRollTween;
        private bool _hasPunchTween;
        private bool _isWinOpen;
        private bool _isRewardAdFlowActive;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            KillTweens();
            UnsubscribeEvents();
        }

        private void Init()
        {
            _initialRewardScale = rewardText.rectTransform.localScale;
            _initialRewardColor = rewardText.color;
            _rollDuration = Resources.Load<CD_UI>("Data/CD_UI").Data.CoinRollDuration;
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            ScoreSignals.Instance.onLevelRewardGranted += OnLevelRewardGranted;
            UISignals.Instance.onOpenPanel += OnOpenPanel;
            UISignals.Instance.onClosePanel += OnClosePanel;
            AdSignals.Instance.onRewardedAdReady += RefreshRewardOffer;
            rewardAdButton.onClick.AddListener(OnRewardAdClicked);
        }

        private void UnsubscribeEvents()
        {
            ScoreSignals.Instance.onLevelRewardGranted -= OnLevelRewardGranted;
            UISignals.Instance.onOpenPanel -= OnOpenPanel;
            UISignals.Instance.onClosePanel -= OnClosePanel;
            AdSignals.Instance.onRewardedAdReady -= RefreshRewardOffer;
            rewardAdButton.onClick.RemoveListener(OnRewardAdClicked);
        }

        #endregion

        private void OnLevelRewardGranted(int rewardAmount)
        {
            if (_isWinOpen)
            {
                DisplayBaseReward(rewardAmount);
            }
        }

        private void OnOpenPanel(UIPanels panel)
        {
            if (panel == UIPanels.WinPanel)
            {
                _isWinOpen = true;
                _boostedRewardTotal = 0;
                rewardText.color = _initialRewardColor;
                SetRewardAdFlowActive(false);
                DisplayBaseReward(ScoreSignals.Instance.onGetLastLevelReward());
            }
        }

        private void OnClosePanel(UIPanels panel)
        {
            if (panel == UIPanels.WinPanel)
            {
                _isWinOpen = false;
            }
        }

        private void DisplayBaseReward(int rewardAmount)
        {
            _lastRewardAmount = rewardAmount;
            UpdateRewardDisplay(rewardAmount);
            RefreshRewardOffer();

            if (ScoreSignals.Instance.onGetLevelRewardBoostTotal() > 0)
            {
                AdSignals.Instance.onPrepareRewardedAd();
            }
        }

        private void RefreshRewardOffer()
        {
            if (!_isWinOpen || _isRewardAdFlowActive)
            {
                return;
            }

            int offerTotal = ScoreSignals.Instance.onGetLevelRewardBoostTotal();
            bool canWatchAd = offerTotal > 0 && AdSignals.Instance.onIsRewardedAdReady();
            rewardAdButton.interactable = canWatchAd;
            rewardAdButton.gameObject.SetActive(canWatchAd || _boostedRewardTotal > 0);

            if (canWatchAd)
            {
                rewardAdLabel.text = $"WATCH AD  <b>x{offerTotal / _lastRewardAmount} COINS</b>";
            }
            else if (_boostedRewardTotal > 0)
            {
                rewardAdLabel.text = $"<b>x{_boostedRewardTotal / _lastRewardAmount} BONUS CLAIMED</b>";
            }
        }

        private void OnRewardAdClicked()
        {
            if (!_isWinOpen || _isRewardAdFlowActive)
            {
                return;
            }

            int offerTotal = ScoreSignals.Instance.onGetLevelRewardBoostTotal();
            if (offerTotal <= 0 || !AdSignals.Instance.onIsRewardedAdReady())
            {
                RefreshRewardOffer();
                AdSignals.Instance.onPrepareRewardedAd();
                return;
            }

            SetRewardAdFlowActive(true);
            approvalPanel.OpenApprovalPanel($"Watch an ad to earn {offerTotal} coins total?",
                OnConfirmRewardAd, EndRewardAdFlow, "Watch Ad", "No Thanks");
        }

        private void OnConfirmRewardAd()
        {
            if (!AdSignals.Instance.onIsRewardedAdReady())
            {
                EndRewardAdFlow();
                AdSignals.Instance.onPrepareRewardedAd();
                return;
            }

            int levelId = LevelSignals.Instance.onGetLevelId();
            AdSignals.Instance.onShowRewardedAdWithClose(
                () => OnRewardEarned(levelId),
                EndRewardAdFlow,
                OnRewardedAdClosed);
        }

        private void OnRewardEarned(int levelId)
        {
            int total = ScoreSignals.Instance.onTryClaimLevelRewardBoost(levelId);
            if (total > 0)
            {
                _boostedRewardTotal = total;
            }
        }

        private void OnRewardedAdClosed()
        {
            EndRewardAdFlow();

            if (_isWinOpen && _boostedRewardTotal > 0)
            {
                rewardText.color = boostedRewardColor;
                AnimateReward(_lastRewardAmount, _boostedRewardTotal);
            }
        }

        private void EndRewardAdFlow()
        {
            SetRewardAdFlowActive(false);
            RefreshRewardOffer();
        }

        private void SetRewardAdFlowActive(bool isActive)
        {
            _isRewardAdFlowActive = isActive;
            continueButton.interactable = !isActive;
            rewardAdButton.interactable = !isActive;
        }

        public void UpdateRewardDisplay(int rewardAmount) => AnimateReward(0, rewardAmount);

        private void AnimateReward(int startAmount, int rewardAmount)
        {
            KillTweens();

            int displayedValue = startAmount;
            rewardText.text = string.Format(rewardFormat, displayedValue);
            rewardText.rectTransform.localScale = _initialRewardScale;

            float duration = Mathf.Max(0.25f, _rollDuration * 1.4f);
            _rollTween = DOTween.To(
                    () => displayedValue,
                    value =>
                    {
                        displayedValue = value;
                        rewardText.text = string.Format(rewardFormat, value);
                    },
                    rewardAmount,
                    duration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _hasRollTween = false;
                    rewardText.rectTransform.localScale = _initialRewardScale;
                    _punchTween = rewardText.rectTransform
                        .DOPunchScale(_initialRewardScale * 0.24f, 0.32f, 6, 0.6f)
                        .SetUpdate(true);
                    _hasPunchTween = true;
                });
            _hasRollTween = true;
        }

        private void KillTweens()
        {
            if (_hasRollTween)
            {
                _rollTween.Kill();
                _hasRollTween = false;
            }

            if (_hasPunchTween)
            {
                _punchTween.Kill();
                _hasPunchTween = false;
                rewardText.rectTransform.localScale = _initialRewardScale;
            }
        }
    }
}
