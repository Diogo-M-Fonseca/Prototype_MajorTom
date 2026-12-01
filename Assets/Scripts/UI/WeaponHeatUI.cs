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

    private Weapon _currentWeapon;

    private void Start()
    {
        if (_weaponManager == null || _heatFill == null)
        {
            Debug.LogError("WeaponHeatUI: References não configuradas.", this);
            return;
        }

        _weaponManager.OnSelectedWeaponChanged += SetWeapon;

        SetWeapon(_weaponManager.CurrentWeapon);
    }

    private void OnDestroy()
    {
        if (_weaponManager != null)
            _weaponManager.OnSelectedWeaponChanged -= SetWeapon;

        UnsubscribeFromWeapon();
    }

    private void SetWeapon(Weapon weapon)
    {
        UnsubscribeFromWeapon();

        _currentWeapon = weapon;

        if (_currentWeapon == null)
        {
            _heatFill.fillAmount = 0f;
            return;
        }

        _currentWeapon.OnHeatChanged += UpdateHeatBar;
        _currentWeapon.OnOverheatChanged += UpdateOverheatState;

        UpdateHeatBar(_currentWeapon.CurrentHeat);
        UpdateOverheatState(_currentWeapon.IsOverheated);
    }

    private void UnsubscribeFromWeapon()
    {
        if (_currentWeapon == null)
            return;

        _currentWeapon.OnHeatChanged -= UpdateHeatBar;
        _currentWeapon.OnOverheatChanged -= UpdateOverheatState;
    }

    private void UpdateHeatBar(float heat)
    {
        _heatFill.fillAmount = heat;
    }

    private void UpdateOverheatState(bool overheated)
    {
        _heatFill.color = overheated ? _overheatedColor : _normalColor;
    }
}
