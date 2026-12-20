using System;
using UnityEngine;

public class WeaponLoadout : MonoBehaviour, ISaveParticipant
{
    [Tooltip("Armas desbloqueadas.")]
    [SerializeField] private WeaponStorage _storage;

    [Tooltip("Catálogo para converter ids do save em armas.")]
    [SerializeField] private WeaponCatalog _catalog;

    [Tooltip("Número de slots de arma da nave.")]
    [SerializeField, Min(1)] private int _slotCount = 2;

    [Tooltip("Se ligado, a mesma arma pode estar equipada nos dois lados ao mesmo tempo. Se desligado, equipar uma arma que está no outro slot troca as duas.")]
    [SerializeField] private bool _allowDuplicates = true;

    [Tooltip("Armas equipadas num jogo novo, por slot (ignorado se existir save).")]
    [SerializeField] private WeaponData[] _startWeapons;

    private WeaponData[] _slots;

    public int SlotCount => _slotCount;

    /// <summary>
    /// Slot, arma (pode ser null se ficou vazio).
    /// </summary>
    public event Action<int, WeaponData> OnEquipped;
    public event Action OnChanged;

    private void Awake()
    {
        _slots = new WeaponData[_slotCount];
        for (int i = 0; i < _slotCount && _startWeapons != null && i < _startWeapons.Length; i++)
            _slots[i] = _startWeapons[i];
    }

    public WeaponData GetEquipped(int slot)
    {
        return IsValid(slot) ? _slots[slot] : null;
    }

    /// <summary>
    /// Em que slot está a arma (-1 se não estiver equipada).
    /// </summary>
    public int FindSlot(WeaponData weapon)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == weapon)
                return i;
        }
        return -1;
    }

    public bool CanEquip(int slot, WeaponData weapon)
    {
        return IsValid(slot) && _storage.IsOwned(weapon) && _slots[slot] != weapon;
    }

    /// <summary>
    /// Equipa no slot. Se a arma estava noutro slot, os dois trocam de arma.
    /// </summary>
    public bool TryEquip(int slot, WeaponData weapon)
    {
        if (!CanEquip(slot, weapon))
            return false;

        int other = _allowDuplicates ? -1 : FindSlot(weapon);
        WeaponData previous = _slots[slot];

        _slots[slot] = weapon;
        OnEquipped?.Invoke(slot, weapon);

        if (other >= 0)
        {
            _slots[other] = previous;
            OnEquipped?.Invoke(other, previous);
        }

        OnChanged?.Invoke();
        return true;
    }

    private bool IsValid(int slot)
    {
        return slot >= 0 && slot < _slots.Length;
    }

    public void Capture(SaveData data)
    {
        data.EquippedWeapons.Clear();
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] != null)
                data.EquippedWeapons.Add(new SavedSlot(i, _slots[i].name));
        }
    }

    public void Restore(SaveData data)
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i] = null;

        foreach (SavedSlot saved in data.EquippedWeapons)
        {
            WeaponData w = _catalog != null ? _catalog.Find(saved.WeaponId) : null;
            if (w != null && IsValid(saved.Slot))
                _slots[saved.Slot] = w;
            else
                Debug.LogWarning("[WeaponLoadout] Arma '" + saved.WeaponId + "' do save não foi encontrada.");
        }

        for (int i = 0; i < _slots.Length; i++)
            OnEquipped?.Invoke(i, _slots[i]);

        OnChanged?.Invoke();
    }
}