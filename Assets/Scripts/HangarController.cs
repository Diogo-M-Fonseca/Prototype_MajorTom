using System;
using UnityEngine;

public class HangarController : MonoBehaviour
{
    private HangarState _state = HangarState.Hub;
    private int _selectedSlot;

    public HangarState State => _state;

    /// <summary>
    /// Slot de arma escolhido ao clicar na arma da nave (0 = esquerdo, 1 = direito).
    /// </summary>
    public int SelectedSlot => _selectedSlot;

    public event Action<HangarState> OnStateChanged;

    /// <summary>
    /// Clique no centro da nave.
    /// </summary>
    public void EnterUpgrades()
    {
        SetState(HangarState.Upgrades);
    }

    /// <summary>
    /// Clique numa arma da nave: abre a parede das armas para esse slot.
    /// </summary>
    public void EnterWeapons(int slot)
    {
        _selectedSlot = slot;
        SetState(HangarState.Weapons);
    }

    /// <summary>
    /// Botão Voltar de qualquer sistema.
    /// </summary>
    public void Back()
    {
        SetState(HangarState.Hub);
    }

    private void SetState(HangarState next)
    {
        if (_state == next)
            return;

        _state = next;
        OnStateChanged?.Invoke(_state);
    }
}