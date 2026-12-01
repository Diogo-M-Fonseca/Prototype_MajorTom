using TMPro;
using UnityEngine;

public class ObjectiveUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _objectiveText;
    [SerializeField] private LevelObjectiveManager _objectives;

    [Header("Formats")]
    [SerializeField] private string _collectFormat = "Recursos entregues: {0}/{1}";
    [SerializeField] private string _killFormat = "Inimigos eliminados: {0}/{1}";

    private void Awake()
    {
        if (_objectiveText == null)
            Debug.LogError($"{name}: falta o Objective Text (TMP).", this);

        if (_objectives == null)
            Debug.LogError($"{name}: falta o LevelObjectiveManager.", this);
    }

    private void OnEnable()
    {
        if (_objectives == null)
            return;

        _objectives.OnObjectiveChanged += HandleObjectiveChanged;
        _objectives.OnObjectiveProgressChanged += HandleProgressChanged;

        if (_objectives.HasActiveObjective)
        {
            HandleObjectiveChanged(_objectives.Current);
            HandleProgressChanged(
                _objectives.Current,
                _objectives.CurrentProgress,
                _objectives.Current.TargetCount);
        }
    }

    private void OnDisable()
    {
        if (_objectives == null)
            return;

        _objectives.OnObjectiveChanged -= HandleObjectiveChanged;
        _objectives.OnObjectiveProgressChanged -= HandleProgressChanged;
    }

    private void HandleObjectiveChanged(ObjectiveData objective)
    {
        if (_objectiveText == null)
            return;

        _objectiveText.text = Format(objective, 0, objective.TargetCount);
    }

    private void HandleProgressChanged(ObjectiveData objective, int current, int target)
    {
        if (_objectiveText == null)
            return;

        _objectiveText.text = Format(objective, current, target);
    }

    private string Format(ObjectiveData objective, int current, int target)
    {
        string format = objective.Type == LevelObjectiveType.CollectResources
            ? _collectFormat
            : _killFormat;

        return string.Format(format, current, target);
    }
}
