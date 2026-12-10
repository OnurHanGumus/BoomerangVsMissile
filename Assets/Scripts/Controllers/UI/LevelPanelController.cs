using Enums;
using Signals;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System;
using Data.UnityObject;
using DG.Tweening;

public class LevelPanelController : MonoBehaviour
{
    #region Self Variables
    #region Public Variables
    internal RectTransform CoinIconTransform => coinIconTransform;
    #endregion
    #region SerializeField Variables
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private RectTransform coinIconTransform;
    [SerializeField] private GameObject restartButton;
    #endregion
    #region Private Variables
    private Vector3 _initialCoinIconScale;
    private Vector3 _initialScoreTextScale;
    private float _coinRollDuration;
    private const float SpendTickInterval = 0.09f;
    private int _displayedScore;
    private int _latestCoinBalance;
    private bool _hasInitializedScore;
    private bool _coinBalanceUpdatesDeferred;
    private Tween _coinRollTween;
    private Tween _coinIconTween;
    private Tween _scoreTextTween;
    private bool _hasCoinRollTween;
    private bool _hasCoinIconTween;
    private bool _hasScoreTextTween;
    #endregion
    #endregion
    private void Awake()
    {
        Init();
        SubscribeEvents();
    }

    private void Start()
    {
        UpdateRestartButtonVisibility();
    }

    private void OnEnable()
    {
        UpdateRestartButtonVisibility();
    }

    private void Init()
    {
        _initialCoinIconScale = coinIconTransform.localScale;
        _initialScoreTextScale = scoreText.rectTransform.localScale;
        _coinRollDuration = Resources.Load<CD_UI>("Data/CD_UI").Data.CoinRollDuration;
    }

    #region Event Subscription
    private void SubscribeEvents()
    {
        if (UISignals.Instance != null)
        {
            UISignals.Instance.onOpenPanel += OnOpenPanel;
        }

        if (CoreGameSignals.Instance != null)
        {
            CoreGameSignals.Instance.onPlay += OnPlay;
            CoreGameSignals.Instance.onLevelInitialize += OnLevelInitialize;
            CoreGameSignals.Instance.onNextLevel += OnNextLevel;
        }
    }

    private void UnsubscribeEvents()
    {
        if (UISignals.Instance != null)
        {
            UISignals.Instance.onOpenPanel -= OnOpenPanel;
        }

        if (CoreGameSignals.Instance != null)
        {
            CoreGameSignals.Instance.onPlay -= OnPlay;
            CoreGameSignals.Instance.onLevelInitialize -= OnLevelInitialize;
            CoreGameSignals.Instance.onNextLevel -= OnNextLevel;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        KillCoinTweens();
    }
    #endregion

    public void OnScoreUpdateText(ScoreTypeEnums type, int score)
    {
        if (type != ScoreTypeEnums.Money)
        {
            return;
        }

        _latestCoinBalance = score;
        if (!_coinBalanceUpdatesDeferred)
        {
            ShowCoinBalance(score);
        }
    }

    internal void DeferCoinBalanceUpdates()
    {
        _coinBalanceUpdatesDeferred = true;
        KillCoinTweens();
    }

    internal void ResumeCoinBalanceUpdates()
    {
        if (!_coinBalanceUpdatesDeferred)
        {
            return;
        }

        _coinBalanceUpdatesDeferred = false;
        ShowCoinBalance(_latestCoinBalance);
    }

    private void ShowCoinBalance(int score)
    {
        if (!_hasInitializedScore)
        {
            _displayedScore = score;
            _hasInitializedScore = true;
            scoreText.text = score.ToString();
            return;
        }

        if (score == _displayedScore)
        {
            KillCoinTweens();
            return;
        }

        KillCoinTweens();

        float nextTickTime = Time.unscaledTime;
        float tickPitch = 1.1f;
        _coinRollTween = DOTween.To(
                () => _displayedScore,
                value =>
                {
                    if (value < _displayedScore && Time.unscaledTime >= nextTickTime)
                    {
                        AudioSignals.Instance.onPlaySoundWithPitch(AudioSoundEnums.CoinSpendTick, tickPitch);
                        nextTickTime = Time.unscaledTime + SpendTickInterval;
                        tickPitch = Mathf.Max(0.8f, tickPitch - 0.1f);
                    }
                    _displayedScore = value;
                    scoreText.text = value.ToString();
                },
                score,
                _coinRollDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
        _hasCoinRollTween = true;

        coinIconTransform.localScale = _initialCoinIconScale;
        _coinIconTween = coinIconTransform
            .DOPunchScale(_initialCoinIconScale * 0.22f, 0.28f, 6, 0.8f)
            .SetUpdate(true);
        _hasCoinIconTween = true;

        scoreText.rectTransform.localScale = _initialScoreTextScale;
        _scoreTextTween = scoreText.rectTransform
            .DOPunchScale(_initialScoreTextScale * 0.10f, 0.22f, 5, 0.8f)
            .SetUpdate(true);
        _hasScoreTextTween = true;
    }

    private void KillCoinTweens()
    {
        if (_hasCoinRollTween)
        {
            _coinRollTween.Kill();
            _hasCoinRollTween = false;
        }

        if (_hasCoinIconTween)
        {
            _coinIconTween.Kill();
            _hasCoinIconTween = false;
            coinIconTransform.localScale = _initialCoinIconScale;
        }

        if (_hasScoreTextTween)
        {
            _scoreTextTween.Kill();
            _hasScoreTextTween = false;
            scoreText.rectTransform.localScale = _initialScoreTextScale;
        }
    }

    public void OnRestartLevel()
    {
        UpdateRestartButtonVisibility();
    }

    private void OnOpenPanel(UIPanels panel)
    {
        if (panel == UIPanels.LevelPanel)
        {
            UpdateRestartButtonVisibility();
        }
    }

    private void OnPlay()
    {
        UpdateRestartButtonVisibility();
    }

    private void OnLevelInitialize()
    {
        UpdateRestartButtonVisibility();
    }

    private void OnNextLevel()
    {
        UpdateRestartButtonVisibility();
    }

    public void UpdateRestartButtonVisibility()
    {
        int maxReachedLevelId = LevelSignals.Instance.onGetMaxReachedLevelId();
        restartButton.SetActive(maxReachedLevelId != 0);
    }
}
