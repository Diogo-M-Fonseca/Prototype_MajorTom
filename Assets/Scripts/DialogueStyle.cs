using UnityEngine;

[CreateAssetMenu(fileName = "DialogueStyle", menuName = "Game/Dialogue/Style")]
public class DialogueStyle : ScriptableObject
{
    [Tooltip("Fundo escuro, por trás do retrato e do texto.")]
    [SerializeField] private Sprite _background;

    [Tooltip("Moldura quando fala o player (verde).")]
    [SerializeField] private Sprite _playerFrame;

    [Tooltip("Moldura quando fala um aliado (azul).")]
    [SerializeField] private Sprite _allyFrame;

    [Tooltip("Moldura quando fala um inimigo (vermelho).")]
    [SerializeField] private Sprite _enemyFrame;

    public Sprite Background => _background;

    /// <summary>
    /// Moldura correspondente ao lado de quem fala.
    /// </summary>
    public Sprite FrameFor(DialogueSide side)
    {
        switch (side)
        {
            case DialogueSide.Player: return _playerFrame;
            case DialogueSide.Enemy: return _enemyFrame;
            default: return _allyFrame;
        }
    }
}
