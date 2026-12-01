using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _ammoText;
    [SerializeField] private GunController _gunController;

    private void OnEnable()
    {
        if (_gunController == null)
            return;

        _gunController.OnAmmoChanged += UpdateAmmo;
        UpdateAmmo(_gunController.CurrentAmmo, _gunController.MaxAmmo);
    }

    private void OnDisable()
    {
        if (_gunController != null)
        {
            _gunController.OnAmmoChanged -= UpdateAmmo;
        }
    }

    private void UpdateAmmo(int currentAmmo, int maxAmmo)
    {
        if (_ammoText != null)
        {
            _ammoText.text = $"{currentAmmo}";
        }
    }
}

