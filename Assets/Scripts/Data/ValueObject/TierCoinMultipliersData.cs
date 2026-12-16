using System;
using Enums;
using UnityEngine;

namespace Data.ValueObject
{
    [Serializable]
    public class TierCoinMultipliersData
    {
        [Min(1)] public int Tier1 = 1;
        [Min(1)] public int Tier2 = 1;
        [Min(1)] public int Tier3 = 1;
        [Min(1)] public int Tier4 = 1;
        [Min(1)] public int Tier5 = 1;
        [Min(1)] public int Tier6 = 1;
        [Min(1)] public int Tier7 = 1;
        [Min(1)] public int Tier8 = 1;
        [Min(1)] public int Tier9 = 1;
        [Min(1)] public int Tier10 = 1;

        public int GetMultiplier(BoomerangTierEnums tier) => tier switch
        {
            BoomerangTierEnums.Tier1 => Tier1,
            BoomerangTierEnums.Tier2 => Tier2,
            BoomerangTierEnums.Tier3 => Tier3,
            BoomerangTierEnums.Tier4 => Tier4,
            BoomerangTierEnums.Tier5 => Tier5,
            BoomerangTierEnums.Tier6 => Tier6,
            BoomerangTierEnums.Tier7 => Tier7,
            BoomerangTierEnums.Tier8 => Tier8,
            BoomerangTierEnums.Tier9 => Tier9,
            BoomerangTierEnums.Tier10 => Tier10,
            _ => throw new ArgumentOutOfRangeException(nameof(tier))
        };
    }
}
