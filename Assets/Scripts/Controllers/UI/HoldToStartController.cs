using DG.Tweening;
using Enums;
using Localization;
using Managers;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;

namespace Controllers.UI
{
    public class HoldToStartController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        #region Self Variables

        #region Serialized Variables
        [SerializeField] private UIManager uiManager;
        [SerializeField] private CanvasGroup startPanel;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private GameObject progressBar;
        [SerializeField] private RectTransform progressFill;
        [SerializeField, Min(0.1f)] private float holdDuration = 0.5f;
        #endregion

        #region Private Variables
        private const string HoldLabelKey = "start.hold_to_start";
        private const string QuickTapLabelKey = "start.keep_holding";
        private const float QuickTapDuration = 0.25f;
        private const float HintDuration = 0.9f;
        private const float PressScale = 0.94f;
        private const float PressDuration = 0.08f;
        private const float ReleaseDuration = 0.14f;
        private const float CollapseDuration = 0.12f;
        private const float CollapsedTrackHeight = 0.16f;
        private const float LineHoldDuration = 0.06f;

        private PointerEventData _heldPointer;
        private BaseInputModule _inputModule;
        private double _holdStartedAt;
        private double _hintUntil;
        private string _costLabel = string.Empty;
        private UISignals _uiSignals;
        private LocalizationSignals _localizationSignals;
        private RectTransform _prompt;
        private RectTransform _progressTrack;
        private Vector3 _promptRestScale;
        private Vector3 _trackRestScale;
        private Tween _promptTween;
        private Sequence _confirmationSequence;
        #endregion

        #endregion

        private void Awake()
        {
            _progressTrack = (RectTransform)progressBar.transform;
            _prompt = (RectTransform)_progressTrack.parent;
            _promptRestScale = _prompt.localScale;
            _trackRestScale = _progressTrack.localScale;
        }

        private void Start() => RefreshCost();

        #region Event Subscription
        private void OnEnable()
        {
            _uiSignals = UISignals.Instance;
            _localizationSignals = LocalizationSignals.Instance;
            _uiSignals.onOpenPanel += OnPanelOpened;
            _uiSignals.onClosePanel += OnPanelClosed;
            _localizationSignals.onLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            _uiSignals.onOpenPanel -= OnPanelOpened;
            _uiSignals.onClosePanel -= OnPanelClosed;
            _localizationSignals.onLocaleChanged -= OnLocaleChanged;
            ResetHold();
        }
        #endregion

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!isActiveAndEnabled || !startPanel.interactable || _heldPointer != null ||
                eventData.button != PointerEventData.InputButton.Left ||
                eventData.pointerCurrentRaycast.gameObject != gameObject)
            {
                return;
            }

            ClearHold();
            _heldPointer = eventData;
            _inputModule = eventData.currentInputModule;
            _holdStartedAt = Time.unscaledTimeAsDouble;
            progressBar.SetActive(true);
            AnimatePrompt(_promptRestScale * PressScale, PressDuration);
            PitchSignals.Instance.onPlayPitch(PitchEnums.StartHold);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_heldPointer?.pointerId != eventData.pointerId)
            {
                return;
            }

            bool isQuickTap = Time.unscaledTimeAsDouble - _holdStartedAt < QuickTapDuration &&
                              eventData.pointerCurrentRaycast.gameObject == gameObject;
            ReleaseHold();
            if (isQuickTap)
            {
                label.text = L10n.UI(QuickTapLabelKey) + _costLabel;
                _hintUntil = Time.unscaledTimeAsDouble + HintDuration;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_heldPointer?.pointerId == eventData.pointerId)
            {
                ReleaseHold();
            }
        }

        private void LateUpdate()
        {
            double now = Time.unscaledTimeAsDouble;
            if (_heldPointer == null)
            {
                if (_hintUntil > 0 && now >= _hintUntil)
                {
                    ResetHold();
                }
                return;
            }

            // The EventSystem has processed pointer exits and releases before LateUpdate.
            if (!startPanel.interactable || !startPanel.blocksRaycasts || !_inputModule.isActiveAndEnabled ||
                _heldPointer.pointerCurrentRaycast.gameObject != gameObject ||
                !IsPointerPressed(_inputModule.input, _heldPointer.pointerId))
            {
                ReleaseHold();
                return;
            }

            float progress = Mathf.Clamp01((float)(now - _holdStartedAt) / holdDuration);
            SetProgress(progress);
            if (progress < 1f)
            {
                return;
            }

            ConfirmHold();
        }

        private void ConfirmHold()
        {
            _heldPointer = null;
            if (uiManager.TryPlay())
            {
                AnimateConfirmation();
                PitchSignals.Instance.onPlayPitch(PitchEnums.StartConfirmed);
            }
            else
            {
                AudioSignals.Instance.onPlaySound(AudioSoundEnums.Declined);
                PitchSignals.Instance.onPlayPitch(PitchEnums.Declined);
                ReleaseHold();
            }
        }

        private static bool IsPointerPressed(BaseInput input, int pointerId)
        {
            if (pointerId == PointerInputModule.kMouseLeftId)
            {
                return input.GetMouseButton(0);
            }

            for (int i = 0; i < input.touchCount; i++)
            {
                Touch touch = input.GetTouch(i);
                if (touch.fingerId == pointerId)
                {
                    return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                }
            }

            return false;
        }

        private void OnPanelOpened(UIPanels panel)
        {
            if (panel == UIPanels.StartPanel)
            {
                RefreshCost();
            }
            else if (_heldPointer != null || _hintUntil > 0)
            {
                ResetHold();
            }
        }

        private void OnPanelClosed(UIPanels panel)
        {
            if (panel == UIPanels.StartPanel && (_heldPointer != null || _hintUntil > 0))
            {
                ResetHold();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                ResetHold();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetHold();
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            RefreshCost();
        }

        private void RefreshCost()
        {
            int cost = uiManager.GetStartEnergyCost();
            string costText = cost > 0 ? L10n.UI("start.cost_energy", cost) : L10n.UI("start.cost_free");
            _costLabel = $"\n<size=60%>{costText}</size>";
            ResetHold();
        }

        private void ResetHold()
        {
            _promptTween.Kill();
            _confirmationSequence.Kill();
            RestorePrompt();
        }

        private void ReleaseHold()
        {
            ClearHold();
            AnimatePrompt(_promptRestScale, ReleaseDuration);
        }

        private void AnimatePrompt(Vector3 targetScale, float duration)
        {
            _promptTween.Kill();
            _promptTween = _prompt.DOScale(targetScale, duration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnKill(() => _promptTween = null);
        }

        private void AnimateConfirmation()
        {
            _promptTween.Kill();
            _confirmationSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(_progressTrack.DOScaleY(_trackRestScale.y * CollapsedTrackHeight, CollapseDuration)
                    .SetEase(Ease.OutCubic))
                .AppendInterval(LineHoldDuration)
                .OnComplete(RestorePrompt)
                .OnKill(() => _confirmationSequence = null);
        }

        private void RestorePrompt()
        {
            ClearHold();
            _prompt.localScale = _promptRestScale;
            _progressTrack.localScale = _trackRestScale;
        }

        private void ClearHold()
        {
            _heldPointer = null;
            _hintUntil = 0;
            progressBar.SetActive(false);
            SetProgress(0f);
            label.text = L10n.UI(HoldLabelKey) + _costLabel;
        }

        private void SetProgress(float progress)
        {
            progressFill.anchorMax = new Vector2(progress, 1f);
        }
    }
}
