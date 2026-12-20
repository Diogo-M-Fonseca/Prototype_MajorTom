using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UpgradeCatalog", menuName = "Game/Upgrades/Catalog")]
public class UpgradeCatalog : ScriptableObject
{
    [Tooltip("Todos os upgrades existentes. Um upgrade fora desta lista não consegue ser carregado do save.")]
    [SerializeField] private UpgradeData[] _upgrades;

    private Dictionary<string, UpgradeData> _lookup;

    public UpgradeData[] Upgrades => _upgrades;

    public UpgradeData Find(string id)
    {
        if (_lookup == null)
        {
            _lookup = new Dictionary<string, UpgradeData>();
            foreach (UpgradeData u in _upgrades)
            {
                if (u != null && !string.IsNullOrEmpty(u.Id))
                    _lookup[u.Id] = u;
            }
        }
        return id != null && _lookup.TryGetValue(id, out UpgradeData found) ? found : null;
    }
}