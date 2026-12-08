using System;
using UnityEngine;

public class LevelObjectiveManager : MonoBehaviour
{
    [Header("Sequence")]
    [SerializeField] private ObjectiveData[] _objectives;

    [Header("References")]
    [SerializeField] private ResourceDelivery _delivery;

    [Header("Satélite Objetivo (KillEnemies)")]
    [Tooltip("Transform do satélite que fica marcado no radar como objetivo até os inimigos ativarem.")]
    [SerializeField] private Transform _objectiveSatellite;

    private int _currentIndex = -1;
    private int _currentProgress;
    private bool _isComplete;
    private bool _enemiesActivated;

    public static LevelObjectiveManager Instance { get; private set; }

    public event Action<ObjectiveData> OnObjectiveChanged;
    public event Action<ObjectiveData, int, int> OnObjectiveProgressChanged;
    public event Action OnAllObjectivesCompleted;

    public ObjectiveData Current =>
        _currentIndex >= 0 && _objectives != null && _currentIndex < _objectives.Length
            ? _objectives[_currentIndex]
            : default;

    public int CurrentProgress => _currentProgress;

    public bool HasActiveObjective =>
        !_isComplete && _objectives != null && _currentIndex >= 0 && _currentIndex < _objectives.Length;

    public bool IsComplete => _isComplete;

    public Transform ObjectiveSatellite => _objectiveSatellite;

    public bool IsObjectiveSatelliteActive =>
        HasActiveObjective &&
        Current.Type == LevelObjectiveType.KillEnemies &&
        !_enemiesActivated &&
        _objectiveSatellite != null;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        if (_delivery != null)
            _delivery.OnDelivered += HandleResourcesDelivered;
    }

    private void OnDisable()
    {
        if (_delivery != null)
            _delivery.OnDelivered -= HandleResourcesDelivered;
    }

    private void Start()
    {
        if (_objectives == null || _objectives.Length == 0)
        {
            Debug.LogError($"{name}: LevelObjectiveManager sem objectivos definidos.", this);
            _isComplete = true;
            OnAllObjectivesCompleted?.Invoke();
            return;
        }

        StartNextObjective();
    }

    public void ReportEnemyKilled()
    {
        if (!HasActiveObjective) return;
        if (_objectives[_currentIndex].Type != LevelObjectiveType.KillEnemies) return;

        AddProgress(1);
    }

    public void NotifyEnemiesActivated()
    {
        _enemiesActivated = true;
    }

    private void HandleResourcesDelivered(ResourcePlanet planet, int count)
    {
        if (!HasActiveObjective) return;
        if (_objectives[_currentIndex].Type != LevelObjectiveType.CollectResources) return;

        AddProgress(count);
    }

    private void AddProgress(int amount)
    {
        if (amount <= 0) return;

        _currentProgress = Mathf.Min(_currentProgress + amount, Current.TargetCount);
        OnObjectiveProgressChanged?.Invoke(Current, _currentProgress, Current.TargetCount);

        if (_currentProgress >= Current.TargetCount)
            StartNextObjective();
    }

    private void StartNextObjective()
    {
        _currentIndex++;
        _currentProgress = 0;
        _enemiesActivated = false;

        if (_currentIndex >= _objectives.Length)
        {
            _isComplete = true;
            OnAllObjectivesCompleted?.Invoke();
            return;
        }

        OnObjectiveChanged?.Invoke(Current);
        OnObjectiveProgressChanged?.Invoke(Current, 0, Current.TargetCount);
    }

    public void DebugCompleteAll()
    {
        if (_isComplete) return;

        _isComplete = true;
        OnAllObjectivesCompleted?.Invoke();
    }
}