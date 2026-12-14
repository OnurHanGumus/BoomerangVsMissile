using System;
using Data.ValueObject;
using DG.Tweening;
using Enums;
using Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Controllers.UI
{
    public class BoomerangGridTileUI : MonoBehaviour
    {
        private enum PriceLabel
        {
            Coins,
            Level,
            RewardedAd,
            Owned
        }

        #region Self Variables

        #region Serialized Variables
        [Header("Weapon Identity")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private Button tileButton;

        [Header("State Indicators")]
        [SerializeField] private GameObject selectedBorder;
        [SerializeField] private GameObject equippedBadge;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private Image tileBackground;

        [Header("Visual Theme")]
        [SerializeField] private Color normalBorderColor = new Color(0.15f, 0.22f, 0.32f, 1f);
        [SerializeField] private Color selectedBorderColor = new Color(0.2f, 0.85f, 1f, 1f);
        [SerializeField] private Color unownedTileColor = new Color(0.08f, 0.1f, 0.15f, 0.85f);
        [SerializeField] private Color ownedTileColor = new Color(0.12f, 0.16f, 0.24f, 0.95f);
        [SerializeField] private Color lockedTileColor = new Color(0.04f, 0.05f, 0.08f, 0.95f);
        #endregion

        #region Private Variables
        private BoomerangItemData _data;
        private Action<int> _onSelectedCallback;
        private Sequence _punchSequence;
        private Tween _entranceTween;
        private CanvasGroup _lockCanvasGroup;
        private Transform _borderTransform;
        private Transform _badgeTransform;
        private Vector3 _borderScale;
        private Vector3 _badgeScale;
        private Tween _borderTween;
        private Tween _badgeTween;
        private Tween _unlockTween;
        private bool _isOwned;
        private bool _isEquipped;
        private bool _hasAvailability;
        private int _priceLabelValue;
        private PriceLabel _priceLabel;
        private bool _hasPriceLabel;
        private bool _isBound;
        #endregion

        #endregion

        public int BoomerangId => _data.Id;
        internal BoomerangItemData BoundItem => _data;
        internal bool IsBound => _isBound;

        private void Awake()
        {
            _lockCanvasGroup = lockOverlay.AddComponent<CanvasGroup>();
            _borderTransform = selectedBorder.transform;
            _badgeTransform = equippedBadge.transform;
            _borderScale = _borderTransform.localScale;
            _badgeScale = _badgeTransform.localScale;
            ButtonClickHaptics.Bind(tileButton);
            tileButton.onClick.AddListener(OnTileClicked);
        }

        internal void SetClickHandler(Action<int> onSelectedCallback)
        {
            _onSelectedCallback = onSelectedCallback;
        }

        internal void Bind(BoomerangItemData data)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem.currentSelectedGameObject == gameObject)
            {
                eventSystem.SetSelectedGameObject(null);
            }
            ResetMotion();
            ResetStateMotion();
            _hasPriceLabel = false;
            _isBound = true;
            _data = data;
            iconImage.sprite = data.Icon;
            iconImage.preserveAspect = true;
            nameText.text = L10n.BoomerangTitle(data.Id);
        }

        internal void RefreshLocalization()
        {
            nameText.text = L10n.BoomerangTitle(_data.Id);
            _hasPriceLabel = false;
        }

        internal void SetSelected(bool isSelected, bool animate = false)
        {
            if (selectedBorder.activeSelf == isSelected)
            {
                return;
            }

            _borderTween.Kill();
            _borderTransform.localScale = _borderScale;
            selectedBorder.SetActive(isSelected);
            if (isSelected && animate)
            {
                _borderTween = _borderTransform.DOPunchScale(_borderScale * 0.07f, 0.2f, 2, 0.5f)
                    .SetUpdate(true)
                    .OnKill(() => _borderTween = null);
            }
        }

        internal void UpdateAvailability(bool isEquipped, bool isOwned, bool isLockedByLevel, int unlockLevel,
            bool animateChanges)
        {
            bool animate = animateChanges && _hasAvailability;
            if (!_hasAvailability || _isOwned != isOwned)
            {
                UpdateLockOverlay(isOwned, animate);
            }

            if (!_hasAvailability || _isEquipped != isEquipped)
            {
                UpdateEquippedBadge(isEquipped, animate);
            }

            _isOwned = isOwned;
            _isEquipped = isEquipped;
            _hasAvailability = true;
            tileBackground.color = isLockedByLevel ? lockedTileColor : isOwned ? ownedTileColor : unownedTileColor;

            PriceLabel label = PriceLabel.Coins;
            int labelValue = _data.Price;
            if (isLockedByLevel)
            {
                label = PriceLabel.Level;
                labelValue = unlockLevel;
            }
            else if (_data.PurchaseMethod == BoomerangPurchaseMethod.RewardedAd)
            {
                label = isOwned ? PriceLabel.Owned : PriceLabel.RewardedAd;
                labelValue = 0;
            }

            if (_hasPriceLabel && _priceLabel == label && _priceLabelValue == labelValue)
            {
                return;
            }

            _hasPriceLabel = true;
            _priceLabel = label;
            _priceLabelValue = labelValue;
            priceText.text = label switch
            {
                PriceLabel.Level => L10n.UI("store.tile.level", labelValue),
                PriceLabel.RewardedAd => L10n.UI("store.tile.ad"),
                PriceLabel.Owned => L10n.UI("store.tile.owned"),
                _ => labelValue > 0 ? labelValue.ToString() : L10n.UI("store.tile.free")
            };
        }

        private void UpdateLockOverlay(bool isOwned, bool animate)
        {
            _unlockTween.Kill();
            _lockCanvasGroup.alpha = 1f;
            if (isOwned && animate)
            {
                _unlockTween = _lockCanvasGroup.DOFade(0f, 0.20f)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
                    .OnComplete(() => lockOverlay.SetActive(false))
                    .OnKill(() => _unlockTween = null);
                return;
            }

            // The overlay covers every unowned boomerang, including those locked by level.
            lockOverlay.SetActive(!isOwned);
        }

        private void UpdateEquippedBadge(bool isEquipped, bool animate)
        {
            _badgeTween.Kill();
            _badgeTransform.localScale = _badgeScale;
            equippedBadge.SetActive(isEquipped);
            if (isEquipped && animate)
            {
                _badgeTransform.localScale = _badgeScale * 0.78f;
                _badgeTween = _badgeTransform.DOScale(_badgeScale, 0.22f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true)
                    .OnKill(() => _badgeTween = null);
            }
        }

        internal void PlayEntrance(int index)
        {
            ResetMotion();
            transform.localScale = Vector3.one * 0.86f;
            _entranceTween = transform.DOScale(Vector3.one, 0.24f)
                .SetDelay(0.06f + index * 0.025f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
        }

        private void OnTileClicked()
        {
            // Punch scale feedback
            ResetMotion();
            _punchSequence = DOTween.Sequence();
            _punchSequence.Append(transform.DOPunchScale(Vector3.one * 0.08f, 0.15f, 6, 1f));
            _punchSequence.SetUpdate(true);

            _onSelectedCallback(_data.Id);
        }

        private void ResetMotion()
        {
            _entranceTween?.Kill();
            _entranceTween = null;
            _punchSequence?.Kill();
            _punchSequence = null;
            transform.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            ResetMotion();
            ResetStateMotion();
        }

        private void ResetStateMotion()
        {
            _borderTween.Kill();
            _badgeTween.Kill();
            _unlockTween.Kill();
            _borderTransform.localScale = _borderScale;
            _badgeTransform.localScale = _badgeScale;
            _lockCanvasGroup.alpha = 1f;
            _hasAvailability = false;
        }

        private void OnDestroy()
        {
            tileButton.onClick.RemoveListener(OnTileClicked);
        }
    }
}
