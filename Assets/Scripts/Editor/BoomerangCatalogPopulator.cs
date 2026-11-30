using System.Collections.Generic;
using Data.UnityObject;
using Data.ValueObject;
using Enums;
using UnityEditor;
using UnityEngine;

namespace BoomerangEditor
{
    public static class BoomerangCatalogPopulator
    {
        private const string BoomerangItemsFolder = "Assets/Resources/Data/Boomerangs";

        [MenuItem("Tools/Boomerang/Populate Missing Boomerangs")]
        public static void PopulateMissingBoomerangs()
        {
            string assetPath = "Assets/Resources/Data/CD_Boomerangs.asset";
            CD_Boomerangs cd = AssetDatabase.LoadAssetAtPath<CD_Boomerangs>(assetPath);
            if (cd == null)
            {
                Debug.LogError("Could not load CD_Boomerangs.asset");
                return;
            }

            HashSet<int> existingIds = new HashSet<int>();
            HashSet<GameObject> existingPrefabs = new HashSet<GameObject>();
            foreach (CD_BoomerangItem itemAsset in cd.Boomerangs)
            {
                BoomerangItemData item = itemAsset.Data;
                existingIds.Add(item.Id);
                if (item.Prefab != null)
                {
                    existingPrefabs.Add(item.Prefab);
                }
            }

            int addedCount = 0;
            for (int i = 27; i <= 71; i++)
            {
                string prefabPath = $"Assets/Art/Prefabs/Boomerangs/{i}.prefab";
                string iconPath = $"Assets/Art/Sprites/Boomerangs/{i}.png";

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);

                if (prefab == null)
                {
                    Debug.LogWarning($"Missing prefab at {prefabPath}");
                    continue;
                }

                if (existingPrefabs.Contains(prefab) || existingIds.Contains(i))
                {
                    continue;
                }

                BoomerangTierEnums tier = BoomerangTierEnums.Tier4;
                if (i >= 63) tier = BoomerangTierEnums.Tier8;
                else if (i >= 54) tier = BoomerangTierEnums.Tier7;
                else if (i >= 45) tier = BoomerangTierEnums.Tier6;
                else if (i >= 36) tier = BoomerangTierEnums.Tier5;

                BoomerangItemData data = new BoomerangItemData
                {
                    Id = i,
                    Title = $"Boomerang {i}",
                    Description = $"Boomerang {i}",
                    Price = 25000 + (i - 27) * 2000,
                    Icon = icon,
                    Prefab = prefab,
                    Speed = 15f,
                    ReturnSpeedMultiplier = 1.5f,
                    Damage = 5,
                    SizeMultiplier = 1.5f,
                    Tier = tier,
                    CustomUnlockLevel = -1,
                    ThemeColor = Color.cyan
                };

                CD_BoomerangItem itemAsset = ScriptableObject.CreateInstance<CD_BoomerangItem>();
                itemAsset.Data = data;
                string itemPath = AssetDatabase.GenerateUniqueAssetPath($"{BoomerangItemsFolder}/{cd.Boomerangs.Count}.asset");
                AssetDatabase.CreateAsset(itemAsset, itemPath);
                cd.Boomerangs.Add(itemAsset);
                addedCount++;
            }

            EditorUtility.SetDirty(cd);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BoomerangCatalogPopulator] Added {addedCount} boomerangs. Total count: {cd.Boomerangs.Count}");
        }
    }
}
