using System.Collections;
using System.Collections.Generic;
using Controllers.Missile.Abilities;
using Data.UnityObject;
using Enums;
using Managers;
using Signals;
using Unity.Profiling;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

public class PoolManager : MonoBehaviour
{
    #region Self Variables

    #region Serialized Variables

    [SerializeField] private List<CD_PoolSettings> pooledSettings = new List<CD_PoolSettings>();
    [SerializeField, Min(0.1f)] private float warmupBudgetMilliseconds = 0.75f;

    #endregion

    #region Private Variables

    private const int OpeningMissileReserve = 4;
    private const int OpeningEffectReserve = 2;
    private static readonly ProfilerMarker WarmupMarker = new ProfilerMarker("PoolManager.Warmup");
    private static readonly ProfilerMarker ExpansionMarker = new ProfilerMarker("PoolManager.Expand");

    private readonly Dictionary<PoolEnums, List<GameObject>> _poolDictionary = new Dictionary<PoolEnums, List<GameObject>>();
    private readonly Dictionary<PoolEnums, GameObject> _prefabDictionary = new Dictionary<PoolEnums, GameObject>();
    private readonly Dictionary<PoolEnums, int> _configuredCounts = new Dictionary<PoolEnums, int>();
    private readonly Dictionary<GameObject, Vector3> _initialLocalScales = new Dictionary<GameObject, Vector3>();

    private readonly Queue<(PoolEnums Type, int Count)> _openingWarmup = new Queue<(PoolEnums, int)>();
    private readonly Queue<(PoolEnums Type, int Count)> _playWarmup = new Queue<(PoolEnums, int)>();
    private readonly Dictionary<PoolEnums, int> _openingTargets = new Dictionary<PoolEnums, int>();
    private readonly HashSet<PoolEnums> _inspectedMissiles = new HashSet<PoolEnums>();
    private Coroutine _warmupCoroutine;
    private bool _hasWavePlan;
    private bool _hasWaveStarted;
    private bool _initialWarmupComplete;

    private int _totalPooledObjectCount = 0;
    private int _createdPooledObjectCount = 0;

    public int CreatedPoolObjectCount
    {
        get => _createdPooledObjectCount;
        set
        {
            _createdPooledObjectCount = value;
            if (_totalPooledObjectCount > 0)
            {
                PoolSignals.Instance.onAPoolObjectCreated?.Invoke((float)_createdPooledObjectCount / _totalPooledObjectCount);
            }
        }
    }

    #endregion

    #endregion

    #region Unity Lifecycle

    private bool _isSubscribed = false;

    private void Awake()
    {
        Init();
        SubscribeEvents();
    }

