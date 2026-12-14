using Controllers;
using Enums;
using Localization;
using Signals;
using UnityEngine;
using UnityEngine.UI;
using Data.UnityObject;
using Data.ValueObject;

using Controllers.UI;

namespace Managers
{
    public class UIManager : MonoBehaviour
    {
        #region Self Variables

        #region Serialized Variables

        [SerializeField] private UIPanelActivenessController uiPanelController;
        [SerializeField] private LevelPanelController levelPanelController;
        [SerializeField] private ComboPanelController comboPanelController;
        [SerializeField] private ChargeSliderController chargeSliderController;
        [SerializeField] private ApprovalPanelController approvalPanelController;
        [SerializeField] private RewardBuffUIController rewardBuffUIController;
        [SerializeField] private EnergyPanelController energyPanelController;
        [SerializeField] private FortuneWheelPanelController fortuneWheelPanelController;
        [SerializeField] private StartPanelController startPanelController;
        [SerializeField] private WinPanelController winPanelController;

        #endregion
        #region Private Variables
        private const int StartEnergyCost = 1;
        private UIData _data;
        private ThrowBonusFeedback _throwBonusFeedback;
        private bool _isStorePanelOpened = false;
        private bool _isGameActive = false;

        #endregion
        #endregion

        #region Event Subscriptions
        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                ButtonClickHaptics.Bind(button);
            }

            _data = GetData();
            _throwBonusFeedback = Instantiate(Resources.Load<ThrowBonusFeedback>(ThrowBonusFeedback.ResourcePath),
                levelPanelController.transform.parent, false);
            if (chargeSliderController == null)
            {
                chargeSliderController = FindFirstObjectByType<ChargeSliderController>();
                if (chargeSliderController == null)
                {
                    GameObject chargeObj = new GameObject("ChargeSliderController");
                    chargeSliderController = chargeObj.AddComponent<ChargeSliderController>();
                }
            }

            if (rewardBuffUIController == null)
            {
                rewardBuffUIController = FindFirstObjectByType<RewardBuffUIController>();
                if (rewardBuffUIController == null)
                {
                    Transform hudParent = levelPanelController != null ? levelPanelController.transform : transform;
                    GameObject rewardHudObj = new GameObject("RewardBuffHUD", typeof(RectTransform));
                    rewardHudObj.transform.SetParent(hudParent, false);
                    rewardBuffUIController = rewardHudObj.AddComponent<RewardBuffUIController>();
                }
            }

            if (comboPanelController == null)
            {
                comboPanelController = FindFirstObjectByType<ComboPanelController>();
            }

            if (energyPanelController == null)
            {
                energyPanelController = FindFirstObjectByType<EnergyPanelController>();
            }

            if (fortuneWheelPanelController == null)
            {
                fortuneWheelPanelController = FindFirstObjectByType<FortuneWheelPanelController>();
            }

