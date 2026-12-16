using TMPro;
using UnityEngine;

public class WalletDisplay : MonoBehaviour
{
    [SerializeField] private PlayerWallet _wallet;
    [SerializeField] private TMP_Text _moneyText;
    [SerializeField] private TMP_Text _resourcesText;

    private void OnEnable()
    {
        _wallet.OnChanged += Refresh;
        Refresh();
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        _wallet.OnChanged -= Refresh;
    }

    private void Refresh()
    {
        _moneyText.text = _wallet.Money + "$";
        _resourcesText.text = _wallet.Resources + " res";
    }
}
