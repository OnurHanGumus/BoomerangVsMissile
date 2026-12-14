using System.Collections.Generic;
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
    public class LevelSelectionPanelController : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        public CanvasGroup PanelCanvasGroup => canvasGroup;
        #endregion

        #region Serialized Variables
        [Header("Panel References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform contentRect;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private LevelSelectionTileUI tilePrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI progressSubtitleText;
        [SerializeField] private TextMeshProUGUI pageRangeText;

        [Header("Level Configuration")]
        [SerializeField] private int totalLevels = 1000;
        [SerializeField] private int levelsPerPage = 50;
        #endregion

        #region Private Variables
        private const float SelectionPulseDelay = 0.22f;

        private readonly List<LevelSelectionTileUI> _tiles = new List<LevelSelectionTileUI>();
        private CD_UI _uiSettings;
        private LevelSelectionPageAnimator _pageAnimator;
        private Sequence _tileMotion;
        private int _maxReachedLevelId;
        private int _currentLevelId;
        private int _currentPageIndex;
        private int _totalPages;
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
            _maxReachedLevelId = LevelSignals.Instance.onGetMaxReachedLevelId();
            int unlockedDisplayCount = Mathf.Clamp(_maxReachedLevelId + 1, 1, totalLevels);
            progressSubtitleText.text = L10n.UI("level_select.unlocked", unlockedDisplayCount, totalLevels);
        }

        private void Init()
        {
            _totalPages = Mathf.Max(1, Mathf.CeilToInt((float)totalLevels / levelsPerPage));
            _uiSettings = Resources.Load<CD_UI>(CD_UI.ResourcePath);
            _pageAnimator = new LevelSelectionPageAnimator(viewportRect, _tiles);
            CreateTiles();
        }

        private void CreateTiles()
        {
            int tileCount = Mathf.Min(totalLevels, levelsPerPage);
            _tiles.Capacity = tileCount;

            for (int i = 0; i < tileCount; i++)
            {
                RectTransform gridSlot = new GameObject("Level Tile Slot", typeof(RectTransform)).GetComponent<RectTransform>();
                gridSlot.SetParent(contentRect, false);

                LevelSelectionTileUI tile = Instantiate(tilePrefab, gridSlot);
                tile.Initialize(OnLevelSelected);
                _tiles.Add(tile);
            }
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            _localizationSignals = LocalizationSignals.Instance;
            UISignals.Instance.onOpenPanel += OnOpenPanel;
            UISignals.Instance.onClosePanel += OnClosePanel;
            _localizationSignals.onLocaleChanged += OnLocaleChanged;
            closeButton.onClick.AddListener(OnCloseButtonClicked);
            prevPageButton.onClick.AddListener(OnPrevPageClicked);
            nextPageButton.onClick.AddListener(OnNextPageClicked);
        }

        private void UnsubscribeEvents()
        {
            UISignals.Instance.onOpenPanel -= OnOpenPanel;
            UISignals.Instance.onClosePanel -= OnClosePanel;
            _localizationSignals.onLocaleChanged -= OnLocaleChanged;
            closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            prevPageButton.onClick.RemoveListener(OnPrevPageClicked);
            nextPageButton.onClick.RemoveListener(OnNextPageClicked);
        }

        private void OnDestroy()
        {
            _tileMotion.Kill();
            UnsubscribeEvents();
        }
        #endregion

        private void OnOpenPanel(UIPanels panel)
        {
            if (panel != UIPanels.LevelSelectionPanel)
            {
                return;
            }

            _tileMotion.Kill(complete: true);
            RefreshAndFocusCurrentLevel();
        }

        private void OnClosePanel(UIPanels panel)
        {
            if (panel == UIPanels.LevelSelectionPanel)
            {
                _tileMotion.Kill(complete: true);
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            int unlockedDisplayCount = Mathf.Clamp(_maxReachedLevelId + 1, 1, totalLevels);
            progressSubtitleText.text = L10n.UI("level_select.unlocked", unlockedDisplayCount, totalLevels);
        }

        private void RefreshAndFocusCurrentLevel()
        {
            _maxReachedLevelId = LevelSignals.Instance.onGetMaxReachedLevelId();
            _currentLevelId = LevelSignals.Instance.onGetLevelId();

            int unlockedDisplayCount = Mathf.Clamp(_maxReachedLevelId + 1, 1, totalLevels);
            progressSubtitleText.text = L10n.UI("level_select.unlocked", unlockedDisplayCount, totalLevels);

            int clampedLevel = Mathf.Clamp(_currentLevelId, 0, totalLevels - 1);
            int targetPage = clampedLevel / levelsPerPage;
            ShowPage(targetPage, true);
        }

        private void ShowPage(int pageIndex, bool focusCurrentLevel)
        {
            _currentPageIndex = Mathf.Clamp(pageIndex, 0, _totalPages - 1);

            int startLevel = _currentPageIndex * levelsPerPage;
            int endLevel = Mathf.Min(totalLevels, startLevel + levelsPerPage);

            pageRangeText.text = $"{startLevel + 1} - {endLevel}";
            prevPageButton.interactable = _currentPageIndex > 0;
            nextPageButton.interactable = _currentPageIndex < _totalPages - 1;

            for (int i = 0; i < _tiles.Count; i++)
            {
                int levelIndex = startLevel + i;
                if (levelIndex < totalLevels)
                {
                    _tiles[i].GridSlot.gameObject.SetActive(true);
                    bool isUnlocked = levelIndex <= _maxReachedLevelId;
                    bool isSelected = levelIndex == _currentLevelId;
                    bool isMaxReached = levelIndex == _maxReachedLevelId;
                    _tiles[i].Bind(levelIndex, isUnlocked, isSelected, isMaxReached);
                }
                else
                {
                    _tiles[i].GridSlot.gameObject.SetActive(false);
                }
            }

            if (focusCurrentLevel && _currentLevelId >= startLevel && _currentLevelId < endLevel)
            {
                int localIndex = _currentLevelId - startLevel;
                ScrollToLocalTile(localIndex);
                _tileMotion = _tiles[localIndex].CreateSelectionPulse()
                    .SetDelay(SelectionPulseDelay)
                    .SetUpdate(true)
                    .OnKill(() => _tileMotion = null);
            }
            else
            {
                ResetScrollToTop();
            }
        }

        private void ScrollToLocalTile(int localIndex)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

            float tileCenterY = -_tiles[localIndex].GridSlot.anchoredPosition.y;
            float viewportHeight = viewportRect.rect.height;
            float contentHeight = contentRect.rect.height;
            float maxScrollY = Mathf.Max(0f, contentHeight - viewportHeight);
            float targetScrollY = Mathf.Clamp(tileCenterY - (viewportHeight * 0.5f), 0f, maxScrollY);

            scrollRect.StopMovement();
            contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, targetScrollY);
        }

        private void ResetScrollToTop()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

            scrollRect.StopMovement();
            contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, 0f);
        }

        private void OnPrevPageClicked()
        {
            ChangePage(-1, _uiSettings.Data.LevelSelectionTransition);
        }

        private void OnNextPageClicked()
        {
            ChangePage(1, _uiSettings.Data.LevelSelectionTransition);
        }

        private bool CanChangePage(int direction)
        {
            int targetPage = _currentPageIndex + direction;
            return targetPage >= 0 && targetPage < _totalPages;
        }

        private void ChangePage(int direction, LevelSelectionPageTransition transition)
        {
            if (!CanChangePage(direction))
            {
                return;
            }

            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);

            _tileMotion.Kill(complete: true);
            ShowPage(_currentPageIndex + direction, false);
            PlayPageTransition(direction, transition);
        }

        private void PlayPageTransition(int direction, LevelSelectionPageTransition transition)
        {
            _tileMotion = _pageAnimator.CreateTransition(direction, transition)
                .OnKill(() => _tileMotion = null);
        }

#if UNITY_EDITOR
        public bool CanPreviewPageChange(int direction) => CanChangePage(direction);

        public void PreviewPageChange(int direction, LevelSelectionPageTransition transition)
        {
            ChangePage(direction, transition);
        }

        public void ReplayPageTransition(LevelSelectionPageTransition transition)
        {
            _tileMotion.Kill(complete: true);
            scrollRect.StopMovement();
            PlayPageTransition(1, transition);
        }
#endif

        private void OnLevelSelected(int levelIndex)
        {
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);

            LevelSignals.Instance.onPreviousLevelOpened(levelIndex);
            UISignals.Instance.onClosePanel(UIPanels.LevelSelectionPanel);
            UISignals.Instance.onOpenPanel(UIPanels.StartPanel);
        }

        private void OnCloseButtonClicked()
        {
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);

            UISignals.Instance.onClosePanel(UIPanels.LevelSelectionPanel);
            UISignals.Instance.onOpenPanel(UIPanels.StartPanel);
        }
    }
}
