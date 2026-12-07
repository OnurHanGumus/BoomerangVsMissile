using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Commands;
using Controllers;
using Controllers.Missile;
using Data.UnityObject;
using Data.ValueObject;
using Enums;
using Signals;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Managers
{
    public class MissileCreatorManager : MonoBehaviour
    {
        #region Self Variables

        #region Public Variables

        #endregion

        #region Serialized Variables
        [SerializeField] private bool isTutorial = true;
        [Header("Spawn Clearance Settings")]
        [SerializeField] private float horizontalClearance = 1.0f;
        [SerializeField] private float verticalClearance = 2.5f;
        [SerializeField] private float spawnRangeX = 5.0f;
        [SerializeField] private int maxPlacementAttempts = 20;
        #endregion

        #region Private Variables
        private MissileLevelData _data;
        private int _levelId;
        private int _index = 0;
        private int _destroyedMissileCount = 0;
        private float _lastPosX = float.MinValue;

        private List<float> _cumulativeWeights;
        private float _totalWeight = 0f;
        private bool _isLevelFailed = false;
        private bool _isLevelCompleted = false;
        private EnumCastCommand _enumCastCommand;
        private int _additionalClusterMissiles = 0;
        private bool _isCreatingContinue = true;
        private readonly List<PoolEnums> _warmupPoolTypes = new List<PoolEnums>();
        private CoreGameSignals _coreGameSignals;
        private LevelSignals _levelSignals;
        private MissileSignals _missileSignals;
        private TutorialSignals _tutorialSignals;
        #endregion

        #endregion

        private void Awake()
        {
            Init();
            SubscribeEvents();
        }

        private void Init()
        {
            _data = GetData();
            _cumulativeWeights = new List<float>(); 
            _enumCastCommand = new EnumCastCommand();
        }

        public MissileLevelData GetData() => Resources.Load<CD_MissileCreator>("Data/CD_MissileCreator").Data;

        #region Event Subscription

        private void SubscribeEvents()
        {
            _coreGameSignals = CoreGameSignals.Instance;
            _levelSignals = LevelSignals.Instance;
            _missileSignals = MissileSignals.Instance;
            _tutorialSignals = TutorialSignals.Instance;

            _coreGameSignals.onPlay += OnPlay;
            _coreGameSignals.onLevelFailed += OnLevelFailed;
            _coreGameSignals.onLevelSuccessful += OnLevelSuccess;
            _coreGameSignals.onRestartLevel += OnRestartLevel;
            _levelSignals.onLevelLoaded += OnLevelLoaded;
            _missileSignals.onMissileDestroyed += OnMissileDestroyed;
            _missileSignals.onExploderMissileCreated += OnExploderMissileCreated;
            _tutorialSignals.onTutorialSatisfied += OnTutorialSatisfied;
            _tutorialSignals.onTutorialActive += OnTutorialActive;
            _tutorialSignals.onSpawnPracticeMissile += SpawnPracticeMissile;
        }

        private void OnDestroy()
        {
            _coreGameSignals.onPlay -= OnPlay;
            _coreGameSignals.onLevelFailed -= OnLevelFailed;
            _coreGameSignals.onLevelSuccessful -= OnLevelSuccess;
            _coreGameSignals.onRestartLevel -= OnRestartLevel;
            _levelSignals.onLevelLoaded -= OnLevelLoaded;
            _missileSignals.onMissileDestroyed -= OnMissileDestroyed;
            _missileSignals.onExploderMissileCreated -= OnExploderMissileCreated;
            _tutorialSignals.onTutorialSatisfied -= OnTutorialSatisfied;
            _tutorialSignals.onTutorialActive -= OnTutorialActive;
            _tutorialSignals.onSpawnPracticeMissile -= SpawnPracticeMissile;
        }

        #endregion

        private IEnumerator InstantiateMissile()
        {
            if (_index >= _data.MissileData[_levelId].MissileCount)
            {
                _isCreatingContinue = false;
                CheckWinCondition();
                yield break;
            }

            int typeIndex = GetMissileType();
            var typeList = _data.MissileData[_levelId].MissileTypeList;

            MissileEnums missileType = typeList[typeIndex];
            if (missileType != MissileEnums.Missile_3_Exploder)
            {
                _index++;
            }

            PoolEnums poolType = _enumCastCommand.EnumToEnum<PoolEnums, MissileEnums>(missileType);
            GameObject missile = PoolSignals.Instance.onGetObject(poolType);

            ClusterMissileCheck(missile);
            SetMissilePosition(missile);
            
            yield return new WaitForSeconds(_data.MissileData[_levelId].MissileCreateOffset);

            if (_index >= _data.MissileData[_levelId].MissileCount)
            {
                _isCreatingContinue = false;
                CheckWinCondition();
                yield break;
            }
            StartCoroutine(InstantiateMissile());
        }

        private void ClusterMissileCheck(GameObject missile)
        {
            if (missile.TryGetComponent<Controllers.Missile.Abilities.ClusterMissileAbility>(out var cluster))
            {
                OnClusterSplit(cluster.ChildCount);
            }
        }

        private void SetMissilePosition(GameObject missile)
        {
            Vector3 missilePos = DetermineSpawnPosition(missile);
            _lastPosX = missilePos.x;
            missile.transform.position = missilePos;
            missile.SetActive(true);
        }

        private Vector3 DetermineSpawnPosition(GameObject missile)
        {
            for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
            {
                float posX = transform.position.x + Random.Range(-spawnRangeX, spawnRangeX);

                if (_lastPosX > float.MinValue && Mathf.Abs(_lastPosX - posX) <= 0.3f)
                {
                    continue;
                }

                Vector3 candidatePos = new Vector3(posX, transform.position.y, 0f);

                if (!IsLocationOccupied(candidatePos, missile))
                {
                    return candidatePos;
                }
            }

            return FindBestAvailablePosition(missile);
        }

        private bool IsLocationOccupied(Vector3 candidatePosition, GameObject missileToSpawn = null)
        {
            // 1. Direct coordinate check on active living missiles
            var activeMissiles = FindObjectsByType<MissileManager>(FindObjectsSortMode.None);
            for (int i = 0; i < activeMissiles.Length; i++)
            {
                var other = activeMissiles[i];
                if (other == null || !other.gameObject.activeInHierarchy || other.IsDead)
                {
                    continue;
                }

                if (missileToSpawn != null && other.gameObject == missileToSpawn)
                {
                    continue;
                }

                float diffX = Mathf.Abs(other.transform.position.x - candidatePosition.x);
                float diffY = Mathf.Abs(other.transform.position.y - candidatePosition.y);

                if (diffX < horizontalClearance && diffY < verticalClearance)
                {
                    return true;
                }
            }

            // 2. Physics check with OverlapBox to catch any active colliders in the spawn clearance volume
            Physics.SyncTransforms();
            Vector3 boxCenter = candidatePosition - new Vector3(0f, verticalClearance * 0.5f, 0f);
            Vector3 halfExtents = new Vector3(horizontalClearance * 0.5f, verticalClearance * 0.5f, 1f);
            Collider[] colliders = Physics.OverlapBox(boxCenter, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < colliders.Length; i++)
            {
                var col = colliders[i];
                if (col == null) continue;

                if (missileToSpawn != null && (col.gameObject == missileToSpawn || col.transform.IsChildOf(missileToSpawn.transform)))
                {
                    continue;
                }

                var otherMissile = col.GetComponentInParent<MissileManager>();
                if (otherMissile != null && otherMissile.gameObject.activeInHierarchy && !otherMissile.IsDead)
                {
                    if (missileToSpawn != null && otherMissile.gameObject == missileToSpawn)
                    {
                        continue;
                    }
                    return true;
                }
            }

            return false;
        }

        private Vector3 FindBestAvailablePosition(GameObject missile)
        {
            var activeMissiles = FindObjectsByType<MissileManager>(FindObjectsSortMode.None);
            float bestX = transform.position.x;
            float maxMinDistance = -1f;

            int samples = 20;
            float step = (spawnRangeX * 2f) / samples;

            for (int i = 0; i <= samples; i++)
            {
                float testX = (transform.position.x - spawnRangeX) + (i * step);
                Vector3 testPos = new Vector3(testX, transform.position.y, 0f);

                float minDistance = float.MaxValue;
                bool missileNearby = false;

                for (int j = 0; j < activeMissiles.Length; j++)
                {
                    var other = activeMissiles[j];
                    if (other == null || !other.gameObject.activeInHierarchy || other.IsDead) continue;
                    if (missile != null && other.gameObject == missile) continue;

                    if (Mathf.Abs(other.transform.position.y - testPos.y) < verticalClearance)
                    {
                        missileNearby = true;
                        float d = Mathf.Abs(other.transform.position.x - testX);
                        if (d < minDistance) minDistance = d;
                    }
                }

                if (!missileNearby)
                {
                    return testPos;
                }

                if (minDistance > maxMinDistance)
                {
                    maxMinDistance = minDistance;
                    bestX = testX;
                }
            }

            return new Vector3(bestX, transform.position.y, 0f);
        }

        private int GetMissileType()
        {
            var typeList = _data.MissileData[_levelId].MissileTypeList;
            int typeCount = typeList != null ? typeList.Count : 0;
            if (typeCount <= 1 || _cumulativeWeights == null || _cumulativeWeights.Count == 0 || _totalWeight <= 0f)
            {
                return 0;
            }

            float rand = Random.Range(0f, _totalWeight);

            for (int i = 0; i < typeCount; i++)
            {
                if (i < _cumulativeWeights.Count && rand < _cumulativeWeights[i])
                {
                    return i;
                }
            }

            return 0;
        }

        private void SetRange()
        {
            if (_cumulativeWeights == null)
            {
                _cumulativeWeights = new List<float>();
            }
            _cumulativeWeights.Clear();
            _totalWeight = 0f;

            var levelData = _data.MissileData[_levelId];
            var typeList = levelData.MissileTypeList;
            int typeCount = typeList != null ? typeList.Count : 0;
            Debug.Log("type count: " + typeCount);
            if (typeCount == 0)
            {
                return;
            }

            for (int i = 0; i < typeCount; i++)
            {
                _totalWeight += GetSpawnWeight(levelData, i);
                _cumulativeWeights.Add(_totalWeight);
            }

            if (_totalWeight <= 0f)
            {
                _totalWeight = 1f;
            }
        }

        private static float GetSpawnWeight(MissileSpawnData wave, int typeIndex)
        {
            float weight = wave.PercentageList != null && typeIndex < wave.PercentageList.Count
                ? wave.PercentageList[typeIndex]
                : 1f;
            return weight < 0f ? 0f : weight;
        }

        private int GetWaveIndex()
        {
            int rawLevel = _levelSignals.onGetLevelId();
            int totalLevels = _data.MissileData.Count;
            if (rawLevel < totalLevels)
            {
                return rawLevel;
            }

            return totalLevels > 1 ? 1 + ((rawLevel - 1) % (totalLevels - 1)) : 0;
        }

        private void OnLevelLoaded(int sceneLevelIndex)
        {
            // The scene level index wraps by environment prefab count. Spawning uses the saved level ID.
            MissileSpawnData wave = _data.MissileData[GetWaveIndex()];
            _warmupPoolTypes.Clear();

            for (int i = 0; i < wave.MissileTypeList.Count; i++)
            {
                // The first entry is also the fallback when no weight is selected.
                if (i > 0 && GetSpawnWeight(wave, i) <= 0f)
                {
                    continue;
                }

                PoolEnums poolType = _enumCastCommand.EnumToEnum<PoolEnums, MissileEnums>(wave.MissileTypeList[i]);
                if (!_warmupPoolTypes.Contains(poolType))
                {
                    _warmupPoolTypes.Add(poolType);
                }
            }

            PoolSignals.Instance.onPrepareWavePools(_warmupPoolTypes);
        }

        private void OnPlay()
        {
            _isLevelFailed = false;
            _isLevelCompleted = false;
            _levelId = GetWaveIndex();
            SetRange();
            _isCreatingContinue = true;
            BroadcastWaveProgress();
            if (!isTutorial)
            {
                StartCoroutine(InstantiateMissile());
            }
        }

        private void BroadcastWaveProgress()
        {
            if (isTutorial)
            {
                MissileSignals.Instance.onWaveProgressChanged(0, 0);
                return;
            }

            int totalRequired = _data.MissileData[_levelId].MissileCount + _additionalClusterMissiles;
            MissileSignals.Instance.onWaveProgressChanged(_destroyedMissileCount, totalRequired);
        }

        private void OnClusterSplit(int childCount)
        {
            if (!isTutorial)
            {
                _additionalClusterMissiles += (childCount);
                Debug.Log("cluster +1");
                BroadcastWaveProgress();
            }
        }

        private void OnMissileDestroyed(float strength = 0f)
        {
            if (!isTutorial)
            {
                ++_destroyedMissileCount;
            }
            Debug.Log("destroyed missile count: " + _destroyedMissileCount + " additional: " + _additionalClusterMissiles + "\n instantiated missile count: " + _index);
            BroadcastWaveProgress();
            CheckWinCondition();
        }

        private void CheckWinCondition()
        {
            if (_isLevelCompleted || _isLevelFailed || _isCreatingContinue || _destroyedMissileCount == 0)
            {
                return;
            }

            int totalRequired = _data.MissileData[_levelId].MissileCount + _additionalClusterMissiles;
            bool countSatisfied = _destroyedMissileCount >= totalRequired;

            if (countSatisfied)
            {
                CompleteLevel();
            }
        }

        private void CompleteLevel()
        {
            _isLevelCompleted = true;
            CoreGameSignals.Instance.onLevelSuccessful?.Invoke();
            AudioSignals.Instance.onPlaySound(AudioSoundEnums.Win);
            GameObject confeti = PoolSignals.Instance.onGetObject(PoolEnums.Confetti);
            if (confeti != null)
            {
                confeti.transform.position = Vector3.zero;
                confeti.SetActive(true);
            }
        }

        private bool HasActiveMissiles()
        {
            var missiles = FindObjectsByType<MissileManager>(FindObjectsSortMode.None);
            for (int i = 0; i < missiles.Length; i++)
            {
                if (missiles[i] != null && missiles[i].gameObject.activeInHierarchy && !missiles[i].IsDead)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnExploderMissileCreated()
        {
            ++_index;
            Debug.Log("exploder created, index is increased 1");
        }

        private void OnLevelSuccess()
        {
            _totalWeight = 0f;
            if (_cumulativeWeights != null) _cumulativeWeights.Clear();
            ResetSettings();
        }

        private void OnLevelFailed()
        {
            _isLevelFailed = true;
            _totalWeight = 0f;
            if (_cumulativeWeights != null) _cumulativeWeights.Clear();
            ResetSettings();
        }

        private void ResetSettings()
        {
            _index = 0;
            _destroyedMissileCount = 0;
            _additionalClusterMissiles = 0;
            _isLevelCompleted = false;
            _lastPosX = float.MinValue;
            StopAllCoroutines();
        }

        private void OnRestartLevel()
        {
            _isLevelFailed = false;
            _isLevelCompleted = false;
            ResetSettings();
        }

        private void OnTutorialActive(bool active)
        {
            isTutorial = active;
        }

        private GameObject SpawnPracticeMissile(Vector3 position)
        {
            GameObject missile = PoolSignals.Instance.onGetObjectAtPosition(PoolEnums.Missile_1_Default, position);
            missile.SetActive(true);
            missile.GetComponent<MissileMovementController>().SetSpeedOverride(0f);
            return missile;
        }

        private void OnTutorialSatisfied()
        {
            if (isTutorial)
            {
                CompleteLevel();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 left = new Vector3(transform.position.x - spawnRangeX, transform.position.y, 0f);
            Vector3 right = new Vector3(transform.position.x + spawnRangeX, transform.position.y, 0f);
            Gizmos.DrawLine(left, right);

            Gizmos.color = new Color(1f, 0.5f, 0f, 0.35f);
            Vector3 center = new Vector3(transform.position.x, transform.position.y - verticalClearance * 0.5f, 0f);
            Vector3 size = new Vector3(spawnRangeX * 2f + horizontalClearance, verticalClearance, 1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
