using System;
using System.Globalization;
using Enums;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Localization
{
    public static class L10n
    {
        public static string Get(string table, string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(table, key);
        }

        public static string Get(string table, string key, params object[] args)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(table, key, arguments: args);
        }

        public static string UI(string key)
        {
            return Get(LocalizationTables.UICommon, key);
        }

        public static string UI(string key, params object[] args)
        {
            return Get(LocalizationTables.UICommon, key, args);
        }

        public static string Gameplay(string key)
        {
            return Get(LocalizationTables.Gameplay, key);
        }

        public static string Gameplay(string key, params object[] args)
        {
            return Get(LocalizationTables.Gameplay, key, args);
        }

        public static string WeeklyTask(string key)
        {
            return Get(LocalizationTables.WeeklyTasks, key);
        }

        public static string WeeklyTask(string key, params object[] args)
        {
            return Get(LocalizationTables.WeeklyTasks, key, args);
        }

        public static string BoomerangTitle(int boomerangId)
        {
            return Get(LocalizationTables.StoreBoomerangs, $"boomerang.{boomerangId}.title");
        }

        public static string BoomerangDescription(int boomerangId)
        {
            return Get(LocalizationTables.StoreBoomerangs, $"boomerang.{boomerangId}.desc");
        }

        public static string ComboComment(int index)
        {
            return Get(LocalizationTables.Gameplay, $"combo.comment.{index}");
        }

        public static string MissileName(MissileEnums missileType)
        {
            return Get(LocalizationTables.WeeklyTasks, $"missile.{missileType}");
        }

        public static string WeeklyTaskDescription(WeeklyTaskType taskType, int target, string dynamicParam)
        {
            return Get(LocalizationTables.WeeklyTasks, $"task.{taskType}", target, dynamicParam);
        }

        public static TMP_FontAsset GetCurrentFont()
        {
            return LocalizationSettings.AssetDatabase.GetLocalizedAsset<TMP_FontAsset>(
                LocalizationTables.UIFonts,
                LocalizationTables.PrimaryFontKey);
        }

        public static TMP_FontAsset GetFontForLocale(Locale locale)
        {
            return LocalizationSettings.AssetDatabase.GetLocalizedAsset<TMP_FontAsset>(
                LocalizationTables.UIFonts,
                LocalizationTables.PrimaryFontKey,
                locale);
        }

        public static CultureInfo GetCurrentCulture()
        {
            return LocalizationSettings.SelectedLocale.Identifier.CultureInfo;
        }

        public static string ToUpper(string value)
        {
            return GetCurrentCulture().TextInfo.ToUpper(value);
        }

        public static string GetLocaleNativeName(Locale locale)
        {
            string code = locale.Identifier.Code;
            if (string.Equals(code, "zh-Hans", StringComparison.OrdinalIgnoreCase))
            {
                return "简体中文";
            }

            if (string.Equals(code, "zh-Hant", StringComparison.OrdinalIgnoreCase))
            {
                return "繁體中文";
            }

            if (string.Equals(code, "id", StringComparison.OrdinalIgnoreCase))
            {
                return "Bahasa Indonesia";
            }

            CultureInfo culture = locale.Identifier.CultureInfo;
            return culture.TextInfo.ToTitleCase(culture.NativeName);
        }

        public static bool IsRightToLeft(Locale locale)
        {
            return locale.Identifier.CultureInfo.TextInfo.IsRightToLeft;
        }

        public static void ApplyTextDirection(TMP_Text label, Locale locale)
        {
            bool isRtl = IsRightToLeft(locale);
            label.textPreprocessor = isRtl ? ArabicTextPreprocessor.Instance : null;
            label.isRightToLeftText = isRtl;
            label.havePropertiesChanged = true;
            label.SetAllDirty();
        }
    }
}
