using UnityEngine;
using UnityEngine.UI;

public class WeaponHeatUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponManager _weaponManager;
    [SerializeField] private Image _heatFill;

    [Header("Colours")]
    [SerializeField] private Color _normalColor = Color.green;
    [SerializeField] private Color _overheatedColor = Color.red;

    private void Update()
    {
        if (_weaponManager == null || _heatFill == null)
            return;

        Weapon weapon = _weaponManager.CurrentWeapon;

        if (weapon == null)
        {
            _heatFill.fillAmount = 0f;
            _heatFill.color = _normalColor;
            return;
        }

        _heatFill.fillAmount = weapon.CurrentHeat;
        _heatFill.color = weapon.IsOverheated ? _overheatedColor : _normalColor;
    }
}
