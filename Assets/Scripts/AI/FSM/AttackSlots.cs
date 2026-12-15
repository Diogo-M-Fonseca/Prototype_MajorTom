using System.Collections.Generic;
using UnityEngine;

public class AttackSlots : MonoBehaviour
{
    [Tooltip("Quantos inimigos podem estar em passagem de ataque ao mesmo tempo.")]
    [SerializeField, Min(1)] private int _maxAttackers = 3;

    private readonly HashSet<Component> _holders = new HashSet<Component>();

    /// <summary>
    /// Máximo de atacantes simultâneos.
    /// </summary>
    public int MaxAttackers => _maxAttackers;

    /// <summary>
    /// Atacantes neste momento.
    /// </summary>
    public int Count => _holders.Count;

    /// <summary>
    /// Há lugar para este inimigo (já tem um, ou ainda sobram).
    /// </summary>
    public bool HasFree(Component holder) => _holders.Contains(holder) || _holders.Count < _maxAttackers;

    /// <summary>
    /// Ocupa um lugar. Devolve false se estiver tudo cheio.
    /// </summary>
    public bool TryAcquire(Component holder)
    {
        if (_holders.Contains(holder))
            return true;

        if (_holders.Count >= _maxAttackers)
            return false;

        _holders.Add(holder);
        return true;
    }

    /// <summary>
    /// Liberta o lugar deste inimigo.
    /// </summary>
    public void Release(Component holder) => _holders.Remove(holder);
}