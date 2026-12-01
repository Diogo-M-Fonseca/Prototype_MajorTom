using UnityEngine;

[System.Serializable]
public struct DialogueLine
{
    public string speaker;
    [TextArea(2, 5)] public string text;
    [Tooltip("Opcional: voz/som tocado quando a linha aparece.")]
    public AudioClip voice;
    [Tooltip("0 = espera input do jogador. >0 = avança sozinho após X segundos (depois de escrita).")]
    [Min(0f)] public float autoAdvanceDelay;
}

/// <summary>Um diálogo = um asset. Create > Dialogue > Dialogue Data.</summary>
[CreateAssetMenu(menuName = "Dialogue/Dialogue Data", fileName = "NewDialogue")]
public class DialogueData : ScriptableObject
{
    [Tooltip("Id único (usado para 'tocar só uma vez' e para chamar por código).")]
    [SerializeField] private string _id;

    [Header("Comportamento")]
    [Tooltip("Se true, só toca uma vez por sessão de jogo.")]
    [SerializeField] private bool _playOnce = true;
    [Tooltip("Se true, bloqueia o input da nave enquanto o diálogo decorre (ver DialogueInputBlocker).")]
    [SerializeField] private bool _blockPlayerInput = false;
    [Tooltip("Maior prioridade interrompe o diálogo atual. Igual/menor entra na fila.")]
    [SerializeField] private int _priority = 0;

    [Header("Linhas")]
    [SerializeField] private DialogueLine[] _lines;

    public string Id => string.IsNullOrEmpty(_id) ? name : _id;
    public bool PlayOnce => _playOnce;
    public bool BlockPlayerInput => _blockPlayerInput;
    public int Priority => _priority;
    public DialogueLine[] Lines => _lines;
}
