using System.Text;
using TMPro;
using UnityEngine;

public class ObjectiveUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _objectiveText;
    [SerializeField] private LevelObjectiveManager _objectives;

    private readonly StringBuilder _builder = new();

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

        _objectives.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (_objectives != null)
            _objectives.OnChanged -= Refresh;
    }

    private void Refresh()
    {
        if (_objectiveText == null)
            return;

        ObjectiveStage stage = _objectives.CurrentStage;

        if (stage == null)
        {
            _objectiveText.text = string.Empty;
            return;
        }

        _builder.Clear();

        foreach (Objective objective in stage.Objectives)
        {
            if (objective == null)
                continue;

            if (_builder.Length > 0)
                _builder.Append('\n');

            _builder.Append(objective.Label);
        }

        _objectiveText.text = _builder.ToString();
    }
}