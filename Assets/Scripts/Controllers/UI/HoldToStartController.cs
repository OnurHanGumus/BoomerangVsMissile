using Enums;
using Managers;
using Signals;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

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
        private const string HoldLabel = "Hold to start";
        private const string QuickTapLabel = "Keep holding to start";
        private const float QuickTapDuration = 0.25f;
        private const float HintDuration = 0.9f;

        private PointerEventData _heldPointer;
        private BaseInputModule _inputModule;
        private double _holdStartedAt;
        private double _hintUntil;
        private string _costLabel = string.Empty;
        private UISignals _uiSignals;
        #endregion

        #endregion

        private void Start() => RefreshCost();

        #region Event Subscription
        private void OnEnable()
        {
            _uiSignals = UISignals.Instance;
            _uiSignals.onOpenPanel += OnPanelOpened;
            _uiSignals.onClosePanel += OnPanelClosed;
        }

        private void OnDisable()
        {
            _uiSignals.onOpenPanel -= OnPanelOpened;
            _uiSignals.onClosePanel -= OnPanelClosed;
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

            ResetHold();
            _heldPointer = eventData;
            _inputModule = eventData.currentInputModule;
            _holdStartedAt = Time.unscaledTimeAsDouble;
            progressBar.SetActive(true);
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
            ResetHold();
            if (isQuickTap)
            {
                label.text = QuickTapLabel + _costLabel;
                _hintUntil = Time.unscaledTimeAsDouble + HintDuration;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_heldPointer?.pointerId == eventData.pointerId)
            {
                ResetHold();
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
                ResetHold();
                return;
            }

            float progress = Mathf.Clamp01((float)(now - _holdStartedAt) / holdDuration);
            SetProgress(progress);
            if (progress < 1f)
            {
                return;
            }

            _heldPointer = null;
            if (uiManager.TryPlay())
            {
                PitchSignals.Instance.onPlayPitch(PitchEnums.StartConfirmed);
            }
            else
            {
                ResetHold();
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

        private void RefreshCost()
        {
            int cost = uiManager.GetStartEnergyCost();
            _costLabel = cost > 0 ? $"\n<size=60%>{cost} energy</size>" : "\n<size=60%>Free start</size>";
            ResetHold();
        }

        private void ResetHold()
        {
            _heldPointer = null;
            _hintUntil = 0;
            progressBar.SetActive(false);
            SetProgress(0f);
            label.text = HoldLabel + _costLabel;
        }

        private void SetProgress(float progress)
        {
            progressFill.anchorMax = new Vector2(progress, 1f);
        }
    }
}
