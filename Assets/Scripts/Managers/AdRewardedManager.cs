using System;
using Extensions;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using Keys;
using Signals;
using UnityEngine;
using UnityEngine.Events;

namespace Managers
{
    public class AdRewardedManager : MonoSingleton<AdRewardedManager>
    {
        #region Self Variables

        #region Public Variables
        public bool IsTest => AdUnitIds.IsTest;
        #endregion

        #region Private Variables
        private RewardedAd _rewardedAd;
        private bool _isInitialized;
        private bool _disposed;
        private UnityAction _pendingRewardCallback;
        private UnityAction _pendingRewardedCloseCallback;
        private UnityAction _pendingFailureCallback;
        private bool _isLoading;
        private bool _isShowing;
        private bool _rewardGrantedForCurrentShow;
        #endregion

        #endregion

        protected override void Awake()
        {
            base.Awake();
            SubscribeEvents();
        }

        private void Start()
        {
            // Both ad managers have subscribed by Start. Initialize the SDK once for both formats.
            MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(OnMobileAdsInitialized));
        }

        private void OnMobileAdsInitialized()
        {
            if (_disposed || _isInitialized) return;

            _isInitialized = true;
            AdSignals.Instance.onMobileAdsInitialized();
            RequestRewardedAd();
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            AdSignals.Instance.onShowRewardedAd += ShowRewardedAd;
            AdSignals.Instance.onShowRewardedAdWithClose += ShowRewardedAdWithClose;
            AdSignals.Instance.onPrepareRewardedAd += PrepareRewardedAd;
            AdSignals.Instance.onIsRewardedAdReady += IsAdReady;
        }

        private void UnsubscribeEvents()
        {
            if (AdSignals.Instance != null)
            {
                AdSignals.Instance.onShowRewardedAd -= ShowRewardedAd;
                AdSignals.Instance.onShowRewardedAdWithClose -= ShowRewardedAdWithClose;
                AdSignals.Instance.onPrepareRewardedAd -= PrepareRewardedAd;
                AdSignals.Instance.onIsRewardedAdReady -= IsAdReady;
            }
        }

        protected override void OnDestroy()
        {
            _disposed = true;
            base.OnDestroy();
            UnsubscribeEvents();

            if (_rewardedAd != null)
            {
                _rewardedAd.Destroy();
                _rewardedAd = null;
            }
        }
        #endregion

        public void RequestRewardedAd()
        {
            if (!_isInitialized || _isLoading || _isShowing || _disposed)
            {
                return;
            }

            if (_rewardedAd != null)
            {
                _rewardedAd.Destroy();
                _rewardedAd = null;
            }

            _isLoading = true;
            RewardedAd.Load(AdUnitIds.Rewarded, new AdRequest(), (ad, error) =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdLoaded(ad, error)));
        }

        private void PrepareRewardedAd()
        {
            if (!IsAdReady())
            {
                RequestRewardedAd();
            }
        }

        private void OnAdLoaded(RewardedAd ad, LoadAdError error)
        {
            _isLoading = false;

            if (error != null || ad == null)
            {
                Debug.LogWarning($"[AdRewardedManager] Rewarded ad failed to load: {error}");
                return;
            }

            if (_disposed)
            {
                ad.Destroy();
                return;
            }

            _rewardedAd = ad;
            RegisterAdEvents(_rewardedAd);
            AdSignals.Instance.onRewardedAdReady();
        }

        private void RegisterAdEvents(RewardedAd ad)
        {
            ad.OnAdFullScreenContentClosed += () =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => HandleAdClosed(ad));
            ad.OnAdFullScreenContentFailed += error =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => HandleAdFailedToOpen(ad, error));
        }

        private void HandleAdClosed(RewardedAd ad)
        {
            if (!_isShowing || ad != _rewardedAd)
            {
                return;
            }

#if UNITY_EDITOR
            // In Unity Editor, if the tester closed the placeholder ad before Google's 5s countdown finished,
            // award the reward so testing works properly.
            if (IsTest && !_rewardGrantedForCurrentShow && _pendingRewardCallback != null)
            {
                Debug.Log("[AdRewardedManager] Unity Editor test ad closed: awarding reward.");
                GrantPendingReward();
            }
#endif
            FinishAdShow();
        }

        private void HandleAdFailedToOpen(RewardedAd ad, AdError error)
        {
            if (!_isShowing || ad != _rewardedAd)
            {
                return;
            }

            Debug.LogWarning($"[AdRewardedManager] Rewarded ad failed to open full screen: {error}");

#if UNITY_EDITOR
            if (IsTest && !_rewardGrantedForCurrentShow && _pendingRewardCallback != null)
            {
                Debug.Log("[AdRewardedManager] Editor test fallback: awarding reward on open failure.");
                GrantPendingReward();
            }
#endif
            FinishAdShow();
        }

        private void FinishAdShow()
        {
            UnityAction resultCallback = _rewardGrantedForCurrentShow
                ? _pendingRewardedCloseCallback
                : _pendingFailureCallback;
            _pendingRewardCallback = null;
            _pendingRewardedCloseCallback = null;
            _pendingFailureCallback = null;
            _isShowing = false;

            RequestRewardedAd();
            resultCallback?.Invoke();
        }

        private void GrantPendingReward()
        {
            _rewardGrantedForCurrentShow = true;
            NotifyRewardEarned(_pendingRewardCallback);
        }

        private static void NotifyRewardEarned(UnityAction onRewardEarned)
        {
            onRewardEarned?.Invoke();
            AdSignals.Instance.onRewardedAdCompleted?.Invoke();
        }

        public bool IsAdReady()
        {
            return !_isShowing && _rewardedAd != null && _rewardedAd.CanShowAd();
        }

        public void ShowRewardedAd(UnityAction onRewardEarned, UnityAction onAdFailedOrSkipped)
        {
            ShowRewardedAdWithClose(onRewardEarned, onAdFailedOrSkipped, null);
        }

        private void ShowRewardedAdWithClose(UnityAction onRewardEarned, UnityAction onAdFailedOrSkipped,
            UnityAction onRewardedAdClosed)
        {
            if (_isShowing)
            {
                onAdFailedOrSkipped?.Invoke();
                return;
            }

            if (IsAdReady())
            {
                RewardedAd ad = _rewardedAd;
                _isShowing = true;
                _rewardGrantedForCurrentShow = false;
                _pendingRewardCallback = onRewardEarned;
                _pendingRewardedCloseCallback = onRewardedAdClosed;
                _pendingFailureCallback = onAdFailedOrSkipped;
                ad.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (_isShowing && ad == _rewardedAd && !_rewardGrantedForCurrentShow)
                    {
                        Debug.Log($"[AdRewardedManager] User earned reward: {reward.Type} ({reward.Amount})");
                        GrantPendingReward();
                    }
                }));
                return;
            }

#if UNITY_EDITOR
            if (IsTest)
            {
                Debug.Log("[AdRewardedManager] Editor Simulation: Rewarded ad not cached yet, granting simulated reward.");
                NotifyRewardEarned(onRewardEarned);
                RequestRewardedAd();
                onRewardedAdClosed?.Invoke();
                return;
            }
#endif

            Debug.LogWarning("[AdRewardedManager] Rewarded ad is not ready to display.");
            onAdFailedOrSkipped?.Invoke();
            RequestRewardedAd();
        }
    }
}
