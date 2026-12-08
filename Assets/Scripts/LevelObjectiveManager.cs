using System;
using UnityEngine;

public class LevelObjectiveManager : MonoBehaviour
{
    [Header("Fases")]
    [Tooltip("Por ordem. Cada fase é composta por objetivos (componentes Objective) que têm de ser todos concluídos.")]
    [SerializeField] private ObjectiveStage[] _stages;

    private int _stageIndex = -1;
    private bool _isComplete;
    private bool _activating;

    public static LevelObjectiveManager Instance { get; private set; }

    /// <summary>
    /// Mudou a fase ou o progresso de algum objetivo da fase atual.
    /// </summary>
    public event Action OnChanged;

    public event Action OnAllObjectivesCompleted;

    public bool IsComplete => _isComplete;

    public ObjectiveStage CurrentStage =>
        _stages != null && _stageIndex >= 0 && _stageIndex < _stages.Length ? _stages[_stageIndex] : null;

    public bool HasActiveObjective => !_isComplete && CurrentStage != null;

    /// <summary>
    /// Alvo do primeiro objetivo ativo que queira aparecer no radar, ou null.
    /// </summary>
    public Transform RadarTarget
    {
        get
        {
            ObjectiveStage stage = CurrentStage;

            if (_isComplete || stage == null)
                return null;

            foreach (Objective objective in stage.Objectives)
            {
                if (objective != null && !objective.IsComplete && objective.RadarTarget != null)
                    return objective.RadarTarget;
            }

            return null;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        UnbindStage(CurrentStage);

        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (_stages == null || _stages.Length == 0)
        {
            Debug.LogError($"{name}: LevelObjectiveManager sem fases definidas.", this);
            Finish();
            return;
        }

        StartStage(0);
    }

    private void StartStage(int index)
    {
        UnbindStage(CurrentStage);

        _stageIndex = index;

        if (_stageIndex >= _stages.Length)
        {
            Finish();
            return;
        }

        _activating = true;

        foreach (Objective objective in _stages[_stageIndex].Objectives)
        {
            if (objective == null)
                continue;

            objective.OnChanged += HandleObjectiveChanged;
            objective.Activate();
        }

        _activating = false;

        OnChanged?.Invoke();
        CheckStageComplete();
    }

    private void UnbindStage(ObjectiveStage stage)
    {
        if (stage == null)
            return;

        foreach (Objective objective in stage.Objectives)
        {
            if (objective != null)
                objective.OnChanged -= HandleObjectiveChanged;
        }
    }

    private void HandleObjectiveChanged()
    {
        if (_activating || _isComplete)
            return;

        OnChanged?.Invoke();
        CheckStageComplete();
    }

    private void CheckStageComplete()
    {
        ObjectiveStage stage = CurrentStage;

        if (_isComplete || stage == null || !stage.IsComplete)
            return;

        StartStage(_stageIndex + 1);
    }

    private void Finish()
    {
        if (_isComplete)
            return;

        _isComplete = true;
        OnChanged?.Invoke();
        OnAllObjectivesCompleted?.Invoke();
    }

    public void DebugCompleteAll()
    {
        Finish();
    }
}