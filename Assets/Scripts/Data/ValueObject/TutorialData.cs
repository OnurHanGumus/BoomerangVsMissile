using System;
using UnityEngine;

namespace Data.ValueObject
{
    [Serializable]
    public class TutorialData
    {
        public string HoldPrompt = "Hold this missile.";
        public string WidenPrompt = "Hold to widen the curve.";
        public string ReleasePrompt = "Release to hit both.";
        public string RetryPrompt = "Aim the curved line through the second missile.";
        public string ThrowPrompt = "Throw at this missile.";
        public string RecallPrompt = "Tap the play area to recall.";

        public Vector2 FirstMissilePosition = new Vector2(-3.6f, 1.5f);
        public Vector2 SecondMissilePosition = new Vector2(0.7f, 6.4f);
        public Vector2 RecallMissilePosition = new Vector2(1.8f, 7.5f);
        [Min(0.1f)] public float RecallCueDelay = 0.22f;
        [Range(0.05f, 1f)] public float RecallGuideSpeed = 0.16f;
        [Min(0.1f)] public float RecallGuideDuration = 2.5f;
    }
}
