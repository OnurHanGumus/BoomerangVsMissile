using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Data.ValueObject
{
    [Serializable]
    public class EnergyData
    {
        [Header("Capacity & Cost")]
        [Tooltip("Energy threshold for auto-regeneration. Gaining energy beyond this threshold is uncapped.")]
        public int MaxEnergy = 5;
        public int InitialEnergy = 5;
        public int EnergyCostPerStart = 1;

        [Header("Regeneration Cooldown")]
        [Tooltip("Seconds required to regenerate +1 Energy (1200s = 20 minutes).")]
        public int RegenCooldownSeconds = 1200;

        [Header("Gameplay Rules")]
        [Tooltip("If true, Level 0 (first-time tutorial) does not consume energy.")]
        public bool IsTutorialFree = true;

        [Header("Rewarded Ad Refill")]
        [Tooltip("Offer +1 Energy for watching one rewarded ad when the player has too little energy to start.")]
        [FormerlySerializedAs("EnableRewardedAdCoinPrompt")]
        public bool EnableRewardedAdRefillPrompt = true;
    }
}
