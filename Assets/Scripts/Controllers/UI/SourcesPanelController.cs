using Enums;
using Signals;
using UnityEngine;

public class SourcesPanelController : MonoBehaviour
{
    public void CloseSourcesPanel()
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        UISignals.Instance.onClosePanel?.Invoke(UIPanels.SourcesPanel);
    }

    public void CloseOptionsPanel()
    {
        CloseSourcesPanel();
    }
}
