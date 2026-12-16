using System;
using Controllers;
using Data.UnityObject;
using Data.ValueObject;
using Enums;
using Extensions;
using Keys;
using Signals;
using UnityEngine;

namespace Managers
{
    public class LevelManager : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables


        #endregion

        #region Serialized Variables

        [Space] [SerializeField] private GameObject levelHolder;
        [SerializeField] private LevelLoaderCommand levelLoader;
        [SerializeField] private ClearActiveLevelCommand levelClearer;

        #endregion

        #region Private Variables

        private static readonly string[] _levelPrefabPaths =
        {
            "Levels/1",
            "Levels/2",
            "Levels/3",
            "Levels/4",
            "Levels/5",
            "Levels/6",
            "Levels/7"
        };

        private int _maxReachedLevelId;
        private int _currentLevelId;
        private LevelData _data;
        private int _currentModdedLevel = 0;
        private int _nextLevelId = -1;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            _maxReachedLevelId = GetActiveLevel();
            _currentLevelId = _maxReachedLevelId;
            _data = GetData();
        }

        private LevelData GetData() => Resources.Load<CD_Level>("Data/CD_Level").Data;
        private int GetActiveLevel()
        {
            if (!ES3.FileExists()) return 0;
            return ES3.KeyExists("Level") ? ES3.Load<int>("Level") : 0;
        }

        #region Event Subscription

        private void SubscribeEvents()
        {
            CoreGameSignals.Instance.onLevelInitialize += OnInitializeLevel;
            CoreGameSignals.Instance.onClearActiveLevel += OnClearActiveLevel;
            CoreGameSignals.Instance.onNextLevel += OnNextLevel;
            CoreGameSignals.Instance.onLevelSuccessful += OnLevelSuccessful;
            CoreGameSignals.Instance.onRestartLevel += OnRestartLevel;
            LevelSignals.Instance.onGetLevelId += OnGetLevelId;
            LevelSignals.Instance.onGetMaxReachedLevelId += OnGetMaxReachedLevelId;
            LevelSignals.Instance.onGetCurrentModdedLevel += OnGetModdedLevel;
            LevelSignals.Instance.onPreviousLevelOpened += OnPreviousLevelOpened;
        }

        private void UnsubscribeEvents()
        {
            CoreGameSignals.Instance.onLevelInitialize -= OnInitializeLevel;
            CoreGameSignals.Instance.onClearActiveLevel -= OnClearActiveLevel;
            CoreGameSignals.Instance.onNextLevel -= OnNextLevel;
            CoreGameSignals.Instance.onLevelSuccessful -= OnLevelSuccessful;
            CoreGameSignals.Instance.onRestartLevel -= OnRestartLevel;
            LevelSignals.Instance.onGetLevelId -= OnGetLevelId;
            LevelSignals.Instance.onGetMaxReachedLevelId -= OnGetMaxReachedLevelId;
            LevelSignals.Instance.onGetCurrentModdedLevel -= OnGetModdedLevel;
            LevelSignals.Instance.onPreviousLevelOpened -= OnPreviousLevelOpened;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void OnLevelSuccessful()
        {
            if (_nextLevelId >= 0) return;

            // Save the unlock with the reward, keeping this attempt's IDs for tutorial and win UI listeners.
            _nextLevelId = _currentLevelId == _maxReachedLevelId ? _maxReachedLevelId + 1 : _maxReachedLevelId;
            ScoreSignals.Instance.onGrantLevelReward(_currentLevelId, _nextLevelId);
        }

        #endregion

        private void Start()
        {
            OnInitializeLevel();
        }

        private void OnEnable()
        {
            Debug.Log(_currentLevelId);
        }

        private void OnNextLevel()
        {
            if (_nextLevelId < 0) return;

            _currentLevelId = _nextLevelId;
            CoreGameSignals.Instance.onRestartLevel();
        }

        private void OnPreviousLevelOpened(int levelId)
        {
            _currentLevelId = levelId;
            CoreGameSignals.Instance.onRestartLevel();
        }

        private void OnRestartLevel()
        {
            // Any exit from the results screen must retain the already saved unlock.
            if (_nextLevelId >= 0)
            {
                _maxReachedLevelId = _nextLevelId;
                _nextLevelId = -1;
            }

            CoreGameSignals.Instance.onClearActiveLevel();
            CoreGameSignals.Instance.onReset();
            CoreGameSignals.Instance.onLevelInitialize();
        }

        private int OnGetLevelId()
        {
            return _currentLevelId;
        }

        private int OnGetMaxReachedLevelId()
        {
            return _maxReachedLevelId;
        }

        private void OnInitializeLevel()
        {
            int environmentIndex = _currentLevelId % _levelPrefabPaths.Length;
            GameObject prefab = Resources.Load<GameObject>(_levelPrefabPaths[environmentIndex]);
            _currentModdedLevel = environmentIndex;
            levelLoader.InitializeLevel(prefab, levelHolder.transform);
            LevelSignals.Instance.onLevelLoaded(environmentIndex);
            TutorialSignals.Instance.onTutorialActive(_maxReachedLevelId == 0 && _currentLevelId == 0);
        }

        private int OnGetModdedLevel()
        {
            return _currentModdedLevel;
        }

        private void OnClearActiveLevel()
        {
            levelClearer.ClearActiveLevel(levelHolder.transform);
        }
    }
}
