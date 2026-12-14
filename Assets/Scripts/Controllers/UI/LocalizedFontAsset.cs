using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;

namespace Controllers.UI
{
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Localization/Asset/Localized Font Asset")]
    public class LocalizedFontAsset : LocalizedAssetBehaviour<TMP_FontAsset, LocalizedTmpFont>
    {
        protected override void UpdateAsset(TMP_FontAsset font)
        {
            GetComponent<TMP_Text>().font = font;
        }
    }
}
