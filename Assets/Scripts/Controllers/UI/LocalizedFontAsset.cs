using Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;

namespace Controllers.UI
{
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Localization/Asset/Localized Font Asset")]
    public class LocalizedFontAsset : LocalizedAssetBehaviour<TMP_FontAsset, LocalizedTmpFont>
    {
        protected override void UpdateAsset(TMP_FontAsset font)
        {
            TMP_Text label = GetComponent<TMP_Text>();
            label.font = font;
            L10n.ApplyTextDirection(label, LocalizationSettings.SelectedLocale);
        }
    }
}
