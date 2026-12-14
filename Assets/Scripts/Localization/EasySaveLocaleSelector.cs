using System;
using Enums;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Localization
{
    [Serializable]
    public class EasySaveLocaleSelector : IStartupLocaleSelector
    {
        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            string fileName = SaveFiles.GameOptions + ".es3";
            string key = SaveLoadStates.Language.ToString();

            if (!ES3.KeyExists(key, fileName))
            {
                return null;
            }

            string savedLocaleCode = ES3.Load<string>(key, fileName, string.Empty);
            if (string.IsNullOrEmpty(savedLocaleCode))
            {
                return null;
            }

            return availableLocales.GetLocale(new LocaleIdentifier(savedLocaleCode));
        }
    }
}