    private void OnEnable()
    {
        SubscribeEvents();
        ScheduleWarmup();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        if (_warmupCoroutine != null)
        {
            StopCoroutine(_warmupCoroutine);
            _warmupCoroutine = null;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        _initialLocalScales.Clear();
    }

    #endregion

    #region Initialization

    private void Init()
    {
        if (pooledSettings == null || pooledSettings.Count == 0)
        {
            CD_PoolSettings defaultSettings = Resources.Load<CD_PoolSettings>("Data/PoolData/DefaultPoolSettings");
            if (defaultSettings != null)
            {
                pooledSettings = new List<CD_PoolSettings> { defaultSettings };
            }
        }

        RegisterConfiguredPools();
    }

    private void RegisterConfiguredPools()
    {
        if (pooledSettings == null) return;

        foreach (var setting in pooledSettings)
        {
            if (setting == null || setting.pooledObjects == null) continue;

            foreach (var pooledObj in setting.pooledObjects)
            {
                if (pooledObj.TypeData != null && pooledObj.TypeData.Prefab != null)
                {
                    PoolEnums type = pooledObj.TypeData.PoolEnums;
                    _prefabDictionary[type] = pooledObj.TypeData.Prefab;
                    _configuredCounts.TryGetValue(type, out int count);
                    _configuredCounts[type] = count + pooledObj.Amounts;
                }
            }
        }
    }

    #endregion

    #region Wave Warmup

    private void PrepareWavePools(IReadOnlyList<PoolEnums> missileTypes)
    {
        _openingWarmup.Clear();
        _playWarmup.Clear();
        _openingTargets.Clear();
        _inspectedMissiles.Clear();
        _hasWavePlan = true;
        _hasWaveStarted = false;

        // Every possible first spawn gets a slot before we fill reserves.
        foreach (PoolEnums type in missileTypes)
        {
            QueueOpeningTarget(type, 1);
        }
        foreach (PoolEnums type in missileTypes)
        {
            QueueMissileDependencies(type);
        }
        if (missileTypes.Count > 0)
        {
            QueueOpeningTarget(missileTypes[0], OpeningMissileReserve);
        }
        if (_configuredCounts.TryGetValue(PoolEnums.Confetti, out int confettiCount))
        {
            _playWarmup.Enqueue((PoolEnums.Confetti, confettiCount));
        }

        if (!_initialWarmupComplete)
        {
            _totalPooledObjectCount = 0;
            _createdPooledObjectCount = 0;
            foreach (var target in _openingTargets)
            {
                _totalPooledObjectCount += target.Value;
                _createdPooledObjectCount += Mathf.Min(target.Value, GetPoolCount(target.Key));
            }
        }

        ScheduleWarmup();
    }

    private void QueueOpeningTarget(PoolEnums type, int desiredCount)
    {
        if (!_configuredCounts.TryGetValue(type, out int configuredCount))
        {
            return;
        }
        if (!_openingTargets.TryGetValue(type, out int previousTarget))
        {
            _playWarmup.Enqueue((type, configuredCount));
        }

        int target = Mathf.Min(desiredCount, configuredCount);
        if (target > previousTarget)
        {
            _openingWarmup.Enqueue((type, target));
        }
        _openingTargets[type] = Mathf.Max(previousTarget, target);
    }

    private void QueueMissileDependencies(PoolEnums type)
    {
        if (!_inspectedMissiles.Add(type) || !_prefabDictionary.TryGetValue(type, out var prefab))
        {
            return;
        }

        QueueOpeningTarget(prefab.GetComponent<MissileManager>().ParticleType, OpeningEffectReserve);

        if (prefab.TryGetComponent<ArmoredMissileAbility>(out _) ||
            prefab.TryGetComponent<AegisMissileAbility>(out _) ||
            prefab.TryGetComponent<RewardMissileAbility>(out _))
        {
            QueueOpeningTarget(PoolEnums.HitSpark, OpeningEffectReserve);
        }

        if (prefab.TryGetComponent<ClusterMissileAbility>(out var cluster) && cluster.ChildCount > 0)
        {
            QueueOpeningTarget(cluster.ChildType, cluster.ChildCount);
            QueueMissileDependencies(cluster.ChildType);
        }
    }

    private void OnPlay()
    {
        _hasWaveStarted = true;
        ScheduleWarmup();
    }

    private void OnWaveEnded()
    {
        _hasWaveStarted = false;
        _hasWavePlan = false;
        _openingWarmup.Clear();
        _playWarmup.Clear();
    }

    private void ScheduleWarmup()
    {
        if (_warmupCoroutine == null && HasPendingWarmup())
        {
            _warmupCoroutine = StartCoroutine(WarmupPool());
        }
    }

    private bool HasPendingWarmup()
    {
        return _openingWarmup.Count > 0 || (_hasWavePlan && !_initialWarmupComplete) ||
               (_hasWaveStarted && _playWarmup.Count > 0);
    }

    private IEnumerator WarmupPool()
    {
        do
        {
            // Replanning and Play both return without instantiating anything synchronously.
            yield return null;

            using (WarmupMarker.Auto())
            {
                WarmupSlice();
            }
        } while (HasPendingWarmup());

        _warmupCoroutine = null;
    }

    private void WarmupSlice()
    {
        long deadline = Stopwatch.GetTimestamp() + (long)(warmupBudgetMilliseconds * Stopwatch.Frequency / 1000);
        while (TryGetWarmupTarget(out var target))
        {
            CreatePoolObject(target.Type, _prefabDictionary[target.Type], GetOrCreatePool(target.Type));
            if (Stopwatch.GetTimestamp() >= deadline)
            {
                return;
            }
        }
    }

    private bool TryGetWarmupTarget(out (PoolEnums Type, int Count) target)
    {
        if (TryGetUnmetTarget(_openingWarmup, out target))
        {
            return true;
        }

        if (_hasWavePlan && !_initialWarmupComplete)
        {
            _initialWarmupComplete = true;
            PoolSignals.Instance.onPoolInitialized?.Invoke();
        }

        return _hasWaveStarted && TryGetUnmetTarget(_playWarmup, out target);
    }

    private bool TryGetUnmetTarget(Queue<(PoolEnums Type, int Count)> requests, out (PoolEnums Type, int Count) target)
    {
        while (requests.TryPeek(out target))
        {
            if (GetPoolCount(target.Type) < target.Count)
            {
                return true;
            }
            requests.Dequeue();
        }

        return false;
    }

    private int GetPoolCount(PoolEnums type)
    {
        return _poolDictionary.TryGetValue(type, out var pool) ? pool.Count : 0;
    }

    #endregion

    #region Event Subscriptions

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        _isSubscribed = true;

        PoolSignals.Instance.onGetObject += OnGetObject;
        PoolSignals.Instance.onGetObjectAtPosition += OnGetObject;
        PoolSignals.Instance.onGetObjectWithRotation += OnGetObject;
        PoolSignals.Instance.onGetPoolManagerObj += OnGetPoolManagerObj;
        PoolSignals.Instance.onGetPoolTransform += OnGetPoolManagerObj;
        PoolSignals.Instance.onSetParentAsPool += OnSetParentAsPool;
        PoolSignals.Instance.onPrepareWavePools += PrepareWavePools;

        if (CoreGameSignals.Instance != null)
        {
            CoreGameSignals.Instance.onRestartLevel += OnReset;
            CoreGameSignals.Instance.onReset += OnReset;
            CoreGameSignals.Instance.onPlay += OnPlay;
            CoreGameSignals.Instance.onLevelFailed += OnWaveEnded;
            CoreGameSignals.Instance.onLevelSuccessful += OnWaveEnded;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        _isSubscribed = false;

        if (PoolSignals.Instance != null)
        {
            PoolSignals.Instance.onGetObject -= OnGetObject;
            PoolSignals.Instance.onGetObjectAtPosition -= OnGetObject;
            PoolSignals.Instance.onGetObjectWithRotation -= OnGetObject;
            PoolSignals.Instance.onGetPoolManagerObj -= OnGetPoolManagerObj;
            PoolSignals.Instance.onGetPoolTransform -= OnGetPoolManagerObj;
            PoolSignals.Instance.onSetParentAsPool -= OnSetParentAsPool;
            PoolSignals.Instance.onPrepareWavePools -= PrepareWavePools;
        }

        if (CoreGameSignals.Instance != null)
        {
            CoreGameSignals.Instance.onRestartLevel -= OnReset;
            CoreGameSignals.Instance.onReset -= OnReset;
            CoreGameSignals.Instance.onPlay -= OnPlay;
            CoreGameSignals.Instance.onLevelFailed -= OnWaveEnded;
            CoreGameSignals.Instance.onLevelSuccessful -= OnWaveEnded;
        }
    }

    #endregion

    #region Pool Operations

    public GameObject OnGetObject(PoolEnums type)
    {
        List<GameObject> poolList = GetOrCreatePool(type);
        for (int i = 0; i < poolList.Count; i++)
        {
            if (poolList[i] != null && !poolList[i].activeInHierarchy)
            {
                return poolList[i];
            }
        }

        return ExpandPool(type, poolList);
    }

    private List<GameObject> GetOrCreatePool(PoolEnums type)
    {
        if (!_poolDictionary.TryGetValue(type, out var pool))
        {
            pool = new List<GameObject>();
            _poolDictionary.Add(type, pool);
        }

        return pool;
    }

    public GameObject OnGetObject(PoolEnums type, Vector3 position)
    {
        GameObject obj = OnGetObject(type);
        if (obj != null)
        {
            obj.transform.position = position;
        }
        return obj;
    }

    public GameObject OnGetObject(PoolEnums type, Vector3 position, Quaternion rotation)
    {
        GameObject obj = OnGetObject(type);
        if (obj != null)
        {
            obj.transform.position = position;
            obj.transform.rotation = rotation;
        }
        return obj;
    }

    private GameObject ExpandPool(PoolEnums type, List<GameObject> pool)
    {
        using (ExpansionMarker.Auto())
        {
            GameObject prefab = GetPrefabForType(type);
            if (prefab == null)
            {
                Debug.LogWarning($"[PoolManager] No prefab found for PoolEnums: {type}");
                return null;
            }

            return CreatePoolObject(type, prefab, pool);
        }
    }

    private GameObject CreatePoolObject(PoolEnums type, GameObject prefab, List<GameObject> pool)
    {
        // Active prefabs run their first enable here, before they are checked out for gameplay.
        GameObject instance = Instantiate(prefab, transform);
        instance.SetActive(false);
        _initialLocalScales[instance] = instance.transform.localScale;
        pool.Add(instance);

        if (_hasWavePlan && !_initialWarmupComplete &&
            _openingTargets.TryGetValue(type, out int target) && pool.Count <= target)
        {
            CreatedPoolObjectCount++;
        }

        return instance;
    }

    private GameObject GetPrefabForType(PoolEnums type)
    {
        if (_prefabDictionary.TryGetValue(type, out GameObject prefab) && prefab != null)
        {
            return prefab;
        }

        // Fallback search through pooledSettings if dictionary missed it
        if (pooledSettings != null)
        {
            foreach (var setting in pooledSettings)
            {
                if (setting == null || setting.pooledObjects == null) continue;

                foreach (var pooledObj in setting.pooledObjects)
                {
                    if (pooledObj.TypeData != null && pooledObj.TypeData.PoolEnums == type && pooledObj.TypeData.Prefab != null)
                    {
                        _prefabDictionary[type] = pooledObj.TypeData.Prefab;
                        return pooledObj.TypeData.Prefab;
                    }
                }
            }
        }

        return null;
    }

    public Transform OnGetPoolManagerObj()
    {
        return transform;
    }

    private void OnSetParentAsPool(Transform poolObject)
    {
        if (poolObject != null)
        {
            poolObject.SetParent(transform);
        }
    }

    private void OnReset()
    {
        foreach (var poolPair in _poolDictionary)
        {
            ResetPool(poolPair.Key);
        }
    }

    private void ResetPool(PoolEnums type)
    {
        if (!_poolDictionary.ContainsKey(type) || _poolDictionary[type] == null) return;

        foreach (var obj in _poolDictionary[type])
        {
            if (obj != null)
            {
                if (_initialLocalScales.TryGetValue(obj, out Vector3 originalScale))
                {
                    obj.transform.localScale = originalScale;
                }
                else
                {
                    obj.transform.localScale = Vector3.one;
                }
                obj.SetActive(false);
            }
        }
    }

    #endregion
}
