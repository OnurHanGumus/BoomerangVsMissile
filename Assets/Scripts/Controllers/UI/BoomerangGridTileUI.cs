using System;
using Data.ValueObject;
using DG.Tweening;
using Enums;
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
        private int _priceLabelValue;
        private PriceLabel _priceLabel;
        private bool _hasPriceLabel;
        #endregion

        #endregion

        public int BoomerangId => _data.Id;
        internal BoomerangItemData BoundItem => _data;

        private void Awake()
        {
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
            _data = data;
            iconImage.sprite = data.Icon;
            iconImage.preserveAspect = true;
            nameText.text = data.Title;
        }

        internal void SetSelected(bool isSelected)
        {
            selectedBorder.SetActive(isSelected);
        }

        internal void UpdateAvailability(bool isEquipped, bool isOwned, bool isLockedByLevel, int unlockLevel)
        {
            equippedBadge.SetActive(isEquipped);
            // Lock overlay covers unowned as well as level-locked boomerangs.
            lockOverlay.SetActive(!isOwned);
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
                PriceLabel.Level => $"LV {labelValue}",
                PriceLabel.RewardedAd => "1 AD",
                PriceLabel.Owned => "OWNED",
                _ => labelValue > 0 ? labelValue.ToString() : "FREE"
            };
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
        }

        private void OnDestroy()
        {
            tileButton.onClick.RemoveListener(OnTileClicked);
        }
    }
}
