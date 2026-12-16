using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using Signals;
using UnityEngine;
using UnityEngine.Events;

namespace Managers
{
    public class AdConsentManager : MonoBehaviour
    {
        #region Self Variables

        #region Serialized Variables
        [SerializeField] private bool tagForUnderAgeOfConsent;
        [SerializeField] private bool enableDebugGeography;
        [SerializeField] private DebugGeography debugGeography = DebugGeography.Disabled;
        [SerializeField] private List<string> testDeviceHashedIds = new List<string>();
        #endregion

        #region Private Variables
        private AdSignals _adSignals;
        private bool _disposed;
        private bool _isMobileAdsInitializing;
        private bool _isMobileAdsInitialized;
        private bool _isPrivacyFormShowing;
        private bool _isPrivacyOptionsRequired;
        #endregion

        #endregion

        private void Awake()
        {
            _adSignals = AdSignals.Instance;
            SubscribeEvents();
        }

        private void Start()
        {
            MobileAdsEventExecutor.Initialize();
            RefreshPrivacyOptionsAvailability();
            RequestConsentInfoUpdate();
        }

        #region Event Subscription

        private void SubscribeEvents()
        {
            _adSignals.onIsPrivacyOptionsRequired += OnIsPrivacyOptionsRequired;
            _adSignals.onShowPrivacyOptionsForm += OnShowPrivacyOptionsForm;
        }

        private void UnsubscribeEvents()
        {
            _adSignals.onIsPrivacyOptionsRequired -= OnIsPrivacyOptionsRequired;
            _adSignals.onShowPrivacyOptionsForm -= OnShowPrivacyOptionsForm;
        }

        private void OnDestroy()
        {
            _disposed = true;
            UnsubscribeEvents();
        }

        #endregion

        private void RequestConsentInfoUpdate()
        {
            ConsentRequestParameters requestParameters = BuildRequestParameters();
            ConsentInformation.Update(requestParameters, error =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnConsentInfoUpdated(error)));
        }

        private ConsentRequestParameters BuildRequestParameters()
        {
            ConsentRequestParameters requestParameters = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = tagForUnderAgeOfConsent
            };

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (enableDebugGeography)
            {
                requestParameters.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = debugGeography,
                    TestDeviceHashedIds = testDeviceHashedIds
                };
            }
#endif

            return requestParameters;
        }

        private void OnConsentInfoUpdated(FormError consentError)
        {
            if (_disposed)
            {
                return;
            }

            if (consentError != null)
            {
                Debug.LogWarning($"[AdConsentManager] Consent info update failed ({consentError.ErrorCode}): {consentError.Message}");
                RefreshPrivacyOptionsAvailability();
                InitializeMobileAdsIfAllowed();
                return;
            }

            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnConsentFormDismissed(formError)));
        }

        private void OnConsentFormDismissed(FormError formError)
        {
            if (_disposed)
            {
                return;
            }

            if (formError != null)
            {
                Debug.LogWarning($"[AdConsentManager] Consent form error ({formError.ErrorCode}): {formError.Message}");
            }

            RefreshPrivacyOptionsAvailability();
            InitializeMobileAdsIfAllowed();
        }

        private void InitializeMobileAdsIfAllowed()
        {
            if (_disposed || _isMobileAdsInitializing || _isMobileAdsInitialized || !ConsentInformation.CanRequestAds())
            {
                return;
            }

            _isMobileAdsInitializing = true;
            MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(OnMobileAdsInitialized));
        }

        private void OnMobileAdsInitialized()
        {
            if (_disposed || _isMobileAdsInitialized)
            {
                return;
            }

            _isMobileAdsInitializing = false;
            _isMobileAdsInitialized = true;
            _adSignals.onMobileAdsInitialized();
        }

        private void RefreshPrivacyOptionsAvailability()
        {
            _isPrivacyOptionsRequired =
                ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            _adSignals.onPrivacyOptionsAvailabilityChanged(_isPrivacyOptionsRequired);
        }

        private bool OnIsPrivacyOptionsRequired()
        {
            return _isPrivacyOptionsRequired;
        }

        private void OnShowPrivacyOptionsForm(UnityAction onComplete)
        {
            if (_disposed || _isPrivacyFormShowing)
            {
                onComplete();
                return;
            }

            _isPrivacyFormShowing = true;
            ConsentForm.ShowPrivacyOptionsForm(formError =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => OnPrivacyOptionsFormDismissed(formError, onComplete)));
        }

        private void OnPrivacyOptionsFormDismissed(FormError formError, UnityAction onComplete)
        {
            _isPrivacyFormShowing = false;
            if (_disposed)
            {
                return;
            }

            if (formError != null)
            {
                Debug.LogWarning($"[AdConsentManager] Privacy options form error ({formError.ErrorCode}): {formError.Message}");
            }

            RefreshPrivacyOptionsAvailability();
            InitializeMobileAdsIfAllowed();
            onComplete();
        }
    }
}
