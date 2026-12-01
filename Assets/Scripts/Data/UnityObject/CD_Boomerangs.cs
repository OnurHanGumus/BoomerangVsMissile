using System.Collections.Generic;
using Data.ValueObject;
using Enums;
using UnityEngine;

namespace Data.UnityObject
{
    [CreateAssetMenu(fileName = "CD_Boomerangs", menuName = "Boomerang/CD_Boomerangs", order = 1)]
    public class CD_Boomerangs : ScriptableObject
    {
        [Header("Tier Level Requirements")]
        public int Tier1UnlockLevel = 0;
        public int Tier2UnlockLevel = 35;
        public int Tier3UnlockLevel = 160;
        public int Tier4UnlockLevel = 400;
        public int Tier5UnlockLevel = 650;
        public int Tier6UnlockLevel = 950;
        public int Tier7UnlockLevel = 1300;
        public int Tier8UnlockLevel = 1700;
        public int Tier9UnlockLevel = 1700;
        public int Tier10UnlockLevel = 1700;

        [Header("Boomerang Catalog")]
        public List<CD_BoomerangItem> Boomerangs = new List<CD_BoomerangItem>();

        public int GetRequiredUnlockLevel(BoomerangTierEnums tier)
        {
            switch (tier)
            {
                case BoomerangTierEnums.Tier1:
                    return Tier1UnlockLevel;
                case BoomerangTierEnums.Tier2:
                    return Tier2UnlockLevel;
                case BoomerangTierEnums.Tier3:
                    return Tier3UnlockLevel;
                case BoomerangTierEnums.Tier4:
                    return Tier4UnlockLevel;
                case BoomerangTierEnums.Tier5:
                    return Tier5UnlockLevel;
                case BoomerangTierEnums.Tier6:
                    return Tier6UnlockLevel;
                case BoomerangTierEnums.Tier7:
                    return Tier7UnlockLevel;
                case BoomerangTierEnums.Tier8:
                    return Tier8UnlockLevel;
                case BoomerangTierEnums.Tier9:
                    return Tier9UnlockLevel;
                case BoomerangTierEnums.Tier10:
                    return Tier10UnlockLevel;
                default:
                    return 0;
            }
        }

        public BoomerangItemData GetBoomerang(int id)
        {
            CD_BoomerangItem item = GetBoomerangAsset(id);
            return item != null ? item.Data : null;
        }

        public CD_BoomerangItem GetBoomerangAsset(int id)
        {
            if (Boomerangs == null)
            {
                return null;
            }

            for (int i = 0; i < Boomerangs.Count; i++)
            {
                CD_BoomerangItem item = Boomerangs[i];
                if (item != null && item.Data.Id == id)
                {
                    return item;
                }
            }

            return null;
        }
    }
}
