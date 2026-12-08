using Enums;
using Signals;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HyperLinkController : MonoBehaviour
{
    public void Clicked(string text)
    {
        AudioSignals.Instance.onPlaySound(AudioSoundEnums.Click);
        Application.OpenURL(text);
    }

}
