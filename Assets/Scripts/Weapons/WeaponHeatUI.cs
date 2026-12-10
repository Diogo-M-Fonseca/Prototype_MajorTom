using UnityEngine;
using UnityEngine.UI;

public class WeaponHeatUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponSystem _weapons;
    [SerializeField] private Image _heatFill;

    [Header("Colours")]
    [SerializeField] private Color _normalColor = Color.green;
    [SerializeField] private Color _overheatedColor = Color.red;

    private void Update()
    {
        if (_weapons == null || _heatFill == null)
            return;

        Weapon weapon = _weapons.PrimaryWeapon;
        HeatLimiter heat = weapon != null ? weapon.Limiter as HeatLimiter : null;

        if (heat == null)
        {
            _heatFill.fillAmount = 0f;
            _heatFill.color = _normalColor;
            return;
        }

        _heatFill.fillAmount = heat.Heat;
        _heatFill.color = heat.IsOverheated ? _overheatedColor : _normalColor;
    }
}
