using Extensions;
using System;
using UnityEngine.Events;

namespace Signals
{
    public class AdSignals : MonoSingleton<AdSignals>
    {
        #region Self Variables

        #region Public Variables
        public UnityAction onMobileAdsInitialized = delegate { };
        public UnityAction<bool> onPrivacyOptionsAvailabilityChanged = delegate { };
        public Func<bool> onIsPrivacyOptionsRequired = delegate { return false; };
        public UnityAction<UnityAction> onShowPrivacyOptionsForm = delegate { };
        public UnityAction<UnityAction, UnityAction> onShowRewardedAd = delegate { };
        public UnityAction<UnityAction, UnityAction, UnityAction> onShowRewardedAdWithClose = delegate { };
        public UnityAction onPrepareRewardedAd = delegate { };
        public UnityAction onRewardedAdReady = delegate { };
        public Func<bool> onIsRewardedAdReady = delegate { return false; };
        public UnityAction onRewardedAdCompleted = delegate { };
        #endregion

        #endregion
    }
}
