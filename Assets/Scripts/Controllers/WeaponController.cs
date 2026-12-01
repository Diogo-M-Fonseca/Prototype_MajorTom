using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponManager _weaponManager;

    [Header("Input")]
    [SerializeField] private InputActionReference _fireAction;
    [SerializeField] private InputActionReference _weaponScrollAction;

    private void OnEnable()
    {
        _fireAction?.action.Enable();
        _weaponScrollAction?.action.Enable();
    }

    private void OnDisable()
    {
        _fireAction?.action.Disable();
        _weaponScrollAction?.action.Disable();

        _weaponManager?.CurrentWeapon?.StopFiring();
    }

    private void Update()
    {
        if (_weaponManager == null)
            return;

        HandleWeaponSelection();
        HandleFiring();
    }

    private void HandleWeaponSelection()
    {
        if (_weaponScrollAction == null)
            return;

        float scroll = _weaponScrollAction.action.ReadValue<Vector2>().y;

        if (scroll > 0.1f)
        {
            _weaponManager.SelectNextWeapon();
        }
        else if (scroll < -0.1f)
        {
            _weaponManager.SelectPreviousWeapon();
        }
    }

    private void HandleFiring()
    {
        Weapon currentWeapon = _weaponManager.CurrentWeapon;

        if (currentWeapon == null || _fireAction == null)
            return;

        if (_fireAction.action.IsPressed())
            currentWeapon.StartFiring();
        else
            currentWeapon.StopFiring();
    }
}