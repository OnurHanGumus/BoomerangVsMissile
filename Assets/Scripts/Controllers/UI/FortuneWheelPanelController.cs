using System;
using System.Collections;
using System.Collections.Generic;
using Data.UnityObject;
using Data.ValueObject;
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
    public class FortuneWheelPanelController : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        public CanvasGroup PanelCanvasGroup => canvasGroup;
        public bool IsSpinning => _isSpinning;
        public bool IsAvailable => GetRemainingCooldownSeconds() <= 0L;
        #endregion

        #region Serialized Variables
        [Header("Canvas & Container")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform dialogContainer;

        [Header("Wheel & Pointer")]
        [SerializeField] private RectTransform wheelTransform;
        [SerializeField] private Image wheelImage;
        [SerializeField] private Image pointerImage;
        [SerializeField] private float sectorRadius = 170f;

        [Header("Sector Prefabs Setup")]
        [SerializeField] private FortuneWheelSectorUI coinSectorPrefab;
        [SerializeField] private FortuneWheelSectorUI lifeSectorPrefab;
        [SerializeField] private Transform sectorContainer;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite lifeSprite;
        [SerializeField] private TMP_FontAsset fontAsset;

        [Header("Slice Text Colors")]
        [Tooltip("Text color on blue slices (Even indices: 0, 2, 4, 6, 8).")]
        [SerializeField] private Color blueSliceTextColor = Color.white;
        [Tooltip("Text color on white slices (Odd indices: 1, 3, 5, 7, 9) - hex #6FC1F8.")]
        [SerializeField] private Color whiteSliceTextColor = new Color(0.4352941f, 0.7568628f, 0.972549f, 1f);

        [Header("Buttons & Texts")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Image spinButtonImage;
        [SerializeField] private TextMeshProUGUI spinButtonText;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;

        [Header("Spin Button Semantic Sprites")]
        [SerializeField] private Sprite spinAvailableSprite;
        [SerializeField] private Sprite spinActiveSprite;
        [SerializeField] private Sprite spinCooldownSprite;

        [Header("Data (Optional Override)")]
        [SerializeField] private CD_FortuneWheel fortuneWheelConfig;
        #endregion

        #region Private Variables
        private FortuneWheelData _data;
        private bool _isSpinning;
        private bool _isResultPending;
        private int _pendingPrizeSectorIndex = -1;
        private int _pendingPrizeAmount;
        private int _coinMultiplier = 1;
        private long _lastSpinUtcTicks;
        private float _currentWheelAngle;
        private List<FortuneWheelSectorUI> _spawnedSectors = new List<FortuneWheelSectorUI>();
        private Coroutine _spinCoroutine;
        private float _cooldownUpdateTimer;
        private Tween _pointerFlickTween;
        private bool _hasPointerFlickTween;
        private UISignals _uiSignals;
        private LocalizationSignals _localizationSignals;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Start()
        {
            RegisterToUIPanelController();
            EnsureSectorsBuilt();
            UpdateUIState();
        }

        private void Init()
        {
            _data = GetData();
            LoadLastSpinTime();
            BindButtons();
            LoadDefaultSpritesIfMissing();
        }

        private FortuneWheelData GetData()
        {
            if (fortuneWheelConfig != null && fortuneWheelConfig.Data != null)
            {
                return fortuneWheelConfig.Data;
            }

            CD_FortuneWheel loaded = Resources.Load<CD_FortuneWheel>("Data/CD_FortuneWheel");
            if (loaded != null && loaded.Data != null)
            {
                fortuneWheelConfig = loaded;
                return loaded.Data;
            }

            return new FortuneWheelData();
        }

        private void LoadDefaultSpritesIfMissing()
        {
            if (coinSprite == null)
            {
                coinSprite = Resources.Load<Sprite>("Art/Sprites/Icons/Icon_Money_Coin");
            }

            if (lifeSprite == null)
            {
                lifeSprite = Resources.Load<Sprite>("Art/Sprites/Icons/Hearth_icon");
            }

            if (wheelImage != null && wheelImage.sprite == null)
            {
                wheelImage.sprite = Resources.Load<Sprite>("Art/Sprites/Fortune Wheel");
            }

            if (pointerImage != null && pointerImage.sprite == null)
            {
                pointerImage.sprite = Resources.Load<Sprite>("Art/Sprites/Icons/Fortunewheel_pointer");
            }

            if (fontAsset == null)
            {
                fontAsset = L10n.GetCurrentFont();
            }

            if (coinSectorPrefab == null)
            {
                coinSectorPrefab = Resources.Load<FortuneWheelSectorUI>("Prefabs/FortuneWheelSector_Coin");
            }

            if (lifeSectorPrefab == null)
            {
                lifeSectorPrefab = Resources.Load<FortuneWheelSectorUI>("Prefabs/FortuneWheelSector_Life");
            }
        }

        private void BindButtons()
        {
            if (spinButton != null)
            {
                ButtonClickHaptics.Bind(spinButton);
                spinButton.onClick.RemoveListener(OnSpinButtonClicked);
                spinButton.onClick.AddListener(OnSpinButtonClicked);
            }

            if (closeButton != null)
            {
                ButtonClickHaptics.Bind(closeButton);
                closeButton.onClick.RemoveListener(OnCloseButtonClicked);
                closeButton.onClick.AddListener(OnCloseButtonClicked);
            }
        }

        private void RegisterToUIPanelController()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            UIPanelActivenessController panelController = FindFirstObjectByType<UIPanelActivenessController>();
            if (panelController != null && canvasGroup != null)
            {
                panelController.RegisterPanel(UIPanels.FortuneWheelPanel, canvasGroup);
            }
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            _uiSignals = UISignals.Instance;
            _uiSignals.onOpenPanel += OnOpenPanel;
            if (FortuneWheelSignals.Instance != null)
            {
                FortuneWheelSignals.Instance.onOpenFortuneWheel += OpenPanel;
                FortuneWheelSignals.Instance.onCloseFortuneWheel += ClosePanel;
                FortuneWheelSignals.Instance.onGetIsDailyWheelAvailable += OnGetIsDailyWheelAvailable;
                FortuneWheelSignals.Instance.onGetRemainingCooldownSeconds += GetRemainingCooldownSeconds;
            }
            _localizationSignals = LocalizationSignals.Instance;
            _localizationSignals.onLocaleChanged += OnLocaleChanged;
        }

        private void UnsubscribeEvents()
        {
            _uiSignals.onOpenPanel -= OnOpenPanel;
            if (FortuneWheelSignals.Instance != null)
            {
                FortuneWheelSignals.Instance.onOpenFortuneWheel -= OpenPanel;
                FortuneWheelSignals.Instance.onCloseFortuneWheel -= ClosePanel;
                FortuneWheelSignals.Instance.onGetIsDailyWheelAvailable -= OnGetIsDailyWheelAvailable;
                FortuneWheelSignals.Instance.onGetRemainingCooldownSeconds -= GetRemainingCooldownSeconds;
            }
            _localizationSignals.onLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            UpdateUIState();
        }

        private void OnDestroy()
        {
            if (_hasPointerFlickTween)
            {
                _pointerFlickTween.Kill();
                _hasPointerFlickTween = false;
            }
            UnsubscribeEvents();
        }
        #endregion

        private void Update()
        {
            if (_isSpinning)
            {
                return;
            }

            _cooldownUpdateTimer += Time.unscaledDeltaTime;
            if (_cooldownUpdateTimer >= 1f)
            {
                _cooldownUpdateTimer = 0f;
                UpdateUIState();
            }
        }

        #region UI Layout & Procedural Sectors
        private void EnsureSectorsBuilt()
        {
            if (_data == null || _data.Sectors == null || _data.Sectors.Count == 0)
            {
                return;
            }

            Transform container = sectorContainer != null ? sectorContainer : (wheelTransform != null ? wheelTransform : transform);

            if (_spawnedSectors.Count == _data.Sectors.Count)
            {
                return;
            }

            foreach (var item in _spawnedSectors)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }
            _spawnedSectors.Clear();

            int count = _data.Sectors.Count;
            float degreesPerSector = 360f / count;

            for (int i = 0; i < count; i++)
            {
                FortuneWheelSectorData sectorData = _data.Sectors[i];
                float angleClockwise = i * degreesPerSector;
                float angleRad = angleClockwise * Mathf.Deg2Rad;

                Vector2 sectorPosition = new Vector2(
                    Mathf.Sin(angleRad) * sectorRadius,
                    Mathf.Cos(angleRad) * sectorRadius
                );

                // Alternating slices: Even indices (0, 2, 4, 6, 8) are Blue; Odd indices (1, 3, 5, 7, 9) are White
                bool isWhiteSlice = (i % 2) != 0;
                Color sliceTextColor = isWhiteSlice ? whiteSliceTextColor : blueSliceTextColor;

                FortuneWheelSectorUI prefabToUse = sectorData.PrizeType == FortuneWheelPrizeType.Coin
                    ? coinSectorPrefab
                    : lifeSectorPrefab;

                if (prefabToUse == null)
                {
                    prefabToUse = coinSectorPrefab != null ? coinSectorPrefab : lifeSectorPrefab;
                }

                GameObject sectorObj;
                if (prefabToUse != null)
                {
                    sectorObj = Instantiate(prefabToUse.gameObject, container);
                }
                else
                {
                    sectorObj = CreateDefaultSectorGameObject(container, i, sliceTextColor);
                }

                RectTransform rect = sectorObj.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchoredPosition = sectorPosition;
                    // Rotate sector text/icon outward along its radial angle
                    rect.localEulerAngles = new Vector3(0f, 0f, -angleClockwise);
                }

                FortuneWheelSectorUI sectorUI = sectorObj.GetComponent<FortuneWheelSectorUI>();
                if (sectorUI != null)
                {
                    sectorUI.Setup(sectorData, coinSprite, lifeSprite, sliceTextColor, _coinMultiplier);
                    _spawnedSectors.Add(sectorUI);
                }
            }
        }

        private GameObject CreateDefaultSectorGameObject(Transform parent, int index, Color textColor)
        {
            GameObject obj = new GameObject($"Sector_{index}", typeof(RectTransform), typeof(FortuneWheelSectorUI));
            obj.transform.SetParent(parent, false);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(75, 75);

            // Icon child
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(obj.transform, false);
            RectTransform iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchoredPosition = new Vector2(0, 12);
            iconRect.sizeDelta = new Vector2(34, 34);

            // Amount child
            GameObject textObj = new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(obj.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchoredPosition = new Vector2(0, -18);
            textRect.sizeDelta = new Vector2(70, 24);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.font = L10n.GetCurrentFont();
            LocalizedFontAsset localizedFont = textObj.AddComponent<LocalizedFontAsset>();
            localizedFont.AssetReference = new UnityEngine.Localization.LocalizedTmpFont
            {
                TableReference = LocalizationTables.UIFonts,
                TableEntryReference = LocalizationTables.PrimaryFontKey
            };
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 17;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineColor = new Color32(10, 25, 55, 240);
            tmp.outlineWidth = 0.22f;

            FortuneWheelSectorUI sectorUI = obj.GetComponent<FortuneWheelSectorUI>();
            var iconField = typeof(FortuneWheelSectorUI).GetField("iconImage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (iconField != null) iconField.SetValue(sectorUI, iconObj.GetComponent<Image>());

            var textField = typeof(FortuneWheelSectorUI).GetField("amountText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (textField != null) textField.SetValue(sectorUI, tmp);

            return obj;
        }
        #endregion

        #region Open & Close Panel
        private void OnOpenPanel(UIPanels panel)
        {
            if (panel != UIPanels.FortuneWheelPanel || _isSpinning || _isResultPending)
            {
                return;
            }

            RefreshCoinPrizes();
            EnsureSectorsBuilt();
            UpdateUIState();
        }

        private void RefreshCoinPrizes()
        {
            BoomerangTierEnums tier = BoomerangTierEnums.Tier1;
            while (tier < BoomerangTierEnums.Tier10 && BoomerangSignals.Instance.onIsTierUnlocked(tier + 1))
            {
                tier++;
            }

            int multiplier = _data.CoinMultipliers.GetMultiplier(tier);
            if (multiplier == _coinMultiplier)
            {
                return;
            }

            _coinMultiplier = multiplier;
            foreach (FortuneWheelSectorUI sector in _spawnedSectors)
            {
                sector.SetCoinMultiplier(multiplier);
            }
        }

        public void OpenPanel()
        {
            if (dialogContainer != null)
            {
                dialogContainer.DOKill();
                dialogContainer.localScale = Vector3.one * 0.85f;
                dialogContainer.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            _uiSignals.onOpenPanel?.Invoke(UIPanels.FortuneWheelPanel);
        }

        public void ClosePanel()
        {
            if (_isSpinning)
            {
                return;
            }

            if (_isResultPending)
            {
                AcknowledgeResult();
            }

            _uiSignals.onClosePanel?.Invoke(UIPanels.FortuneWheelPanel);
            _uiSignals.onOpenPanel?.Invoke(UIPanels.StartPanel);
        }

        private void OnCloseButtonClicked()
        {
            ClosePanel();
        }
        #endregion

        #region Spin & Reward Logic
        public void OnSpinButtonClicked()
        {
            if (_isSpinning)
            {
                return;
            }

            if (_isResultPending)
            {
                AcknowledgeResult();
                UpdateUIState();
                return;
            }

            if (!IsAvailable)
            {
                return;
            }

            StartSpin();
        }

        public void StartSpin()
        {
            if (_isSpinning || _isResultPending || !IsAvailable)
            {
                return;
            }

            RefreshCoinPrizes();
            int targetSector = PickWeightedSector();
            _pendingPrizeSectorIndex = targetSector;
            _pendingPrizeAmount = _data.Sectors[targetSector].GetPrizeAmount(_coinMultiplier);
            _isSpinning = true;

            if (closeButton != null)
            {
                closeButton.interactable = false;
                closeButton.gameObject.SetActive(false);
            }

            if (spinButton != null)
            {
                spinButton.interactable = false;
            }

            if (spinButtonText != null)
            {
                spinButtonText.text = L10n.UI("wheel.spinning");
            }

            spinButtonImage.sprite = spinActiveSprite;
            spinButtonImage.color = Color.white;

            if (resultText != null)
            {
                resultText.text = "";
            }

            FortuneWheelSignals.Instance.onWheelSpinStarted?.Invoke();

            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }
            _spinCoroutine = StartCoroutine(SpinRoutine(targetSector));
        }

        private IEnumerator SpinRoutine(int targetSector)
        {
            int sectorCount = _data.Sectors.Count;
            float degreesPerSector = 360f / sectorCount;

            // Angular jitter to land naturally inside the wedge without touching edge lines
            float jitter = UnityEngine.Random.Range(-Mathf.Abs(_data.JitterDegrees), Mathf.Abs(_data.JitterDegrees));
            int fullSpins = UnityEngine.Random.Range(Mathf.Max(3, _data.MinFullSpins), Mathf.Max(_data.MinFullSpins, _data.MaxFullSpins) + 1);

            // Clockwise rotation target matching AdamAsmaca formula
            float baseTargetClockwise = ((360f - (targetSector * degreesPerSector)) % 360f) + jitter;

            // In Unity RectTransform, clockwise rotation decreases Z angle (negative)
            float startAngleZ = wheelTransform != null ? wheelTransform.localEulerAngles.z : 0f;
            float normalizedCurrent = (360f - (startAngleZ % 360f)) % 360f;

            float deltaClockwise = baseTargetClockwise - normalizedCurrent;
            if (deltaClockwise < 0f)
            {
                deltaClockwise += 360f;
            }

            float totalClockwiseRotation = (fullSpins * 360f) + deltaClockwise;
            float duration = Mathf.Max(2f, _data.SpinDuration);

            float elapsed = 0f;
            int lastSectorTick = -1;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Decelerate cubic ease curve (same response as Android DecelerateInterpolator)
                float easeOut = 1f - Mathf.Pow(1f - t, 2.5f);
                float currentClockwise = easeOut * totalClockwiseRotation;

                float currentZ = startAngleZ - currentClockwise;
                if (wheelTransform != null)
                {
                    wheelTransform.localEulerAngles = new Vector3(0f, 0f, currentZ);
                }

                // Sector boundary tick audio, haptics, and tactile pointer flick
                int currentSectorUnderPointer = Mathf.FloorToInt(((currentClockwise + (degreesPerSector * 0.5f)) / degreesPerSector)) % sectorCount;
                if (currentSectorUnderPointer != lastSectorTick)
                {
                    lastSectorTick = currentSectorUnderPointer;
                    AudioSignals.Instance.onPlaySound?.Invoke(AudioSoundEnums.Click);
                    PitchSignals.Instance.onPlayPitch?.Invoke(PitchEnums.Click);
                    //TriggerPointerFlick();
                }

                yield return null;
            }

            // Snap accurately to final target angle
            float finalZ = startAngleZ - totalClockwiseRotation;
            if (wheelTransform != null)
            {
                wheelTransform.localEulerAngles = new Vector3(0f, 0f, finalZ);
            }

            OnSpinEnded(targetSector);
        }

        private void TriggerPointerFlick()
        {
            if (_hasPointerFlickTween)
            {
                _pointerFlickTween.Kill();
                _hasPointerFlickTween = false;
            }

            RectTransform pointerRect = pointerImage.rectTransform;
            pointerRect.localEulerAngles = new Vector3(0f, 0f, -22f);
            _pointerFlickTween = pointerRect
                .DOLocalRotate(Vector3.zero, 0.14f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
            _hasPointerFlickTween = true;
        }

        private void OnSpinEnded(int wonSectorIndex)
        {
            if (!_isSpinning) return;

            // The balance and cooldown must be saved together before the result is visible.
            GrantDailyPrize(wonSectorIndex);
            _isSpinning = false;
            _isResultPending = true;
            FortuneWheelSignals.Instance.onDailyWheelCooldownChanged();

            // Victory Haptics
            PitchSignals.Instance.onPlayPitch?.Invoke(PitchEnums.Win);

            // Re-enable close button
            if (closeButton != null)
            {
                closeButton.gameObject.SetActive(true);
                closeButton.interactable = true;
            }

            // Display congratulatory prize result
            UpdateUIState();
            if (resultText != null)
            {
                resultText.transform.DOKill();
                resultText.transform.localScale = Vector3.one * 0.7f;
                resultText.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            FortuneWheelSignals.Instance.onWheelSpinCompleted?.Invoke(wonSectorIndex);
        }

        private string GetPendingPrizeMessage()
        {
            return _data.Sectors[_pendingPrizeSectorIndex].PrizeType == FortuneWheelPrizeType.Coin
                ? L10n.UI("wheel.won_coins", _pendingPrizeAmount)
                : L10n.UI("wheel.won_life", _pendingPrizeAmount);
        }

        private void GrantDailyPrize(int wonSectorIndex)
        {
            long spinUtcTicks = DateTime.UtcNow.Ticks;
            switch (_data.Sectors[wonSectorIndex].PrizeType)
            {
                case FortuneWheelPrizeType.Coin:
                    FortuneWheelSignals.Instance.onGrantWheelCoins(_pendingPrizeAmount, spinUtcTicks);
                    break;
                case FortuneWheelPrizeType.Life:
                    FortuneWheelSignals.Instance.onGrantWheelEnergy(_pendingPrizeAmount, spinUtcTicks);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(wonSectorIndex));
            }
            _lastSpinUtcTicks = spinUtcTicks;
        }

        private void AcknowledgeResult()
        {
            _isResultPending = false;
            _pendingPrizeSectorIndex = -1;
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.FortuneWheelClaim);
        }

        public int PickWeightedSector()
        {
            if (_data == null || _data.Sectors == null || _data.Sectors.Count == 0)
            {
                return 0;
            }

            int totalWeight = 0;
            for (int i = 0; i < _data.Sectors.Count; i++)
            {
                totalWeight += Mathf.Max(1, _data.Sectors[i].Weight);
            }

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int cumulative = 0;

            for (int i = 0; i < _data.Sectors.Count; i++)
            {
                cumulative += Mathf.Max(1, _data.Sectors[i].Weight);
                if (roll < cumulative)
                {
                    return i;
                }
            }

            return 0;
        }
        #endregion

        #region Daily Cooldown & Persistence
        private bool OnGetIsDailyWheelAvailable()
        {
            return IsAvailable;
        }

        public long GetRemainingCooldownSeconds()
        {
            if (_lastSpinUtcTicks <= 0L)
            {
                return 0L;
            }

            long nowTicks = DateTime.UtcNow.Ticks;
            long elapsedTicks = nowTicks - _lastSpinUtcTicks;

            // Clock tamper protection (moved backward)
            if (elapsedTicks < 0)
            {
                _lastSpinUtcTicks = nowTicks;
                SaveSignals.Instance.onSaveLong?.Invoke(_lastSpinUtcTicks, SaveLoadStates.DailyWheelLastSpinTicks, SaveFiles.SaveFile);
                return (long)TimeSpan.FromHours(_data.CooldownHours).TotalSeconds;
            }

            long cooldownTicks = TimeSpan.FromHours(_data.CooldownHours).Ticks;
            if (elapsedTicks >= cooldownTicks)
            {
                return 0L;
            }

            return (cooldownTicks - elapsedTicks) / TimeSpan.TicksPerSecond;
        }

        private void LoadLastSpinTime()
        {
            if (SaveSignals.Instance != null)
            {
                _lastSpinUtcTicks = SaveSignals.Instance.onGetLong(SaveLoadStates.DailyWheelLastSpinTicks, SaveFiles.SaveFile);
            }
        }

        private void UpdateUIState()
        {
            if (_isSpinning)
            {
                return;
            }

            if (_isResultPending)
            {
                if (_pendingPrizeSectorIndex >= 0 && _pendingPrizeSectorIndex < _data.Sectors.Count && resultText != null)
                {
                    resultText.text = GetPendingPrizeMessage();
                }
                if (spinButtonText != null) spinButtonText.text = L10n.UI("wheel.claim");
                if (spinButton != null) spinButton.interactable = true;
                spinButtonImage.sprite = spinAvailableSprite;
                spinButtonImage.color = Color.white;
                return;
            }

            if (resultText != null)
            {
                resultText.text = L10n.UI("wheel.prompt");
            }

            long remainingSec = GetRemainingCooldownSeconds();
            if (remainingSec <= 0L)
            {
                if (spinButtonText != null) spinButtonText.text = L10n.UI("wheel.free_spin");
                if (spinButton != null) spinButton.interactable = true;
                spinButtonImage.sprite = spinAvailableSprite;
                spinButtonImage.color = Color.white;
            }
            else
            {
                TimeSpan span = TimeSpan.FromSeconds(remainingSec);
                string formatted = string.Format("{0:D2}:{1:D2}:{2:D2}", span.Hours, span.Minutes, span.Seconds);
                if (spinButtonText != null) spinButtonText.text = L10n.UI("wheel.next_in", formatted);
                if (spinButton != null) spinButton.interactable = false;
                spinButtonImage.sprite = spinCooldownSprite;
                spinButtonImage.color = new Color(0.84f, 0.88f, 0.92f, 0.90f);
            }
        }
        #endregion
    }
}
