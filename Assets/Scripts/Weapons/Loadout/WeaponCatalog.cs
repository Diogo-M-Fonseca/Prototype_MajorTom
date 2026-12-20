using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponCatalog", menuName = "Game/Weapons/Catalog")]
public class WeaponCatalog : ScriptableObject
{
    [Tooltip("Armas disponíveis no hangar, pela ordem da coluna na parede.")]
    [SerializeField] private WeaponData[] _weapons;

    private Dictionary<string, WeaponData> _lookup;

    public WeaponData[] Weapons => _weapons;

    public WeaponData Find(string id)
    {
        if (_lookup == null)
        {
            _lookup = new Dictionary<string, WeaponData>();
            foreach (WeaponData w in _weapons)
            {
                if (w != null)
                    _lookup[w.name] = w;
            }
        }
        return id != null && _lookup.TryGetValue(id, out WeaponData found) ? found : null;
    }
}
