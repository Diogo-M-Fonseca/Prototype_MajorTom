using UnityEngine;

public class UpgradeShop : MonoBehaviour
{
    [Tooltip("Carteira do jogador.")]
    [SerializeField] private PlayerWallet _wallet;

    [Tooltip("Armazém onde os upgrades comprados ficam.")]
    [SerializeField] private UpgradeStorage _storage;

    [Tooltip("Upgrades à venda.")]
    [SerializeField] private UpgradeData[] _catalog;

    [Tooltip("Se verdadeiro, cada upgrade só pode ser comprado uma vez (enquanto não o tiveres).")]
    [SerializeField] private bool _singlePurchase;

    public UpgradeData[] Catalog => _catalog;

    public bool CanBuy(UpgradeData data)
    {
        if (data == null || _wallet == null || _storage == null)
            return false;

        if (_singlePurchase && _storage.Contains(data))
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
}