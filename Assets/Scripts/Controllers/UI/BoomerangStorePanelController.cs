using Data.ValueObject;
using DG.Tweening;
using Enums;
using Managers;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.UI
{
    public class BoomerangStorePanelController : MonoBehaviour
    {
        private sealed class StatRow
        {
            private readonly Slider _slider;
            private readonly TextMeshProUGUI _label;
            private readonly float _maximum;
            private readonly string _format;
            private float _displayedValue;
            private Tween _numberTween;

            public StatRow(Slider slider, TextMeshProUGUI label, float maximum, string format)
            {
                _slider = slider;
                _label = label;
                _maximum = maximum;
                _format = format;
            }

            public void Show(float value, bool animate)
            {
                Stop();
                float fill = Mathf.InverseLerp(0f, _maximum, value);
                if (!animate)
                {
                    _slider.value = fill;
                    ShowNumber(value);
                    return;
                }

                _slider.DOValue(fill, StatDuration).SetEase(Ease.OutQuad).SetUpdate(true);
                _numberTween = DOVirtual.Float(_displayedValue, value, StatDuration, ShowNumber)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
                    .OnKill(() => _numberTween = null);
            }

            public void Stop()
            {
                _slider.DOKill();
                _numberTween.Kill();
            }

            private void ShowNumber(float value)
            {
                _displayedValue = value;
                _label.SetText(_format, value);
            }
        }

        #region Self Variables

        #region Serialized Variables
        [Header("Top Inspector - Visuals")]
        [SerializeField] private Image inspectorIcon;
        [SerializeField] private TextMeshProUGUI inspectorTitleText;
        [SerializeField] private TextMeshProUGUI inspectorDescText;
        [SerializeField] private TextMeshProUGUI inspectorTierText;

        [Header("Top Inspector - Stat Sliders")]
        [SerializeField] private Slider speedSlider;
        [SerializeField] private TextMeshProUGUI speedValueText;

        [SerializeField] private Slider returnSpeedSlider;
        [SerializeField] private TextMeshProUGUI returnSpeedValueText;

        [SerializeField] private Slider damageSlider;
        [SerializeField] private TextMeshProUGUI damageValueText;

        [SerializeField] private Slider sizeSlider;
        [SerializeField] private TextMeshProUGUI sizeValueText;

        [Header("Top Inspector - Action Button")]
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionButtonText;
        [SerializeField] private Image actionButtonBackground;

        [Header("Action Button Semantic Sprites")]
        [SerializeField] private Sprite buyRibbonSprite;
        [SerializeField] private Sprite equipRibbonSprite;
        [SerializeField] private Sprite slateRibbonSprite;
        [SerializeField] private Sprite lockedRibbonSprite;

        [Header("Button Colors")]
        [SerializeField] private Color buyColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color equipColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color equippedColor = new Color(0.90f, 0.93f, 0.96f, 0.90f);
        [SerializeField] private Color disabledColor = new Color(0.80f, 0.84f, 0.88f, 0.82f);
        [SerializeField] private Color lockedColor = new Color(0.94f, 0.94f, 0.94f, 0.92f);

        [Header("Bottom Grid Section")]
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private Transform tilesContainer;

        [Header("Global Header Elements")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private Button closeButton;
        #endregion

        #region Private Variables
        private const float StatDuration = 0.30f;

        private BoomerangStoreGrid _grid;
        private BoomerangStorePreview _preview;
        private StatRow _speedStat;
        private StatRow _returnSpeedStat;
        private StatRow _damageStat;
        private StatRow _sizeStat;
        private UIPanelAnimator _panelAnimator;
        private LevelSignals _levelSignals;
        private BoomerangStoreManager _store;
        private int _inspectedId;
        private int _playerLevel;
        private bool _isOpen;
        private Sequence _actionPunchSequence;
        #endregion

        #endregion

        private void Awake()
        {
            _grid = new BoomerangStoreGrid((RectTransform)tilesContainer, tilePrefab, OnTileClicked);
            _preview = new BoomerangStorePreview(inspectorIcon);
            _speedStat = new StatRow(speedSlider, speedValueText, BoomerangItemData.MaxSpeed, "{0:0.0}");
            _returnSpeedStat = new StatRow(returnSpeedSlider, returnSpeedValueText,
                BoomerangItemData.MaxReturnSpeedMultiplier, "{0:0.0}x");
            _damageStat = new StatRow(damageSlider, damageValueText, BoomerangItemData.MaxDamage, "{0:0} DMG");
            _sizeStat = new StatRow(sizeSlider, sizeValueText, BoomerangItemData.MaxSizeMultiplier, "{0:0.0}x");
            _panelAnimator = GetComponentInParent<UIPanelAnimator>();
            _levelSignals = LevelSignals.Instance;
            SubscribeEvents();
        }

        private void Start()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseClicked);
            }

            if (actionButton != null)
            {
                actionButton.onClick.AddListener(OnActionClicked);
            }
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            BoomerangSignals.Instance.onSelectBoomerang += OnBoomerangSelected;
            BoomerangSignals.Instance.onBoomerangAcquired += OnBoomerangAcquired;
            BoomerangSignals.Instance.onBoomerangAdUnlockStateChanged += OnBoomerangAdUnlockStateChanged;
            _levelSignals.onLevelLoaded += OnLevelLoaded;
            UISignals.Instance.onOpenPanel += OnOpenPanel;
            UISignals.Instance.onClosePanel += OnClosePanel;
            UISignals.Instance.onSetChangedText += OnMoneyChanged;
            _panelAnimator.Closed += OnCloseCompleted;
        }

        private void UnsubscribeEvents()
        {
            if (BoomerangSignals.Instance != null)
            {
                BoomerangSignals.Instance.onSelectBoomerang -= OnBoomerangSelected;
                BoomerangSignals.Instance.onBoomerangAcquired -= OnBoomerangAcquired;
                BoomerangSignals.Instance.onBoomerangAdUnlockStateChanged -= OnBoomerangAdUnlockStateChanged;
            }

            _levelSignals.onLevelLoaded -= OnLevelLoaded;

            if (UISignals.Instance != null)
            {
                UISignals.Instance.onOpenPanel -= OnOpenPanel;
                UISignals.Instance.onClosePanel -= OnClosePanel;
                UISignals.Instance.onSetChangedText -= OnMoneyChanged;
            }
            _panelAnimator.Closed -= OnCloseCompleted;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            _grid.Dispose();
            _preview.Stop();
            StopStatTweens();
            _actionPunchSequence?.Kill();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(OnCloseClicked);
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(OnActionClicked);
            }
        }
        #endregion

        private void OnOpenPanel(UIPanels panel)
        {
            if (panel != UIPanels.StorePanel)
            {
                return;
            }

            _store = BoomerangStoreManager.Instance;
            _playerLevel = _store.GetCurrentPlayerLevel();
            _isOpen = true;
            _grid.Open(_store, _playerLevel, _store.SelectedItemId);
            InspectBoomerang(_store.SelectedItemId, false);
        }

        private void OnClosePanel(UIPanels panel)
        {
            if (panel == UIPanels.StorePanel)
            {
                _isOpen = false;
                _preview.Stop();
                StopStatTweens();
            }
        }

        private void OnCloseCompleted()
        {
            if (!_isOpen)
            {
                _grid.Close();
            }
        }

        private void OnLevelLoaded(int levelIndex)
        {
            if (_isOpen)
            {
                _playerLevel = _store.GetCurrentPlayerLevel();
                _grid.RefreshAvailability(_playerLevel);
                InspectBoomerang(_inspectedId, false);
            }
        }

        private void OnBoomerangSelected(int id)
        {
            if (!_isOpen)
            {
                return;
            }

            _grid.SetEquipped(id);
            if (_inspectedId == id)
            {
                var data = _store.GetBoomerangData(id);
                var availability = _store.GetAvailability(data, _playerLevel);
                RefreshInspectorActionButton(data, availability.IsOwned, availability.IsUnlocked);
            }
        }

        private void OnBoomerangAcquired(int id)
        {
            if (!_isOpen)
            {
                return;
            }

            if (_inspectedId != id)
            {
                InspectBoomerang(id, false);
            }

            _preview.Celebrate(PlayUnlockFeedback);
        }

        private static void PlayUnlockFeedback()
        {
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.BoomerangUnlock);
            PitchSignals.Instance.onPlayPitch(PitchEnums.BoomerangUnlock);
        }

        private void OnMoneyChanged(ScoreTypeEnums type, int amount)
        {
            if (_isOpen && type == ScoreTypeEnums.Money)
            {
                var data = _store.GetBoomerangData(_inspectedId);
                var availability = _store.GetAvailability(data, _playerLevel);
                RefreshInspectorActionButton(data, availability.IsOwned, availability.IsUnlocked);
            }
        }

        private void OnBoomerangAdUnlockStateChanged(int id)
        {
            if (!_isOpen)
            {
                return;
            }

            _grid.RefreshItem(id);
            var data = _store.GetBoomerangData(_inspectedId);
            var availability = _store.GetAvailability(data, _playerLevel);
            RefreshInspectorActionButton(data, availability.IsOwned, availability.IsUnlocked);
        }

        private void OnTileClicked(int id)
        {
            AudioSignals.Instance.onPlaySound?.Invoke(AudioSoundEnums.Click);

            InspectBoomerang(id, true);
        }

        public void InspectBoomerang(int id, bool animate = true)
        {
            if (!_isOpen || (animate && id == _inspectedId))
            {
                return;
            }

            BoomerangItemData data = _store.GetBoomerangData(id);
            if (data == null)
            {
                return;
            }

            _inspectedId = id;
            var availability = _store.GetAvailability(data, _playerLevel);

            if (data.Icon != null)
            {
                _preview.Show(data.Icon, animate);
            }

            if (inspectorTitleText != null)
            {
                inspectorTitleText.text = data.Title;
            }

            if (inspectorDescText != null)
            {
                inspectorDescText.text = data.Description;
            }

            if (inspectorTierText != null)
            {
                int tierNumber = (int)data.Tier + 1;
                if (!availability.IsUnlocked)
                {
                    inspectorTierText.text = $"TIER {tierNumber}  •  <color=#FF6666>LOCKED (LV {availability.UnlockLevel})</color>";
                }
                else
                {
                    inspectorTierText.text = $"TIER {tierNumber}";
                }
            }

            UpdateStats(data, animate);
            RefreshInspectorActionButton(data, availability.IsOwned, availability.IsUnlocked);
            _grid.Select(id);
        }

        private void UpdateStats(BoomerangItemData data, bool animate)
        {
            _speedStat.Show(data.Speed, animate);
            _returnSpeedStat.Show(data.ReturnSpeedMultiplier, animate);
            _damageStat.Show(data.Damage, animate);
            _sizeStat.Show(data.SizeMultiplier, animate);
        }

        private void StopStatTweens()
        {
            _speedStat.Stop();
            _returnSpeedStat.Stop();
            _damageStat.Stop();
            _sizeStat.Stop();
        }

        private void RefreshInspectorActionButton(BoomerangItemData data, bool isOwned, bool isUnlocked)
        {
            if (isOwned)
            {
                bool isEquipped = _store.IsEquipped(data.Id);
                SetActionButton(isEquipped ? "EQUIPPED" : "EQUIP", isEquipped ? slateRibbonSprite : equipRibbonSprite,
                    isEquipped ? equippedColor : equipColor, !isEquipped);
            }
            else if (!isUnlocked)
            {
                SetActionButton("LOCKED", lockedRibbonSprite, lockedColor, false);
            }
            else if (data.PurchaseMethod == BoomerangPurchaseMethod.RewardedAd)
            {
                bool isPending = _store.IsAdUnlockPending;
                SetActionButton(isPending ? "Opening ad..." : "Watch 1 ad to unlock",
                    isPending ? slateRibbonSprite : buyRibbonSprite, isPending ? disabledColor : buyColor, !isPending);
            }
            else
            {
                bool canAfford = _store.CanAfford(data.Id);
                SetActionButton(data.Price > 0 ? $"BUY  {data.Price}" : "CLAIM FREE",
                    canAfford ? buyRibbonSprite : slateRibbonSprite, canAfford ? buyColor : disabledColor, canAfford);
            }
        }

        private void SetActionButton(string label, Sprite background, Color color, bool isInteractable)
        {
            if (actionButton == null)
            {
                return;
            }

            if (actionButtonText != null)
            {
                actionButtonText.text = label;
            }

            if (actionButtonBackground != null)
            {
                actionButtonBackground.sprite = background;
                actionButtonBackground.color = color;
            }

            actionButton.interactable = isInteractable;
        }

        private void OnActionClicked()
        {
            if (!_isOpen)
            {
                return;
            }

            // Micro-punch animation
            if (actionButton != null)
            {
                _actionPunchSequence?.Kill();
                _actionPunchSequence = DOTween.Sequence();
                _actionPunchSequence.Append(actionButton.transform.DOPunchScale(Vector3.one * 0.12f, 0.18f, 7, 1f));
                _actionPunchSequence.SetUpdate(true);
            }

            bool actionAccepted;
            if (_store.IsOwned(_inspectedId))
            {
                _store.SelectBoomerang(_inspectedId);
                actionAccepted = true;
            }
            else
            {
                var data = _store.GetBoomerangData(_inspectedId);
                actionAccepted = data.PurchaseMethod == BoomerangPurchaseMethod.RewardedAd
                    ? _store.TryUnlockBoomerangWithAd(_inspectedId)
                    : RequestCoinPurchase(data);
            }

            if (actionAccepted)
            {
                AudioSignals.Instance.onPlaySound?.Invoke(AudioSoundEnums.Click);
            }
        }

        private bool RequestCoinPurchase(BoomerangItemData data)
        {
            int id = data.Id;
            if (data.Price <= 0)
            {
                return _store.TryBuyBoomerang(id);
            }

            if (!_store.IsBoomerangUnlocked(id) || !_store.CanAfford(id))
            {
                return false;
            }

            UISignals.Instance.onOpenApprovalPanel.Invoke(
                $"Buy {data.Title} for {data.Price} coins?",
                () => _store.TryBuyBoomerang(id),
                null);
            return true;
        }

        private void OnCloseClicked()
        {
            AudioSignals.Instance.onPlaySound?.Invoke(AudioSoundEnums.Click);

            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StorePanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);
        }
    }
}
