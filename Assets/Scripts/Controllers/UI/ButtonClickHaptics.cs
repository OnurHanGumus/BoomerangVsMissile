using Enums;
using Signals;
using UnityEngine.UI;

namespace Controllers.UI
{
    internal static class ButtonClickHaptics
    {
        public static void Bind(Button button)
        {
            // Runtime-built controls can also be present when the UI root binds its hierarchy.
            button.onClick.RemoveListener(PlayClick);
            button.onClick.AddListener(PlayClick);
        }

        private static void PlayClick()
        {
            PitchSignals.Instance.onPlayPitch(PitchEnums.Click);
        }
    }
}
