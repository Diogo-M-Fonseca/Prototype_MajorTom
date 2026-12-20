using UnityEngine;

public class WeaponShop : MonoBehaviour
{
    [Tooltip("Carteira do jogador.")]
    [SerializeField] private PlayerWallet _wallet;

    [Tooltip("Armas desbloqueadas.")]
    [SerializeField] private WeaponStorage _storage;

    [Tooltip("Preços, na mesma ordem do catálogo de armas.")]
    [SerializeField] private WeaponPrice[] _prices;

    public UpgradeCost GetCost(WeaponData weapon)
    {
        if (_prices == null)
            return null;

        foreach (WeaponPrice p in _prices)
        {
            if (p != null && p.Weapon == weapon)
                return p.Cost;
        }
        return null;
    }

    public bool CanBuy(WeaponData weapon)
    {
        return weapon != null && !_storage.IsOwned(weapon) && _wallet.CanAfford(GetCost(weapon));
    }

    public bool TryBuy(WeaponData weapon)
    {
        if (!CanBuy(weapon) || !_wallet.TrySpend(GetCost(weapon)))
            return false;

        _storage.Unlock(weapon);
        return true;
    }
}