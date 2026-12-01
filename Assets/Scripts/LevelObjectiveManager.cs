using System;
using UnityEngine;

public class LevelObjectiveManager : MonoBehaviour
{
    [Header("Sequence")]
    [Tooltip("Objectivos pela ordem em que são activados. Só um está activo de cada vez.")]
    [SerializeField] private ObjectiveData[] _objectives;

    [Header("References")]
    [SerializeField] private ResourceDelivery _delivery;

    private int _currentIndex = -1;
    private int _currentProgress;
    private bool _isComplete;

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

    private void OnEnable()
    {
        if (_delivery != null)
            _delivery.Delivered += HandleResourcesDelivered;
    }

    private void OnDisable()
    {
        if (_delivery != null)
            _delivery.Delivered -= HandleResourcesDelivered;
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

        if (_currentIndex >= _objectives.Length)
        {
            _isComplete = true;
            OnAllObjectivesCompleted?.Invoke();
            return;
        }

        OnObjectiveChanged?.Invoke(Current);
        OnObjectiveProgressChanged?.Invoke(Current, 0, Current.TargetCount);
    }
}