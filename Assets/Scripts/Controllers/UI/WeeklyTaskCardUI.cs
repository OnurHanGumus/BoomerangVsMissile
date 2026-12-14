using Data.ValueObject;
using DG.Tweening;
using Localization;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    public class WeeklyTaskCardUI : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        internal const string CoinIconName = "CoinIcon";
        public int SlotIndex => _slotIndex;
        #endregion

        #region Serialized Variables
        [SerializeField] private Image cardBackground;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TextMeshProUGUI progressCountText;
        [SerializeField] private TextMeshProUGUI rewardAmountText;
        [SerializeField] private Button claimButton;
        [SerializeField] private Image claimButtonBackground;
        [SerializeField] private TextMeshProUGUI claimButtonText;

        [Header("Semantic Ribbon Sprites")]
        [SerializeField] private Sprite defaultCardSprite;
        [SerializeField] private Sprite claimedCardSprite;
        [SerializeField] private Sprite claimableButtonSprite;
        [SerializeField] private Sprite slateButtonSprite;
        #endregion

        #region Private Variables
        private int _slotIndex = -1;
        private bool _claimButtonBound;
        private WeeklyTaskProgressData _task;
        private int _target;
        private int _progress;
        private float _displayedProgress;
        private bool _claimable;
        private bool _claimed;
        private RectTransform _cardRect;
        private CanvasGroup _entranceGroup;
        private Tween _entranceTween;
        private Tween _progressTween;
        private Tween _claimPulse;
        private WeeklyGoldSweep _goldSweep;
        private WeeklyPrizeCoins _prizeCoins;
        private RectTransform _coinIcon;
        private Sequence _claimFeedback;
        private TextMeshProUGUI _floatingReward;
        private Vector2 _rewardRestPosition;
        private Vector3 _claimVisualScale;
        private static readonly Color DefaultCardColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color ClaimableCardColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color ClaimedCardColor = new Color(0.86f, 0.89f, 0.94f, 0.82f);

        private static readonly Color LockedButtonColor = new Color(0.84f, 0.88f, 0.92f, 0.90f);
        private static readonly Color ClaimableButtonColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color ClaimedButtonColor = new Color(0.78f, 0.82f, 0.86f, 0.80f);
        #endregion

        #endregion

        private void Awake()
        {
            BindButton();
        }

        private void BindButton()
        {
            if (claimButton != null)
            {
                ButtonClickHaptics.Bind(claimButton);
                claimButton.onClick.RemoveListener(OnClaimClicked);
                claimButton.onClick.AddListener(OnClaimClicked);
                _claimButtonBound = true;
            }
        }

        public void ConfigureReferences(
            Image bg,
            TextMeshProUGUI descTxt,
            Slider slider,
            TextMeshProUGUI countTxt,
            TextMeshProUGUI rewardTxt,
            Button btn,
            Image btnBg,
            TextMeshProUGUI btnTxt)
        {
            cardBackground = bg;
            descriptionText = descTxt;
            progressSlider = slider;
            progressCountText = countTxt;
            rewardAmountText = rewardTxt;
            claimButton = btn;
            claimButtonBackground = btnBg;
            claimButtonText = btnTxt;
            BindButton();
        }

        internal RectTransform LayoutSlot { get; private set; }

        internal void InitializeLayout(RectTransform prizeEffectsParent, Sprite coinSprite)
        {
            _cardRect = (RectTransform)transform;
            var slot = new GameObject("Weekly Task Slot", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(_cardRect.parent, false);
            slot.SetSiblingIndex(_cardRect.GetSiblingIndex());
            _cardRect.SetParent(slot, false);
            _cardRect.anchorMin = Vector2.zero;
            _cardRect.anchorMax = Vector2.one;
            _cardRect.offsetMin = Vector2.zero;
            _cardRect.offsetMax = Vector2.zero;
            LayoutSlot = slot;
            _entranceGroup = gameObject.AddComponent<CanvasGroup>();
            _claimVisualScale = claimButtonBackground.rectTransform.localScale;
            _goldSweep = new WeeklyGoldSweep(cardBackground.rectTransform);
            _prizeCoins = new WeeklyPrizeCoins(prizeEffectsParent, coinSprite);
            _coinIcon = (RectTransform)rewardAmountText.transform.parent.Find(CoinIconName);

            _floatingReward = Instantiate(rewardAmountText, rewardAmountText.transform.parent);
            _floatingReward.name = "Claimed Reward";
            _floatingReward.raycastTarget = false;
            _rewardRestPosition = _floatingReward.rectTransform.anchoredPosition;
            _floatingReward.gameObject.SetActive(false);
        }

        internal void PlayEntrance(float delay)
        {
            _entranceTween.Kill();
            _entranceGroup.alpha = 0f;
            _cardRect.anchoredPosition = new Vector2(0f, -16f);
            _entranceTween = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(delay)
                .Append(_cardRect.DOAnchorPos(Vector2.zero, 0.20f).SetEase(Ease.OutCubic))
                .Join(_entranceGroup.DOFade(1f, 0.20f).SetEase(Ease.OutQuad))
                .OnKill(() => _entranceTween = null);
        }

        public void BindData(int slotIndex, WeeklyTaskProgressData task, string description, bool animate = false,
            bool replayProgress = false)
        {
            _slotIndex = slotIndex;
            if (task == null)
            {
                return;
            }

            if (descriptionText != null)
            {
                descriptionText.text = description;
            }

            if (rewardAmountText != null)
            {
                rewardAmountText.text = $"+{task.Reward}";
            }

            bool sameTask = ReferenceEquals(_task, task) && _target == task.Target;
            bool newClaimable = animate && sameTask && !_claimable && task.IsClaimable;
            bool newClaim = animate && sameTask && !_claimed && task.IsClaimed;
            bool stateChanged = !sameTask || _claimable != task.IsClaimable || _claimed != task.IsClaimed;
            _task = task;
            _claimable = task.IsClaimable;
            _claimed = task.IsClaimed;

            if (!animate || stateChanged || replayProgress)
            {
                ApplyClaimState(newClaim);
            }

            if (replayProgress || !animate || !sameTask || _progress != task.Progress)
            {
                _target = task.Target;
                _progress = task.Progress;
                AnimateProgress(animate && sameTask, newClaimable, replayProgress);
            }
        }

        private void AnimateProgress(bool animate, bool pulseWhenDone, bool replayProgress)
        {
            _progressTween.Kill();
            if (replayProgress)
            {
                ShowProgress(0f);
            }

            if ((!animate && !replayProgress) || Mathf.Approximately(_displayedProgress, _progress))
            {
                ShowProgress(_progress);
                if (pulseWhenDone) PlayClaimableEffects();
                return;
            }

            _progressTween = DOVirtual.Float(_displayedProgress, _progress, 0.25f, ShowProgress)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .SetDelay(replayProgress ? WeeklyTaskPanelController.ProgressReplayDelay : 0f)
                .OnComplete(() =>
                {
                    if (pulseWhenDone && _claimable) PlayClaimableEffects();
                })
                .OnKill(() => _progressTween = null);
        }

        private void ShowProgress(float progress)
        {
            _displayedProgress = progress;
            if (progressSlider != null)
            {
                progressSlider.value = _target > 0 ? Mathf.Clamp01(progress / _target) : 1f;
            }
            if (progressCountText != null)
            {
                progressCountText.SetText("{0:0}/{1:0}", Mathf.FloorToInt(progress), _target);
            }
        }

        private void ApplyClaimState(bool celebrate)
        {
            _claimPulse.Kill();
            _claimFeedback.Kill();
            claimButtonBackground.rectTransform.localScale = _claimVisualScale;
            claimButton.interactable = _claimable;
            claimButtonBackground.sprite = _claimable ? claimableButtonSprite : slateButtonSprite;
            claimButtonBackground.color = _claimed ? ClaimedButtonColor : _claimable ? ClaimableButtonColor : LockedButtonColor;
            claimButtonText.text = _claimed ? L10n.UI("weekly.card_taken") : L10n.UI("weekly.card_claim");

            if (celebrate)
            {
                PlayClaimFeedback();
            }
            else
            {
                RestoreClaimVisuals();
            }
        }

        private void PlayClaimableEffects()
        {
            _claimPulse.Kill();
            claimButtonBackground.rectTransform.localScale = _claimVisualScale;
            Sequence sequence = DOTween.Sequence().SetUpdate(true)
                .Append(claimButtonBackground.rectTransform.DOPunchScale(_claimVisualScale * 0.06f, 0.20f, 2, 0.4f))
                .OnComplete(_goldSweep.Hide)
                .OnKill(() => _claimPulse = null);
            _goldSweep.AddTo(sequence);
            _claimPulse = sequence;
        }

        private void PlayClaimFeedback()
        {
            _floatingReward.SetText("+{0:0}", _task.Reward);
            _floatingReward.color = new Color(1f, 0.87f, 0.38f);
            _floatingReward.rectTransform.anchoredPosition = _rewardRestPosition;
            _floatingReward.gameObject.SetActive(true);

            _claimFeedback = DOTween.Sequence().SetUpdate(true)
                .Append(cardBackground.DOFade(0.48f, 0.08f))
                .AppendCallback(() => cardBackground.sprite = claimedCardSprite)
                .Append(cardBackground.DOColor(ClaimedCardColor, 0.17f).SetEase(Ease.OutQuad))
                .Insert(0f, _floatingReward.rectTransform.DOAnchorPosY(_rewardRestPosition.y + 28f, 0.35f)
                    .SetEase(Ease.OutCubic))
                .Insert(0.12f, _floatingReward.DOFade(0f, 0.23f).SetEase(Ease.InQuad))
                .OnComplete(RestoreClaimVisuals)
                .OnKill(() => _claimFeedback = null);
            _goldSweep.AddTo(_claimFeedback);
            _prizeCoins.AddTo(_claimFeedback, _coinIcon);
        }

        private void RestoreClaimVisuals()
        {
            _goldSweep.Hide();
            _prizeCoins.Hide();
            cardBackground.sprite = _claimed ? claimedCardSprite : defaultCardSprite;
            cardBackground.color = _claimed ? ClaimedCardColor : _claimable ? ClaimableCardColor : DefaultCardColor;
            _floatingReward.gameObject.SetActive(false);
        }

        private void OnClaimClicked()
        {
            if (_slotIndex < 0 || !_claimable)
            {
                return;
            }

            WeeklyTaskSignals.Instance.onClaimTask?.Invoke(_slotIndex);
        }

        internal void FinishEffects()
        {
            _entranceTween.Kill();
            _progressTween.Kill();
            _claimPulse.Kill();
            _claimFeedback.Kill();
            _cardRect.anchoredPosition = Vector2.zero;
            _entranceGroup.alpha = 1f;
            claimButtonBackground.rectTransform.localScale = _claimVisualScale;
            ShowProgress(_progress);
            RestoreClaimVisuals();
        }

        private void OnDestroy()
        {
            _entranceTween.Kill();
            _progressTween.Kill();
            _claimPulse.Kill();
            _claimFeedback.Kill();
            if (_claimButtonBound)
            {
                claimButton.onClick.RemoveListener(OnClaimClicked);
            }
        }
    }
}
