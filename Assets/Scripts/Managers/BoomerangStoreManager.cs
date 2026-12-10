using System;
using System.Collections.Generic;
using Data.UnityObject;
using Data.ValueObject;
using Enums;
using Extensions;
using Signals;
using UnityEngine;

namespace Managers
{
    public class BoomerangStoreManager : MonoSingleton<BoomerangStoreManager>
    {
        #region Self Variables

        #region Serialized Variables
        [SerializeField] private CD_Boomerangs cdBoomerangs;
        #endregion

        #region Private Variables
        private const string SaveFileName = "SaveFile.es3";
        private const string SelectedItemKey = "SelectedItem";
        private const string BuyItemKey = "BuyItem";

        private List<int> _ownershipList = new List<int>();
        private int _selectedItemId = 0;
        private bool _isAdUnlockPending;
        #endregion

        #endregion

        #region Public Properties
        public CD_Boomerangs Config => cdBoomerangs;
        public int SelectedItemId => _selectedItemId;
        public bool IsAdUnlockPending => _isAdUnlockPending;
        public BoomerangItemData CurrentBoomerangData
        {
            get
            {
                if (cdBoomerangs == null)
                {
                    cdBoomerangs = Resources.Load<CD_Boomerangs>("Data/CD_Boomerangs");
                }
                return cdBoomerangs != null ? cdBoomerangs.GetBoomerang(_selectedItemId) : null;
            }
        }
        #endregion

        protected override void Awake()
        {
            base.Awake();
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            if (cdBoomerangs == null)
            {
                cdBoomerangs = Resources.Load<CD_Boomerangs>("Data/CD_Boomerangs");
            }

            LoadData();
        }

        #region Event Subscription
        private void SubscribeEvents()
        {
            SaveSignals.Instance.onInitializeBoughtItems += OnInitializeBoughtItems;
            BoomerangSignals.Instance.onIsBoomerangUnlocked += IsBoomerangUnlocked;
            BoomerangSignals.Instance.onIsTierUnlocked += IsTierUnlocked;
            BoomerangSignals.Instance.onGetBoomerangUnlockLevel += GetUnlockLevel;
        }

