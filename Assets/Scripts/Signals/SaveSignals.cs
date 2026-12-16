using System;
using System.Collections;
using System.Collections.Generic;
using Enums;
using UnityEngine;
using UnityEngine.Events;
using Extensions;

namespace Signals
{
    public class SaveSignals : MonoSingleton<SaveSignals>
    {
        public UnityAction<int, SaveLoadStates, SaveFiles> onSave = delegate { };
        public UnityAction<int, int, int> onSaveLevelClear = delegate { };
        public UnityAction<int, int> onSaveLevelRewardBoost = delegate { };
        public UnityAction<int, long> onSaveWheelCoins = delegate { };
        public UnityAction<int, long, long> onSaveWheelEnergy = delegate { };
        public UnityAction<long, SaveLoadStates, SaveFiles> onSaveLong = delegate { };
        public UnityAction<int, SaveLoadStates, SaveFiles> onChangeSoundState = delegate { };
        public UnityAction<int, SaveLoadStates, SaveFiles> onChangePitchState = delegate { };
        public UnityAction<float, SaveLoadStates, SaveFiles> onChangeMusicVolume = delegate { };
        public UnityAction<string, SaveLoadStates, SaveFiles> onChangeLanguage = delegate { };
        public UnityAction<List<int>, SaveLoadStates, SaveFiles> onBuyItem = delegate { };
        public UnityAction<List<int>> onInitializeBoughtItems = delegate { };

        public Func<SaveLoadStates, SaveFiles, int> onGetScore = delegate { return 0; };
        public Func<SaveLoadStates, int, SaveFiles, int> onGetIntWithDefault = delegate (SaveLoadStates state, int defaultValue, SaveFiles file) { return defaultValue; };
        public Func<SaveLoadStates, SaveFiles, long> onGetLong = delegate { return 0L; };
        public Func<SaveLoadStates, SaveFiles, int> onGetSoundState = delegate { return 1; };
        public Func<SaveLoadStates, SaveFiles, int> onGetPitchState = delegate { return 1; };
        public Func<SaveLoadStates, SaveFiles, float> onGetMusicVolume = delegate { return 0.2f; };
        public Func<SaveLoadStates, SaveFiles, string> onGetLanguage = delegate { return string.Empty; };
        public Func<SaveLoadStates, SaveFiles, bool> onHasSavedKey = delegate { return false; };
        //public Func<SaveLoadStates, SaveFiles, List<int>> onGetItem = delegate { return null; };




    }
}
