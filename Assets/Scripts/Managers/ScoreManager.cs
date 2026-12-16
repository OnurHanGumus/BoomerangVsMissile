using System;
using System.Collections.Generic;
using Commands;
using Controllers;
using Data.UnityObject;
using Data.ValueObject;
using Extensions;
using Keys;
using Signals;
using UnityEngine;
using Enums;

namespace Managers
{
    public class ScoreManager : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables
        public int Money
        {
            get { return _money; }
            set
            {
                _money = value;
                UISignals.Instance.onSetChangedText?.Invoke(ScoreTypeEnums.Money, Money);
            }
        }
        #endregion

        #region Serialized Variables

        #endregion

        #region Private Variables
        private ThrowBonusController _throwBonuses;
        private LevelRewardData _levelRewardData;
        private int _money;
        private int _lastLevelReward;
        private int _rewardOfferLevelId = -1;
        private int _winsSinceRewardOffer;
        private int RewardOfferInterval => Mathf.Max(2, _levelRewardData.RewardedAdClearInterval);
        #endregion

        #endregion

        private void Awake()
        {
            Init();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Init()
        {
            _levelRewardData = GetLevelRewardData();
            _throwBonuses = new ThrowBonusController(Resources.Load<CD_Money>("Data/CD_Money").Data,
                GameObject.FindWithTag("SafeArea").GetComponent<Collider>());
            Money = SaveSignals.Instance.onGetScore(SaveLoadStates.Money, SaveFiles.SaveFile);
        }

        private void Start()
        {
            // Older saves scheduled offers by first clears. Carry that progress into the win counter.
            int lastClaimedLevel = SaveSignals.Instance.onGetIntWithDefault(
                SaveLoadStates.LastRewardedClearLevel, -1, SaveFiles.SaveFile);
            int previousWins = Mathf.Max(LevelSignals.Instance.onGetMaxReachedLevelId(), lastClaimedLevel + 1);
            _winsSinceRewardOffer = SaveSignals.Instance.onGetIntWithDefault(
                SaveLoadStates.WinsSinceRewardOffer, previousWins, SaveFiles.SaveFile) % RewardOfferInterval;
        }

        private LevelRewardData GetLevelRewardData() => Resources.Load<CD_LevelReward>("Data/CD_LevelReward").Data;

        #region Event Subscription

        private void SubscribeEvents()
        {
            BoomerangSignals.Instance.onBoomerangThrown += _throwBonuses.BeginThrow;
            BoomerangSignals.Instance.onBoomerangHasReturned += GrantThrowBonuses;
            MissileSignals.Instance.onRecallHit += _throwBonuses.OnRecallHit;
            MissileSignals.Instance.onPlayerMissileKill += _throwBonuses.OnPlayerMissileKill;
            CoreGameSignals.Instance.onLevelFailed += GrantThrowBonuses;
            ScoreSignals.Instance.onScoreIncrease += OnScoreIncrease;
            ScoreSignals.Instance.onScoreDecrease += OnScoreDecrease;
            ScoreSignals.Instance.onGetMoney += OnGetMoney;
            ScoreSignals.Instance.onGetLastLevelReward += OnGetLastLevelReward;
            ScoreSignals.Instance.onGetLevelRewardBoostTotal += GetLevelRewardBoostTotal;
            ScoreSignals.Instance.onTryClaimLevelRewardBoost += TryClaimLevelRewardBoost;
            ScoreSignals.Instance.onGrantLevelReward += OnGrantLevelReward;
            FortuneWheelSignals.Instance.onGrantWheelCoins += OnGrantWheelCoins;
            CoreGameSignals.Instance.onRestartLevel += OnRestartLevel;
        }

        private void UnsubscribeEvents()
        {
            BoomerangSignals.Instance.onBoomerangThrown -= _throwBonuses.BeginThrow;
            BoomerangSignals.Instance.onBoomerangHasReturned -= GrantThrowBonuses;
            MissileSignals.Instance.onRecallHit -= _throwBonuses.OnRecallHit;
            MissileSignals.Instance.onPlayerMissileKill -= _throwBonuses.OnPlayerMissileKill;
            CoreGameSignals.Instance.onLevelFailed -= GrantThrowBonuses;
            ScoreSignals.Instance.onScoreIncrease -= OnScoreIncrease;
            ScoreSignals.Instance.onScoreDecrease -= OnScoreDecrease;
            ScoreSignals.Instance.onGetMoney -= OnGetMoney;
            ScoreSignals.Instance.onGetLastLevelReward -= OnGetLastLevelReward;
            ScoreSignals.Instance.onGetLevelRewardBoostTotal -= GetLevelRewardBoostTotal;
            ScoreSignals.Instance.onTryClaimLevelRewardBoost -= TryClaimLevelRewardBoost;
            ScoreSignals.Instance.onGrantLevelReward -= OnGrantLevelReward;
            FortuneWheelSignals.Instance.onGrantWheelCoins -= OnGrantWheelCoins;
            CoreGameSignals.Instance.onRestartLevel -= OnRestartLevel;
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        #endregion

        private void GrantThrowBonuses() => GrantThrowBonuses(showFeedback: true);

        private void GrantThrowBonuses(bool showFeedback)
        {
            ThrowBonusData bonus = _throwBonuses.FinishThrow();
            if (bonus.TotalCoins <= 0) return;

            OnScoreIncrease(ScoreTypeEnums.Money, bonus.TotalCoins);
            if (showFeedback)
            {
                ScoreSignals.Instance.onThrowBonusGranted(bonus);
            }
        }

        private void OnGrantLevelReward(int currentLevel, int unlockedLevelId)
        {
            GrantThrowBonuses();
            _lastLevelReward = _levelRewardData.GetRewardForLevel(currentLevel);
            _winsSinceRewardOffer = (_winsSinceRewardOffer + 1) % RewardOfferInterval;
            int newBalance = Money + _lastLevelReward;
            SaveSignals.Instance.onSaveLevelClear(unlockedLevelId, newBalance, _winsSinceRewardOffer);
            _rewardOfferLevelId = _winsSinceRewardOffer == 0 ? currentLevel : -1;
            Money = newBalance;
            ScoreSignals.Instance.onLevelRewardGranted(_lastLevelReward);
        }

        private int GetLevelRewardBoostTotal()
        {
            if (_rewardOfferLevelId < 0 || _lastLevelReward <= 0)
            {
                return 0;
            }

            long total = (long)_lastLevelReward * Mathf.Max(2, _levelRewardData.RewardedAdMultiplier);
            long boostedBalance = Money + total - _lastLevelReward;
            return total <= int.MaxValue && boostedBalance <= int.MaxValue ? (int)total : 0;
        }

        private int TryClaimLevelRewardBoost(int levelId)
        {
            int total = GetLevelRewardBoostTotal();
            if (total == 0 || levelId != _rewardOfferLevelId)
            {
                return 0;
            }

            int newBalance = Money + (total - _lastLevelReward);
            SaveSignals.Instance.onSaveLevelRewardBoost(_rewardOfferLevelId, newBalance);
            _rewardOfferLevelId = -1;
            Money = newBalance;
            ScoreSignals.Instance.onLevelRewardBoostClaimed();
            return total;
        }

        private int OnGetLastLevelReward()
        {
            return _lastLevelReward;
        }

        private void OnScoreIncrease(ScoreTypeEnums type, int amount)
        {
            Money += amount;
            SaveSignals.Instance.onSave(Money, SaveLoadStates.Money, SaveFiles.SaveFile);
        }

        private void OnScoreDecrease(ScoreTypeEnums type, int amount)
        {
            Money -= amount;
            SaveSignals.Instance.onSave(Money, SaveLoadStates.Money, SaveFiles.SaveFile);
        }

        private void OnGrantWheelCoins(int amount, long spinUtcTicks)
        {
            int newBalance = Money + amount;
            SaveSignals.Instance.onSaveWheelCoins(newBalance, spinUtcTicks);
            Money = newBalance;
        }

        private int OnGetMoney()
        {
            return Money;
        }

        private void OnRestartLevel()
        {
            GrantThrowBonuses(showFeedback: false);
            _lastLevelReward = 0;
            _rewardOfferLevelId = -1;
        }
    }
}
