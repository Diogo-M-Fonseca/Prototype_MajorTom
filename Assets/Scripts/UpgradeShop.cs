using UnityEngine;

public class UpgradeShop : MonoBehaviour
{
    [Tooltip("Carteira do jogador.")]
    [SerializeField] private PlayerWallet _wallet;

    [Tooltip("Armazém onde os upgrades comprados ficam.")]
    [SerializeField] private UpgradeStorage _storage;

    [Tooltip("Upgrades instalados na nave (para o Single Purchase).")]
    [SerializeField] private ShipLoadout _loadout;

    [Tooltip("Upgrades à venda.")]
    [SerializeField] private UpgradeData[] _catalog;

    [Tooltip("Se verdadeiro, cada upgrade só pode ser comprado uma vez (enquanto não o tiveres).")]
    [SerializeField] private bool _singlePurchase;

    public UpgradeData[] Catalog => _catalog;

    public bool CanBuy(UpgradeData data)
    {
        if (data == null || _wallet == null || _storage == null)
            return false;

        if (_singlePurchase && (_storage.Contains(data) || IsInstalled(data)))
            return false;

        return _wallet.CanAfford(data.Cost);
    }

    public bool TryBuy(UpgradeData data)
    {
        if (!CanBuy(data) || !_wallet.TrySpend(data.Cost))
            return false;

        _storage.Add(data);
        return true;
    }

    private bool IsInstalled(UpgradeData data)
    {
        if (_loadout == null || _loadout.Grid == null)
            return false;

        foreach (PlacedUpgrade placed in _loadout.Grid.Placed)
        {
            if (placed.Data == data)
                return true;
        }
        return false;
    }
}