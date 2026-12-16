using System;
using UnityEngine;

[Serializable]
public class SavedSlot
{
    [SerializeField] private int _slot;
    [SerializeField] private string _weaponId;

    public SavedSlot(int slot, string weaponId)
    {
        _slot = slot;
        _weaponId = weaponId;
    }

    public int Slot => _slot;
    public string WeaponId => _weaponId;
}