        private void UnsubscribeEvents()
        {
            if (SaveSignals.Instance != null)
            {
                SaveSignals.Instance.onInitializeBoughtItems -= OnInitializeBoughtItems;
            }

            if (BoomerangSignals.Instance != null)
            {
                BoomerangSignals.Instance.onIsBoomerangUnlocked -= IsBoomerangUnlocked;
                BoomerangSignals.Instance.onIsTierUnlocked -= IsTierUnlocked;
                BoomerangSignals.Instance.onGetBoomerangUnlockLevel -= GetUnlockLevel;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            UnsubscribeEvents();
        }
        #endregion

        private void Start()
        {
            // Broadcast initial equipped weapon
            BoomerangSignals.Instance.onSelectBoomerang?.Invoke(_selectedItemId);
        }

        private void LoadData()
        {
            // 1. Load ownership list
            try
            {
                if (ES3.KeyExists(BuyItemKey, SaveFileName))
                {
                    _ownershipList = ES3.Load<List<int>>(BuyItemKey, SaveFileName, new List<int>());
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BoomerangStoreManager] Failed to load {BuyItemKey}: {e.Message}");
            }

            EnsureOwnershipListLength();

            // 2. Load equipped item index
            try
            {
                if (ES3.KeyExists(SelectedItemKey, SaveFileName))
                {
                    _selectedItemId = ES3.Load<int>(SelectedItemKey, SaveFileName, 0);
                }
                else
                {
                    _selectedItemId = 0;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BoomerangStoreManager] Failed to load {SelectedItemKey}: {e.Message}");
                _selectedItemId = 0;
            }

            // Fallback: if selected item is invalid or not owned, fallback to 0
            if (!IsOwned(_selectedItemId))
            {
                _selectedItemId = 0;
                _ownershipList[0] = 1;
            }
        }

        private void EnsureOwnershipListLength()
        {
            int requiredCount = (cdBoomerangs != null && cdBoomerangs.Boomerangs != null) 
                ? Mathf.Max(5, cdBoomerangs.Boomerangs.Count) 
                : 5;

            if (_ownershipList == null)
            {
                _ownershipList = new List<int>();
            }

            while (_ownershipList.Count < requiredCount)
            {
                _ownershipList.Add(0);
            }

            // Starter boomerang (index 0) is always owned
            if (_ownershipList[0] < 1)
            {
                _ownershipList[0] = 1;
            }
        }

        private void OnInitializeBoughtItems(List<int> levels)
        {
            if (levels == null || levels.Count == 0)
            {
                return;
            }

            for (int i = 0; i < levels.Count; i++)
            {
                if (i < _ownershipList.Count)
                {
                    if (levels[i] > 0)
                    {
                        _ownershipList[i] = levels[i];
                    }
                }
                else
                {
                    _ownershipList.Add(levels[i]);
                }
            }

            EnsureOwnershipListLength();
        }

        public int GetCurrentPlayerLevel()
        {
            int level = LevelSignals.Instance.onGetMaxReachedLevelId();
            if (level > 0)
            {
                return level;
            }

            try
            {
                if (ES3.KeyExists("Level", SaveFileName))
                {
                    return ES3.Load<int>("Level", SaveFileName, 0);
                }
                if (ES3.KeyExists("Level"))
                {
                    return ES3.Load<int>("Level", 0);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BoomerangStoreManager] Failed to load Level from ES3: {e.Message}");
            }

            return 0;
        }

        public bool IsTierUnlocked(BoomerangTierEnums tier)
        {
            int currentLevel = GetCurrentPlayerLevel();
            int requiredLevel = cdBoomerangs != null 
                ? cdBoomerangs.GetRequiredUnlockLevel(tier) 
                : BoomerangItemData.GetDefaultTierUnlockLevel(tier);

            return currentLevel >= requiredLevel;
        }

        public int GetUnlockLevel(int id)
        {
            BoomerangItemData data = GetBoomerangData(id);
            if (data == null)
            {
                return 0;
            }

            return data.GetUnlockLevel(cdBoomerangs);
        }

        public int GetTierUnlockLevel(BoomerangTierEnums tier)
        {
            return cdBoomerangs != null 
                ? cdBoomerangs.GetRequiredUnlockLevel(tier) 
                : BoomerangItemData.GetDefaultTierUnlockLevel(tier);
        }

        public (bool IsOwned, bool IsUnlocked, int UnlockLevel) GetAvailability(BoomerangItemData data, int playerLevel)
        {
            bool isOwned = IsOwned(data.Id);
            int unlockLevel = data.GetUnlockLevel(cdBoomerangs);
            return (isOwned, isOwned || playerLevel >= unlockLevel, unlockLevel);
        }

        public bool IsBoomerangUnlocked(int id)
        {
            // Starter boomerang is always unlocked
            if (id == 0)
            {
                return true;
            }

            // Already owned weapons are always unlocked to preserve player progression
            if (IsOwned(id))
            {
                return true;
            }

            BoomerangItemData data = GetBoomerangData(id);
            if (data == null)
            {
                return false;
            }

            return GetAvailability(data, GetCurrentPlayerLevel()).IsUnlocked;
        }

        public bool IsOwned(int id)
        {
            EnsureOwnershipListLength();
            if (id >= 0 && id < _ownershipList.Count)
            {
                return _ownershipList[id] >= 1;
            }
            return id == 0;
        }

        public bool IsEquipped(int id)
        {
            return _selectedItemId == id;
        }

        public bool CanAfford(int id)
        {
            BoomerangItemData data = cdBoomerangs != null ? cdBoomerangs.GetBoomerang(id) : null;
            if (data == null || data.PurchaseMethod != BoomerangPurchaseMethod.Coins)
            {
                return false;
            }

            int currentMoney = ScoreSignals.Instance.onGetMoney != null ? ScoreSignals.Instance.onGetMoney() : 0;
            return currentMoney >= data.Price;
        }

        public bool TryBuyBoomerang(int id)
        {
            if (IsOwned(id))
            {
                SelectBoomerang(id);
                return true;
            }

            if (!IsBoomerangUnlocked(id))
            {
                Debug.LogWarning($"[BoomerangStoreManager] Boomerang {id} is locked by level requirement.");
                return false;
            }

            BoomerangItemData data = cdBoomerangs != null ? cdBoomerangs.GetBoomerang(id) : null;
            if (data == null || data.PurchaseMethod != BoomerangPurchaseMethod.Coins)
            {
                return false;
            }

            int currentMoney = ScoreSignals.Instance.onGetMoney != null ? ScoreSignals.Instance.onGetMoney() : 0;
            if (currentMoney < data.Price || !TryGrantOwnership(id))
            {
                return false;
            }

            // Deduct money
            ScoreSignals.Instance.onScoreDecrease?.Invoke(ScoreTypeEnums.Money, data.Price);

            // Automatically equip purchased boomerang
            SelectBoomerang(id);
            BoomerangSignals.Instance.onBoomerangAcquired.Invoke(id);

            return true;
        }

        public bool TryUnlockBoomerangWithAd(int id)
        {
            if (_isAdUnlockPending || IsOwned(id) || !IsBoomerangUnlocked(id) ||
                GetBoomerangData(id).PurchaseMethod != BoomerangPurchaseMethod.RewardedAd)
            {
                return false;
            }

            _isAdUnlockPending = true;
            BoomerangSignals.Instance.onBoomerangAdUnlockStateChanged.Invoke(id);
            AdSignals.Instance.onShowRewardedAd.Invoke(
                () => CompleteAdUnlock(id, rewardEarned: true),
                () => CompleteAdUnlock(id, rewardEarned: false));
            return true;
        }

        private void CompleteAdUnlock(int id, bool rewardEarned)
        {
            bool acquired = rewardEarned && !IsOwned(id) && TryGrantOwnership(id);
            _isAdUnlockPending = false;
            BoomerangSignals.Instance.onBoomerangAdUnlockStateChanged.Invoke(id);
            if (acquired)
            {
                BoomerangSignals.Instance.onBoomerangAcquired.Invoke(id);
            }
        }

        private bool TryGrantOwnership(int id)
        {
            EnsureOwnershipListLength();
            int previousOwnership = _ownershipList[id];
            _ownershipList[id] = 1;

            try
            {
                ES3.Save(BuyItemKey, _ownershipList, SaveFileName);
            }
            catch (Exception e)
            {
                _ownershipList[id] = previousOwnership;
                Debug.LogError($"[BoomerangStoreManager] Failed to save {BuyItemKey}: {e.Message}");
                return false;
            }

            try
            {
                SaveSignals.Instance.onBuyItem?.Invoke(_ownershipList, SaveLoadStates.BuyItem, SaveFiles.SaveFile);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BoomerangStoreManager] Failed to notify listeners for {BuyItemKey}: {e.Message}");
            }

            return true;
        }

        public void SelectBoomerang(int id)
        {
            if (!IsOwned(id))
            {
                return;
            }

            _selectedItemId = id;

            // Save selected item
            try
            {
                ES3.Save(SelectedItemKey, _selectedItemId, SaveFileName);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BoomerangStoreManager] Failed to save {SelectedItemKey}: {e.Message}");
            }

            // Notify systems
            BoomerangSignals.Instance.onSelectBoomerang?.Invoke(_selectedItemId);
            BoomerangSignals.Instance.onBoomerangStatsChanged?.Invoke();
        }

        public BoomerangItemData GetBoomerangData(int id)
        {
            return cdBoomerangs != null ? cdBoomerangs.GetBoomerang(id) : null;
        }
    }
}
