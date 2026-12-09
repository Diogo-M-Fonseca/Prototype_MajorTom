using UnityEngine;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _ammoText;
    [SerializeField] private WeaponSystem _weapons;

    private AmmoLimiter _bound;

    private void OnEnable()
    {
        if (_weapons == null)
            return;

        _weapons.OnWeaponsChanged += Rebind;
        Rebind();
    }

    private void OnDisable()
    {
        if (_weapons != null)
            _weapons.OnWeaponsChanged -= Rebind;

        Unbind();
    }

    private void Rebind()
    {
        Unbind();

        Weapon weapon = _weapons.PrimaryWeapon;
        _bound = weapon != null ? weapon.Limiter as AmmoLimiter : null;

        if (_bound == null)
        {
            UpdateAmmo(0, 0);

            if (_ammoText != null)
                _ammoText.text = string.Empty;

            return;
        }

        _bound.OnAmmoChanged += UpdateAmmo;
        UpdateAmmo(_bound.CurrentAmmo, _bound.MaxAmmo);
    }

    private void Unbind()
    {
        if (_bound != null)
            _bound.OnAmmoChanged -= UpdateAmmo;

        _bound = null;
    }

    private void UpdateAmmo(int currentAmmo, int maxAmmo)
    {
        if (_ammoText != null && _bound != null)
            _ammoText.text = $"{currentAmmo}";
    }
}