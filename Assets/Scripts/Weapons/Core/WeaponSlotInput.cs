using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponSlotInput : MonoBehaviour
{
    [SerializeField] private WeaponManager _manager;
    [SerializeField, Min(0)] private int _leftSlot = 0;
    [SerializeField, Min(0)] private int _rightSlot = 1;

    [Header("Input")]
    [SerializeField] private InputActionReference _leftAction;
    [SerializeField] private InputActionReference _rightAction;

    private void OnEnable()
    {
        if (_leftAction == null || _rightAction == null)
            Debug.LogWarning($"{name}: faltam as ações do WeaponSlotInput (esquerda e direita).", this);

        _leftAction?.action.Enable();
        _rightAction?.action.Enable();
    }

    private void Update()
    {
        if (_manager == null)
            return;

        UpdateSlot(_leftSlot, _leftAction);
        UpdateSlot(_rightSlot, _rightAction);
    }

    private void OnDisable()
    {
        StopSlot(_leftSlot);
        StopSlot(_rightSlot);
    }

    private void UpdateSlot(int slot, InputActionReference action)
    {
        Weapon weapon = _manager.GetWeapon(slot);

        if (weapon == null)
            return;

        if (action != null && action.action.IsPressed())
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

