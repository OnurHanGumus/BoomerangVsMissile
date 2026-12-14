using Data.UnityObject;
using DG.Tweening;
using Enums;
using Localization;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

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
        [SerializeField] private Button continueButton;
        [SerializeField] private Button rewardAdButton;
        [SerializeField] private TextMeshProUGUI rewardAdLabel;
        [SerializeField] private ApprovalPanelController approvalPanel;
        [SerializeField] private Color boostedRewardColor = new Color32(255, 226, 132, 255);
        #endregion

        #region Private Variables
        private const float WinBalanceY = -347f;
        private const float BalanceReturnDuration = 0.32f;

        private int _lastRewardAmount;
        private int _boostedRewardTotal;
        private float _rollDuration;
        private Vector3 _initialRewardScale;
        private Color _initialRewardColor;
        private RectTransform _rewardCard;
        private RectTransform _balancePanel;
        private LevelPanelController _levelPanel;
        private UIPanelAnimator _panelAnimator;
        private WinRewardCoinFlight _coinFlight;
        private Sequence _rewardSequence;
        private Tween _balanceReturnTween;
        private float _rewardCardReadyTime;
        private Vector2 _balanceHomePosition;
        private int _balanceHomeSiblingIndex;
        private bool _balancePresented;
        private bool _rewardArrivalPending;
        private bool _isWinOpen;
        private bool _isRewardAdFlowActive;
        private LocalizationSignals _localizationSignals;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
        }

        private void OnEnable()
        {
            SubscribeEvents();
            if (_balancePresented)
            {
                DOVirtual.DelayedCall(0f, RestoreBalanceAfterEnable)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            }
        }

        private void OnDisable()
        {
            _isWinOpen = false;
            StopRewardAnimation();
            _levelPanel.ResumeCoinBalanceUpdates();
            _balanceReturnTween.Kill();
            RestoreBalance();
            UnsubscribeEvents();
        }

        private void Init()
        {
            _initialRewardScale = rewardText.rectTransform.localScale;
            _initialRewardColor = rewardText.color;
            _rollDuration = Resources.Load<CD_UI>(CD_UI.ResourcePath).Data.CoinRollDuration;
            _rewardCard = (RectTransform)rewardText.rectTransform.parent;
            _panelAnimator = GetComponent<UIPanelAnimator>();

            Canvas canvas = GetComponentInParent<Canvas>();
            _levelPanel = canvas.GetComponentInChildren<LevelPanelController>();
            RectTransform balanceIcon = _levelPanel.CoinIconTransform;
            _balancePanel = (RectTransform)balanceIcon.parent;
            _coinFlight = new WinRewardCoinFlight((RectTransform)transform, _rewardCard.GetComponentInChildren<Image>(),
                balanceIcon);
            rewardAdLabel.text = string.Empty;
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            ScoreSignals.Instance.onLevelRewardGranted += OnLevelRewardGranted;
            UISignals.Instance.onOpenPanel += OnOpenPanel;
            UISignals.Instance.onClosePanel += OnClosePanel;
            AdSignals.Instance.onRewardedAdReady += RefreshRewardOffer;
            _localizationSignals = LocalizationSignals.Instance;
            _localizationSignals.onLocaleChanged += OnLocaleChanged;
            rewardAdButton.onClick.AddListener(OnRewardAdClicked);
        }

        private void UnsubscribeEvents()
        {
            ScoreSignals.Instance.onLevelRewardGranted -= OnLevelRewardGranted;
            UISignals.Instance.onOpenPanel -= OnOpenPanel;
            UISignals.Instance.onClosePanel -= OnClosePanel;
            AdSignals.Instance.onRewardedAdReady -= RefreshRewardOffer;
            _localizationSignals.onLocaleChanged -= OnLocaleChanged;
            rewardAdButton.onClick.RemoveListener(OnRewardAdClicked);
        }

        private void OnLocaleChanged(Locale locale)
        {
            if (_isWinOpen)
            {
                RefreshRewardOffer();
            }
            else
            {
                rewardAdLabel.text = string.Empty;
            }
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
                _rewardCardReadyTime = Time.unscaledTime + _panelAnimator.GetPopOpenEndTime(_rewardCard);
                rewardText.color = _initialRewardColor;
                PresentBalance();
                SetRewardAdFlowActive(false);
                DisplayBaseReward(ScoreSignals.Instance.onGetLastLevelReward());
            }
        }

        private void OnClosePanel(UIPanels panel)
        {
            if (panel == UIPanels.WinPanel)
            {
                _isWinOpen = false;
                StopRewardAnimation();
                _levelPanel.ResumeCoinBalanceUpdates();
                SetRewardText(Mathf.Max(_lastRewardAmount, _boostedRewardTotal));
                rewardAdLabel.text = string.Empty;
                AnimateBalanceReturn();
            }
        }

        private void PresentBalance()
        {
            _balanceReturnTween.Kill();
            if (!_balancePresented)
            {
                _balancePresented = true;
                _balanceHomePosition = _balancePanel.anchoredPosition;
                _balanceHomeSiblingIndex = _balancePanel.GetSiblingIndex();

                int winSiblingIndex = transform.GetSiblingIndex();
                if (_balanceHomeSiblingIndex < winSiblingIndex)
                {
                    _balancePanel.SetSiblingIndex(winSiblingIndex);
                }
            }

            _balancePanel.anchoredPosition = new Vector2(_balanceHomePosition.x, WinBalanceY);
        }

        private void AnimateBalanceReturn()
        {
            if (!_balancePresented || _balanceReturnTween.IsActive())
            {
                return;
            }

            // Keep the balance above the fading Win Panel until it reaches the HUD.
            _balanceReturnTween = _balancePanel.DOAnchorPos(_balanceHomePosition, BalanceReturnDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(RestoreBalance)
                .OnKill(() => _balanceReturnTween = null);
        }

        private void RestoreBalance()
        {
            if (!_balancePresented || !_balancePanel.parent.gameObject.activeInHierarchy)
            {
                return;
            }

            _balancePresented = false;
            _balancePanel.anchoredPosition = _balanceHomePosition;
            _balancePanel.SetSiblingIndex(_balanceHomeSiblingIndex);
        }

        private void RestoreBalanceAfterEnable()
        {
            if (!_isWinOpen)
            {
                RestoreBalance();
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
            bool hasOffer = offerTotal > 0;
            rewardAdButton.interactable = hasOffer;
            rewardAdButton.gameObject.SetActive(hasOffer || _boostedRewardTotal > 0);

            if (hasOffer)
            {
                string action = AdSignals.Instance.onIsRewardedAdReady()
                    ? L10n.UI("win.watch_ad")
                    : L10n.UI("win.load_ad");
                rewardAdLabel.text = L10n.UI("win.reward_ad_offer", action, offerTotal / _lastRewardAmount);
            }
            else if (_boostedRewardTotal > 0)
            {
                rewardAdLabel.text = L10n.UI("win.reward_ad_claimed", _boostedRewardTotal / _lastRewardAmount);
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
            approvalPanel.OpenApprovalPanel(
                L10n.UI("win.reward_ad_confirm", offerTotal),
                OnConfirmRewardAd,
                EndRewardAdFlow,
                L10n.UI("win.reward_ad_confirm_yes"),
                L10n.UI("win.reward_ad_confirm_no"));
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
            if (_isWinOpen)
            {
                _levelPanel.DeferCoinBalanceUpdates();
            }

            int total = ScoreSignals.Instance.onTryClaimLevelRewardBoost(levelId);
            if (total > 0)
            {
                _boostedRewardTotal = total;
            }
            else
            {
                ResumeCoinBalanceIfReady();
            }
        }

        private void OnRewardedAdClosed()
        {
            if (_isWinOpen && _boostedRewardTotal > 0)
            {
                rewardText.color = boostedRewardColor;
                AnimateReward(_lastRewardAmount, _boostedRewardTotal, 0f);
            }

            EndRewardAdFlow();
        }

        private void EndRewardAdFlow()
        {
            SetRewardAdFlowActive(false);
            RefreshRewardOffer();
            ResumeCoinBalanceIfReady();
        }

        private void SetRewardAdFlowActive(bool isActive)
        {
            _isRewardAdFlowActive = isActive;
            continueButton.interactable = !isActive;
            rewardAdButton.interactable = !isActive;
        }

        public void UpdateRewardDisplay(int rewardAmount)
        {
            float delay = Mathf.Max(0f, _rewardCardReadyTime - Time.unscaledTime);
            AnimateReward(0, rewardAmount, delay);
        }

        private void AnimateReward(int startAmount, int rewardAmount, float delay)
        {
            StopRewardAnimation();
            SetRewardText(startAmount);
            if (startAmount == rewardAmount)
            {
                ResumeCoinBalanceIfReady();
                return;
            }

            if (_isWinOpen)
            {
                _levelPanel.DeferCoinBalanceUpdates();
            }

            _rewardArrivalPending = true;
            int displayedValue = startAmount;
            float duration = Mathf.Max(0.25f, _rollDuration * 1.4f);
            Tween roll = DOTween.To(() => displayedValue, value =>
                {
                    displayedValue = value;
                    SetRewardText(value);
                }, rewardAmount, duration)
                .SetEase(Ease.OutCubic);

            _rewardSequence = DOTween.Sequence()
                .SetUpdate(true)
                .AppendInterval(delay)
                .Append(roll)
                .AppendCallback(() => _coinFlight.Play(OnCoinsArrived))
                .Append(rewardText.rectTransform.DOPunchScale(_initialRewardScale * 0.24f, 0.32f, 6, 0.6f))
                .OnKill(() => _rewardSequence = null);
        }

        private void SetRewardText(int value) => rewardText.text = string.Format(rewardFormat, value);

        private void OnCoinsArrived()
        {
            _rewardArrivalPending = false;
            ResumeCoinBalanceIfReady();
        }

        private void ResumeCoinBalanceIfReady()
        {
            bool waitingForAdClose = _isRewardAdFlowActive && _boostedRewardTotal > 0;
            if (!_rewardArrivalPending && !waitingForAdClose)
            {
                _levelPanel.ResumeCoinBalanceUpdates();
            }
        }

        private void StopRewardAnimation()
        {
            _rewardArrivalPending = false;
            _rewardSequence.Kill();
            _coinFlight.Stop();
            rewardText.rectTransform.localScale = _initialRewardScale;
        }
    }
}