            if (startPanelController == null)
            {
                startPanelController = FindFirstObjectByType<StartPanelController>();
                if (startPanelController == null)
                {
                    GameObject startPanelObj = GameObject.Find("StartPanel");
                    if (startPanelObj != null)
                    {
                        startPanelController = startPanelObj.AddComponent<StartPanelController>();
                    }
                }
            }
        }

        private UIData GetData() => Resources.Load<CD_UI>("Data/CD_UI").Data;

        private void SubscribeEvents()
        {
            ScoreSignals.Instance.onThrowBonusGranted += _throwBonusFeedback.Show;
            CoreGameSignals.Instance.onRestartLevel += _throwBonusFeedback.Hide;
            UISignals.Instance.onOpenPanel += OnOpenPanel;
            UISignals.Instance.onClosePanel += OnClosePanel;
            UISignals.Instance.onSetChangedText += levelPanelController.OnScoreUpdateText;
            CoreGameSignals.Instance.onPlay += OnPlay;
            CoreGameSignals.Instance.onLevelFailed += OnLevelFailed;
            CoreGameSignals.Instance.onLevelSuccessful += OnLevelSuccessful;
            if (levelPanelController != null)
            {
                CoreGameSignals.Instance.onRestartLevel += levelPanelController.OnRestartLevel;
            }
            if (comboPanelController != null)
            {
                CoreGameSignals.Instance.onRestartLevel += comboPanelController.OnRestartLevel;
                BoomerangSignals.Instance.onCombo += comboPanelController.OnCombo;
            }
        }

        private void UnsubscribeEvents()
        {
            ScoreSignals.Instance.onThrowBonusGranted -= _throwBonusFeedback.Show;
            CoreGameSignals.Instance.onRestartLevel -= _throwBonusFeedback.Hide;
            if (UISignals.Instance != null)
            {
                UISignals.Instance.onOpenPanel -= OnOpenPanel;
                UISignals.Instance.onClosePanel -= OnClosePanel;
                if (levelPanelController != null)
                {
                    UISignals.Instance.onSetChangedText -= levelPanelController.OnScoreUpdateText;
                }
            }

            if (CoreGameSignals.Instance != null)
            {
                CoreGameSignals.Instance.onPlay -= OnPlay;
                CoreGameSignals.Instance.onLevelFailed -= OnLevelFailed;
                CoreGameSignals.Instance.onLevelSuccessful -= OnLevelSuccessful;
                if (levelPanelController != null)
                {
                    CoreGameSignals.Instance.onRestartLevel -= levelPanelController.OnRestartLevel;
                }
                if (comboPanelController != null)
                {
                    CoreGameSignals.Instance.onRestartLevel -= comboPanelController.OnRestartLevel;
                }
            }

            if (BoomerangSignals.Instance != null && comboPanelController != null)
            {
                BoomerangSignals.Instance.onCombo -= comboPanelController.OnCombo;
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        #endregion

        private void OnOpenPanel(UIPanels panelParam)
        {
            uiPanelController.OpenMenu(panelParam);
        }

        private void OnClosePanel(UIPanels panelParam)
        {
            uiPanelController.CloseMenu(panelParam);
        }

        private void OnPlay()
        {
            _throwBonusFeedback.SetResultsVisible(false);
            _isGameActive = true;
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StartPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.LevelPanel);
        }

        private void OnLevelFailed()
        {
            _throwBonusFeedback.SetResultsVisible(true);
            _isGameActive = false;
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.ApprovalPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.LevelPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.FailPanel);
            //gameOverPanelController.ShowThePanel();
        }

        private void OnLevelSuccessful()
        {
            _throwBonusFeedback.SetResultsVisible(true);
            _isGameActive = false;
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.ApprovalPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.LevelPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.WinPanel);
        }

        public int GetStartEnergyCost() => EnergySignals.Instance.onIsStartFree() ? 0 : StartEnergyCost;

        public void Play() => TryPlay();

        public bool TryPlay()
        {
            if (_isGameActive)
            {
                return false;
            }

            if (EnergySignals.Instance != null && !EnergySignals.Instance.onTryConsumeEnergy(StartEnergyCost))
            {
                return false;
            }

            CoreGameSignals.Instance.onPlay?.Invoke();
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StorePanel);
            _isStorePanelOpened = false;
            return true;
        }

        public void NextLevel()
        {
            _isGameActive = false;
            CoreGameSignals.Instance.onNextLevel?.Invoke();
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.WinPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);
        }

        public void RestartLevel()
        {
            if (_isGameActive)
            {
                RestartButton();
                return;
            }

            ExecuteRestartLevel();
        }

        public void RestartButton()
        {
            Time.timeScale = 0f;
            InputSignals.Instance.onDisableInput?.Invoke();
            UISignals.Instance.onOpenApprovalPanel?.Invoke(
                L10n.UI("common.are_you_sure"),
                ConfirmRestartLevel,
                CancelRestartLevel);
        }

        public void ConfirmRestartLevel()
        {
            InputSignals.Instance.onEnableInput?.Invoke();
            ExecuteRestartLevel();
        }

        public void CancelRestartLevel()
        {
            Time.timeScale = 1f;
            InputSignals.Instance.onEnableInput?.Invoke();
        }

        private void ExecuteRestartLevel()
        {
            _isGameActive = false;
            CoreGameSignals.Instance.onRestartLevel?.Invoke();

            if (comboPanelController != null && comboPanelController.IsVisible)
            {
                comboPanelController.CloseComboPanel();
            }

            UISignals.Instance.onClosePanel?.Invoke(UIPanels.ApprovalPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.FailPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.LevelPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);
        }

        public void OptionsButton()
        {
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.OptionsPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StartPanel);
            //Debug.Log("Clicked");
        }

        public void StoreButton()
        {
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StorePanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StartPanel);
            _isStorePanelOpened = true;
        }

        public void CloseStoreButton()
        {
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StorePanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);
            _isStorePanelOpened = false;
        }

        public void FortuneWheelButton()
        {
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.FortuneWheelPanel);
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.StartPanel);
        }

        public void CloseFortuneWheelButton()
        {
            UISignals.Instance.onClosePanel?.Invoke(UIPanels.FortuneWheelPanel);
            UISignals.Instance.onOpenPanel?.Invoke(UIPanels.StartPanel);
        }
    }
}
