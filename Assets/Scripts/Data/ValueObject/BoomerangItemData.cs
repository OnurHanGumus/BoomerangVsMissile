using Enums;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data.ValueObject
{
    [Serializable]
    public class BoomerangItemData
    {
        public const float MinSpeed = 3f;
        public const float MaxSpeed = 30f;
        public const float MinReturnSpeedMultiplier = 1f;
        public const float MaxReturnSpeedMultiplier = 6f;
        public const int MinDamage = 1;
        public const int MaxDamage = 10;
        public const float MinSizeMultiplier = 0.5f;
        public const float MaxSizeMultiplier = 3f;

        public int Id;
        public string Title;
        [TextArea(2, 3)]
        public string Description;
        public int Price;
        public BoomerangPurchaseMethod PurchaseMethod;
        public Sprite Icon;
        public GameObject Prefab;

        [Header("Weapon Stats")]
        [Range(MinSpeed, MaxSpeed)] public float Speed = 5f;
        [Range(MinReturnSpeedMultiplier, MaxReturnSpeedMultiplier)] public float ReturnSpeedMultiplier = 1.25f;
        [Range(MinDamage, MaxDamage)] public int Damage = 1;
        [Range(MinSizeMultiplier, MaxSizeMultiplier)] public float SizeMultiplier = 1f;
        public BoomerangTierEnums Tier;

        [Header("Unlock Requirements")]
        [Tooltip("Optional custom level requirement. Set to -1 to inherit tier unlock level.")]
        public int CustomUnlockLevel = -1;

        public int GetUnlockLevel(UnityObject.CD_Boomerangs config = null)
        {
            if (CustomUnlockLevel >= 0)
            {
                return CustomUnlockLevel;
            }

            if (config != null)
            {
                return config.GetRequiredUnlockLevel(Tier);
            }

            return GetDefaultTierUnlockLevel(Tier);
        }

        public static int GetDefaultTierUnlockLevel(BoomerangTierEnums tier)
        {
            switch (tier)
            {
                case BoomerangTierEnums.Tier1:
                    return 0;
                case BoomerangTierEnums.Tier2:
                    return 35;
                case BoomerangTierEnums.Tier3:
                    return 160;
                case BoomerangTierEnums.Tier4:
                    return 400;
                case BoomerangTierEnums.Tier5:
                    return 650;
                case BoomerangTierEnums.Tier6:
                    return 950;
                case BoomerangTierEnums.Tier7:
                    return 1300;
                case BoomerangTierEnums.Tier8:
                case BoomerangTierEnums.Tier9:
                case BoomerangTierEnums.Tier10:
                    return 1700;
                default:
                    return 0;
            }
        }

        [Header("Visual Theme")]
        public Color ThemeColor = Color.cyan;

        [Header("Hand Grip Transform")]
        public Vector3 HandLocalPosition = new Vector3(0.106f, 0.425f, -0.144f);
        public Vector3 HandLocalEulerAngles = new Vector3(19.138f, 52.601f, -105.943f);
    }
}
