using System.Collections.Generic;
using System;
using UnityEngine;

public class UpgradeStorage : MonoBehaviour, ISaveParticipant
{
    [Tooltip("Catálogo para converter ids do save em upgrades.")]
    [SerializeField] private UpgradeCatalog _catalog;

    [Tooltip("Upgrades de um jogo novo, para testes (ignorado se existir save).")]
    [SerializeField] private List<UpgradeData> _startItems = new List<UpgradeData>();

    [Tooltip("Se ligado, o armazém não aceita o mesmo upgrade duas vezes (e limpa repetidos de saves antigos).")]
    [SerializeField] private bool _unique = true;

    private readonly List<UpgradeData> _items = new List<UpgradeData>();

    public IReadOnlyList<UpgradeData> Items => _items;

    public event Action OnChanged;

    private void Awake()
    {
        _items.AddRange(_startItems);
    }

    public void Add(UpgradeData data)
    {
        if (data == null || (_unique && _items.Contains(data)))
            return;

        _items.Add(data);
        OnChanged?.Invoke();
    }

    public bool Remove(UpgradeData data)
    {
        bool removed = _items.Remove(data);
        if (removed)
            OnChanged?.Invoke();
        return removed;
    }

    public bool Contains(UpgradeData data)
    {
        return _items.Contains(data);
    }

    public void Capture(SaveData data)
    {
        data.StoredUpgrades.Clear();
        foreach (UpgradeData u in _items)
            data.StoredUpgrades.Add(u.Id);
    }

    public void Restore(SaveData data)
    {
        _items.Clear();
        foreach (string id in data.StoredUpgrades)
        {
            UpgradeData u = _catalog != null ? _catalog.Find(id) : null;
            if (u != null)
            {
                if (!_unique || !_items.Contains(u))
                    _items.Add(u);
            }
            else
                Debug.LogWarning("[UpgradeStorage] Upgrade '" + id + "' do save não está no catálogo.");
        }
        OnChanged?.Invoke();
    }
}