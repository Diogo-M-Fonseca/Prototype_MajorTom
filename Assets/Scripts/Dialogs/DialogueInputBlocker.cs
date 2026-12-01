using UnityEngine;


public class DialogueInputBlocker : MonoBehaviour
{
    [SerializeField] private Behaviour[] _toDisable;

    private void Start()
    {
        var m = DialogueManager.Instance;
        if (m == null) return;
        m.OnDialogueStarted += OnStarted;
        m.OnDialogueEnded += OnEnded;
    }

    private void OnDestroy()
    {
        var m = DialogueManager.Instance;
        if (m == null) return;
        m.OnDialogueStarted -= OnStarted;
        m.OnDialogueEnded -= OnEnded;
    }

    private void OnStarted(DialogueData d) { if (d.BlockPlayerInput) Set(false); }
    private void OnEnded(DialogueData d) { if (d != null && d.BlockPlayerInput) Set(true); }

    private void Set(bool enabled)
    {
        foreach (var b in _toDisable) if (b != null) b.enabled = enabled;
    }
}
