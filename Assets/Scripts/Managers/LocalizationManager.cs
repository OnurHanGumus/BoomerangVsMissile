using System.Collections.Generic;
using Enums;
using Signals;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Managers
{
    [DefaultExecutionOrder(-100)]
    public class LocalizationManager : MonoBehaviour
    {
        #region Self Variables

        #region Private Variables
        private LocalizationSignals _localizationSignals;
        private SaveSignals _saveSignals;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            LocalizationSettings.InitializationOperation.WaitForCompletion();
            _localizationSignals = LocalizationSignals.Instance;
            _saveSignals = SaveSignals.Instance;
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            _localizationSignals.onSelectLocale += OnSelectLocale;
            _localizationSignals.onGetCurrentLocale += OnGetCurrentLocale;
            _localizationSignals.onGetAvailableLocales += OnGetAvailableLocales;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        private void UnsubscribeEvents()
        {
            _localizationSignals.onSelectLocale -= OnSelectLocale;
            _localizationSignals.onGetCurrentLocale -= OnGetCurrentLocale;
            _localizationSignals.onGetAvailableLocales -= OnGetAvailableLocales;
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }
        #endregion

        private void OnSelectLocale(string localeCode)
        {
            Locale targetLocale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(localeCode));
            _saveSignals.onChangeLanguage(targetLocale.Identifier.Code, SaveLoadStates.Language, SaveFiles.GameOptions);
            LocalizationSettings.SelectedLocale = targetLocale;
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            _localizationSignals.onLocaleChanged(locale);
        }

        private Locale OnGetCurrentLocale()
        {
            return LocalizationSettings.SelectedLocale;
        }

        private IReadOnlyList<Locale> OnGetAvailableLocales()
        {
            return LocalizationSettings.AvailableLocales.Locales;
        }
    }
}
