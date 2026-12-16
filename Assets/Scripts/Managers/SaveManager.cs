using System;
using System.Collections.Generic;
using Commands;
using Signals;
using UnityEngine;
using Enums;

namespace Managers
{
    public class SaveManager : MonoBehaviour
    {
        #region Self Variables
        #region Private Variables

        private LoadGameCommand _loadGameCommand;
        private SaveGameCommand _saveGameCommand;

        #endregion
        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }
        private void Init()
        {
            _loadGameCommand = new LoadGameCommand();
            _saveGameCommand = new SaveGameCommand();
        }

        #region Event Subscription

        private void SubscribeEvents()
        {
            SaveSignals.Instance.onSave += OnSaveData;
            SaveSignals.Instance.onSaveLevelClear += OnSaveLevelClear;
            SaveSignals.Instance.onSaveLevelRewardBoost += OnSaveLevelRewardBoost;
            SaveSignals.Instance.onSaveWheelCoins += OnSaveWheelCoins;
            SaveSignals.Instance.onSaveWheelEnergy += OnSaveWheelEnergy;
            SaveSignals.Instance.onSaveLong += OnSaveLong;
            SaveSignals.Instance.onChangeSoundState += OnSaveData;
            SaveSignals.Instance.onChangePitchState += OnSaveData;
            SaveSignals.Instance.onChangeMusicVolume += OnSaveFloat;
            SaveSignals.Instance.onChangeLanguage += OnSaveString;
            SaveSignals.Instance.onGetScore += OnGetData;
            SaveSignals.Instance.onGetIntWithDefault += OnGetIntWithDefault;
            SaveSignals.Instance.onGetLong += OnGetLong;
            SaveSignals.Instance.onGetSoundState += OnGetData;
            SaveSignals.Instance.onGetPitchState += OnGetData;
            SaveSignals.Instance.onGetMusicVolume += OnGetMusicVolume;
            SaveSignals.Instance.onGetLanguage += OnGetString;
            SaveSignals.Instance.onHasSavedKey += OnHasSavedKey;
            SaveSignals.Instance.onBuyItem += OnSaveList;
        }

        private void UnsubscribeEvents()
        {
            if (SaveSignals.Instance != null)
            {
                SaveSignals.Instance.onSave -= OnSaveData;
                SaveSignals.Instance.onSaveLevelClear -= OnSaveLevelClear;
                SaveSignals.Instance.onSaveLevelRewardBoost -= OnSaveLevelRewardBoost;
                SaveSignals.Instance.onSaveWheelCoins -= OnSaveWheelCoins;
                SaveSignals.Instance.onSaveWheelEnergy -= OnSaveWheelEnergy;
                SaveSignals.Instance.onSaveLong -= OnSaveLong;
                SaveSignals.Instance.onChangeSoundState -= OnSaveData;
                SaveSignals.Instance.onChangePitchState -= OnSaveData;
                SaveSignals.Instance.onChangeMusicVolume -= OnSaveFloat;
                SaveSignals.Instance.onChangeLanguage -= OnSaveString;
                SaveSignals.Instance.onGetScore -= OnGetData;
                SaveSignals.Instance.onGetIntWithDefault -= OnGetIntWithDefault;
                SaveSignals.Instance.onGetLong -= OnGetLong;
                SaveSignals.Instance.onGetSoundState -= OnGetData;
                SaveSignals.Instance.onGetPitchState -= OnGetData;
                SaveSignals.Instance.onGetMusicVolume -= OnGetMusicVolume;
                SaveSignals.Instance.onGetLanguage -= OnGetString;
                SaveSignals.Instance.onHasSavedKey -= OnHasSavedKey;
                SaveSignals.Instance.onBuyItem -= OnSaveList;
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        #endregion

        private void Start()
        {
            SendData();
        }

        private void OnSaveData(int value, SaveLoadStates saveType, SaveFiles saveFiles)
        {
            _saveGameCommand.OnSaveData(saveType, value, saveFiles.ToString());
        }

        private void OnSaveLevelClear(int unlockedLevelId, int money, int winsSinceRewardOffer)
        {
            _saveGameCommand.SaveLevelClear(unlockedLevelId, money, winsSinceRewardOffer, SaveFiles.SaveFile.ToString());
        }

        private void OnSaveLevelRewardBoost(int levelId, int money)
        {
            _saveGameCommand.SaveLevelRewardBoost(levelId, money, SaveFiles.SaveFile.ToString());
        }

        private void OnSaveWheelCoins(int money, long spinUtcTicks)
        {
            _saveGameCommand.SaveWheelCoins(money, spinUtcTicks, SaveFiles.SaveFile.ToString());
        }

        private void OnSaveWheelEnergy(int energy, long nextRestoreUtcTicks, long spinUtcTicks)
        {
            _saveGameCommand.SaveWheelEnergy(energy, nextRestoreUtcTicks, spinUtcTicks, SaveFiles.SaveFile.ToString());
        }

        private void OnSaveLong(long value, SaveLoadStates saveType, SaveFiles saveFiles)
        {
            _saveGameCommand.OnSaveLong(saveType, value, saveFiles.ToString());
        }

        private void OnSaveFloat(float value, SaveLoadStates saveType, SaveFiles saveFiles)
        {
            _saveGameCommand.OnSaveFloat(saveType, value, saveFiles.ToString());
        }

        private void OnSaveString(string value, SaveLoadStates saveType, SaveFiles saveFiles)
        {
            _saveGameCommand.OnSaveString(saveType, value, saveFiles.ToString());
        }

        private int OnGetData(SaveLoadStates state, SaveFiles file)
        {
            return _loadGameCommand.OnLoadGameData(state, file.ToString());
        }

        private int OnGetIntWithDefault(SaveLoadStates state, int defaultValue, SaveFiles file)
        {
            return _loadGameCommand.OnLoadGameDataWithDefault(state, defaultValue, file.ToString());
        }

        private long OnGetLong(SaveLoadStates state, SaveFiles file)
        {
            return _loadGameCommand.OnLoadLong(state, 0L, file.ToString());
        }

        private float OnGetMusicVolume(SaveLoadStates state, SaveFiles file)
        {
            return _loadGameCommand.OnLoadFloat(state, 0.2f, file.ToString());
        }

        private string OnGetString(SaveLoadStates state, SaveFiles file)
        {
            return _loadGameCommand.OnLoadString(state, string.Empty, file.ToString());
        }

        private bool OnHasSavedKey(SaveLoadStates state, SaveFiles file)
        {
            return _loadGameCommand.HasKey(state, file.ToString());
        }

        private void OnSaveList(List<int> newList, SaveLoadStates saveType, SaveFiles saveFiles)
        {
            _saveGameCommand.OnSaveList(saveType, newList, saveFiles.ToString());
            SendData();
        }
        private List<int> OnGetList(SaveLoadStates saveType, SaveFiles saveFiles)
        {
            return _loadGameCommand.OnLoadGameList(saveType, saveFiles.ToString());
        }

        private void SendData()
        {
            SaveSignals.Instance.onInitializeBoughtItems?.Invoke(OnGetList(SaveLoadStates.BuyItem, SaveFiles.SaveFile));
        }
    }
}
