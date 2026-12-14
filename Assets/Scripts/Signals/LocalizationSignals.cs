using System;
using System.Collections.Generic;
using Extensions;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Signals
{
    public class LocalizationSignals : MonoSingleton<LocalizationSignals>
    {
        public UnityAction<string> onSelectLocale = delegate { };
        public UnityAction<Locale> onLocaleChanged = delegate { };

        public Func<Locale> onGetCurrentLocale = delegate { return LocalizationSettings.SelectedLocale; };
        public Func<IReadOnlyList<Locale>> onGetAvailableLocales = delegate { return LocalizationSettings.AvailableLocales.Locales; };
    }
}
