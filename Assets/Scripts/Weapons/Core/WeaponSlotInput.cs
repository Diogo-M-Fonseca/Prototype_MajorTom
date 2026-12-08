using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponSlotInput : MonoBehaviour
{
    [SerializeField] private WeaponManager _manager;
    [SerializeField, Min(0)] private int _leftSlot = 0;
    [SerializeField, Min(0)] private int _rightSlot = 1;

    private InputAction _attack;

    private void OnEnable()
    {
        _attack = ProjectInput.Get("Player/Attack", this);
    }

    private void Update()
    {
        if (_manager == null)
            return;

        UpdateSlot(_leftSlot);
        UpdateSlot(_rightSlot);
    }

    private void OnDisable()
    {
        StopSlot(_leftSlot);
        StopSlot(_rightSlot);
    }

    private void UpdateSlot(int slot)
    {
        Weapon weapon = _manager.GetWeapon(slot);

        if (weapon == null)
            return;

        if (_attack != null && _attack.IsPressed())
            weapon.StartFiring();
        else
            weapon.StopFiring();
    }

    private void StopSlot(int slot)
    {
        if (_manager == null)
            return;

        _manager.GetWeapon(slot)?.StopFiring();
    }
}