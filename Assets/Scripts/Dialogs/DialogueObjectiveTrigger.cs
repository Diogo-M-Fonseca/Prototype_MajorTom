using UnityEngine;


public class DialogueObjectiveTrigger : MonoBehaviour
{
    public enum When { ObjectiveStarted, AllObjectivesCompleted }

    [SerializeField] private DialogueData _dialogue;
    [SerializeField] private When _when = When.ObjectiveStarted;
    [Tooltip("Só usado em ObjectiveStarted.")]
    [SerializeField] private LevelObjectiveType _objectiveType;

    private LevelObjectiveManager _manager;

    private void Start()
    {
        _manager = LevelObjectiveManager.Instance;
        if (_manager == null) return;
        _manager.OnObjectiveChanged += HandleObjectiveChanged;
        _manager.OnAllObjectivesCompleted += HandleAllCompleted;
    }

    private void OnDestroy()
    {
        if (_manager == null) return;
        _manager.OnObjectiveChanged -= HandleObjectiveChanged;
        _manager.OnAllObjectivesCompleted -= HandleAllCompleted;
    }

    private void HandleObjectiveChanged(ObjectiveData data)
    {
        if (_when == When.ObjectiveStarted && data.Type == _objectiveType) Play();
    }

    private void HandleAllCompleted()
    {
        if (_when == When.AllObjectivesCompleted) Play();
    }

    private void Play() => DialogueManager.Instance?.Play(_dialogue);
}
