using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using Keys;
using Signals;
using UnityEngine;

public class AdInterstitialManager : MonoBehaviour
{
    #region Self Variables

    #region Serialized Variables
    [SerializeField] private int levelsRequiredForAd = 3;
    #endregion

    #region Private Variables
    private InterstitialAd _interstitialAd;
    private bool _isInitialized;
    private bool _isLoading;
    private bool _disposed;
    private int _passedLevelsCount;
    private bool _isLastLevelSuccessful;
    #endregion

    #endregion

    private void Awake()
    {
        SubscribeEvents();
    }

    #region Event Subscription

    private void SubscribeEvents()
    {
        AdSignals.Instance.onMobileAdsInitialized += OnMobileAdsInitialized;
        CoreGameSignals.Instance.onPlay += OnPlay;
        CoreGameSignals.Instance.onLevelSuccessful += OnLevelSuccessful;
        CoreGameSignals.Instance.onLevelFailed += OnLevelFailed;
        ScoreSignals.Instance.onLevelRewardBoostClaimed += OnLevelRewardBoostClaimed;
    }

    private void UnsubscribeEvents()
    {
        AdSignals.Instance.onMobileAdsInitialized -= OnMobileAdsInitialized;
        CoreGameSignals.Instance.onPlay -= OnPlay;
        CoreGameSignals.Instance.onLevelSuccessful -= OnLevelSuccessful;
        CoreGameSignals.Instance.onLevelFailed -= OnLevelFailed;
        ScoreSignals.Instance.onLevelRewardBoostClaimed -= OnLevelRewardBoostClaimed;
    }

    private void OnDestroy()
    {
        _disposed = true;
        UnsubscribeEvents();
        _interstitialAd?.Destroy();
    }

    #endregion

    private void OnPlay()
    {
        _isLastLevelSuccessful = false;
        RequestAd();
    }

    private void OnLevelSuccessful()
    {
        _passedLevelsCount++;
        _isLastLevelSuccessful = true;
    }

    private void OnLevelFailed()
    {
        _isLastLevelSuccessful = false;
    }

    private void OnLevelRewardBoostClaimed()
    {
        _passedLevelsCount = 0;
        _isLastLevelSuccessful = false;
    }

    private void OnMobileAdsInitialized()
    {
        _isInitialized = true;
        RequestAd();
    }

    private void RequestAd()
    {
        if (!_isInitialized || _isLoading) return;

        if (_interstitialAd != null)
        {
            if (_interstitialAd.CanShowAd()) return;

            _interstitialAd.Destroy();
            _interstitialAd = null;
        }

        _isLoading = true;
        InterstitialAd.Load(AdUnitIds.Interstitial, new AdRequest(), (ad, error) =>
            MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdLoaded(ad, error)));
    }

    private void OnAdLoaded(InterstitialAd ad, LoadAdError error)
    {
        _isLoading = false;
        if (error != null || ad == null) return;
        if (_disposed)
        {
            ad.Destroy();
            return;
        }

        _interstitialAd = ad;
    }

    public void ShowAd()
    {
        if (!_isLastLevelSuccessful || _passedLevelsCount < levelsRequiredForAd)
        {
            return;
        }

        _passedLevelsCount = 0;
        _isLastLevelSuccessful = false;

        if (_interstitialAd != null && _interstitialAd.CanShowAd())
        {
            _interstitialAd.Show();
        }
    }
}
