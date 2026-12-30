using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Game/Dialogue/Dialogue")]
public class DialogueData : ScriptableObject
{
    [Tooltip("Ligado: o jogo para e avança-se com clique ou Enter. Desligado: joga-se normalmente e o texto avança sozinho.")]
    [SerializeField] private bool _blocksPlayer = true;

    [Tooltip("Falas, por ordem.")]
    [SerializeField] private DialogueLine[] _lines;

    public bool BlocksPlayer => _blocksPlayer;
    public DialogueLine[] Lines => _lines;
}
