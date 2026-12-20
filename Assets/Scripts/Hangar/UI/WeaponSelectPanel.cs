using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSelectPanel : MonoBehaviour
{
    [Header("Sistema")]
    [SerializeField] private HangarController _hangar;
    [SerializeField] private WeaponWall _wall;
    [SerializeField] private PlayerWallet _wallet;
    [SerializeField] private WeaponStorage _storage;
    [SerializeField] private WeaponLoadout _loadout;

    [Header("UI")]
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _descriptionText;
    [SerializeField] private Button _equipButton;
    [SerializeField] private TMP_Text _equipLabel;
    [SerializeField] private Button _buyButton;
    [SerializeField] private TMP_Text _buyLabel;

    private void OnEnable()
    {
        _hangar.OnStateChanged += HandleStateChanged;
        _wall.OnIndexChanged += HandleIndexChanged;
        _wallet.OnChanged += Refresh;
        _storage.OnChanged += Refresh;
        _loadout.OnChanged += Refresh;
        _equipButton.onClick.AddListener(Equip);
        _buyButton.onClick.AddListener(Buy);
        Refresh();
    }

    private void OnDisable()
    {
        _hangar.OnStateChanged -= HandleStateChanged;
        _wall.OnIndexChanged -= HandleIndexChanged;
        _wallet.OnChanged -= Refresh;
        _storage.OnChanged -= Refresh;
        _loadout.OnChanged -= Refresh;
        _equipButton.onClick.RemoveListener(Equip);
        _buyButton.onClick.RemoveListener(Buy);
    }

    private void HandleStateChanged(HangarState state) => Refresh();
    private void HandleIndexChanged(int index) => Refresh();
    private void Equip() => _wall.TryEquipActive();
    private void Buy() => _wall.TryBuyActive();

    private void Refresh()
    {
        WeaponData weapon = _wall.Active;
        if (weapon == null)
        {
            _nameText.text = "-";
            if (_descriptionText != null)
                _descriptionText.text = "";
            _equipLabel.text = "Equip";
            _buyLabel.text = "Buy";
            _equipButton.interactable = false;
            _buyButton.interactable = false;
            return;
        }

        _nameText.text = string.IsNullOrEmpty(weapon.WeaponName) ? weapon.name : weapon.WeaponName;
        if (_descriptionText != null)
            _descriptionText.text = weapon.Description;

        _equipButton.interactable = _wall.CanEquip;
        _equipLabel.text = _wall.IsEquippedInSelectedSlot ? "Equipped" : "Equip";

        _buyButton.interactable = _wall.CanBuy;
        _buyLabel.text = _wall.IsOwned ? "Owned" : "Buy\n<size=60%>" + FormatCost(_wall.ActiveCost) + "</size>";
    }

    private static string FormatCost(UpgradeCost cost)
    {
        if (cost == null || cost.IsFree)
            return "Free";
        if (cost.Resources == 0)
            return cost.Money + "$";
        if (cost.Money == 0)
            return cost.Resources + " res";
        return cost.Money + "$ + " + cost.Resources + " res";
    }
}