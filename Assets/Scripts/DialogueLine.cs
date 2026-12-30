using System;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    [Tooltip("Lado de quem fala: Ally = azul, Player = verde, Enemy = vermelho.")]
    [SerializeField] private DialogueSide _side;

    [Tooltip("Nome de quem fala.")]
    [SerializeField] private string _speaker;

    [Tooltip("Texto da fala.")]
    [SerializeField, TextArea(2, 5)] private string _text;

    [Tooltip("Retrato de quem fala.")]
    [SerializeField] private Sprite _portrait;

    public DialogueSide Side => _side;
    public string Speaker => _speaker;
    public string Text => _text;
    public Sprite Portrait => _portrait;
}
