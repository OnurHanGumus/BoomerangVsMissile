using Enums;
using Extensions;
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Signals
{
    public class TutorialSignals : MonoSingleton<TutorialSignals>
    {
        public UnityAction<bool> onTutorialActive = delegate { };
        public UnityAction onTutorialSatisfied = delegate { };
        public Func<Vector3, GameObject> onSpawnPracticeMissile = delegate { return null; };
        public UnityAction<float> onRecallGuideSpeedChanged = delegate { };
    }
}
