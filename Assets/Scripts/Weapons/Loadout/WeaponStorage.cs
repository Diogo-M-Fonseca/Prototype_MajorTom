using System.Collections.Generic;
using System;
using UnityEngine;

public class WeaponStorage : MonoBehaviour, ISaveParticipant
{
    [Tooltip("Catálogo para converter ids do save em armas.")]
    [SerializeField] private WeaponCatalog _catalog;

    [Tooltip("Armas de um jogo novo (ignorado se existir save).")]
    [SerializeField] private WeaponData[] _startWeapons;

    private readonly HashSet<WeaponData> _owned = new HashSet<WeaponData>();

    public event Action OnChanged;

    private void Awake()
    {
        if (_startWeapons == null)
            return;

        foreach (WeaponData w in _startWeapons)
        {
            if (w != null)
                _owned.Add(w);
        }
    }

    public bool IsOwned(WeaponData weapon)
    {
        return weapon != null && _owned.Contains(weapon);
    }

    public void Unlock(WeaponData weapon)
    {
        if (weapon != null && _owned.Add(weapon))
            OnChanged?.Invoke();
    }

    public void Capture(SaveData data)
    {
        data.OwnedWeapons.Clear();
        foreach (WeaponData w in _owned)
            data.OwnedWeapons.Add(w.name);
    }

    public void Restore(SaveData data)
    {
        _owned.Clear();
        foreach (string id in data.OwnedWeapons)
        {
            WeaponData w = _catalog != null ? _catalog.Find(id) : null;
            if (w != null)
                _owned.Add(w);
            else
                Debug.LogWarning("[WeaponStorage] Arma '" + id + "' do save não está no catálogo.");
        }
        OnChanged?.Invoke();
    }
}
