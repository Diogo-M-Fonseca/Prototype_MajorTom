using UnityEngine;

public class ShipUpgradeUI : MonoBehaviour
{
    [SerializeField]
    private Animator _cameraAnimator;

    public void OnReturn()
    {
        ResetAllTriggers();
        _cameraAnimator.SetTrigger("Return");
    }

    public void OnSelectWeaponLeft()
    {
        ResetAllTriggers();
        _cameraAnimator.SetTrigger("Weapon");
        // Add stuff to differentiate to other weapon
    }

    public void OnSelectWeaponRight()
    {
        ResetAllTriggers();
        _cameraAnimator.SetTrigger("Weapon");
        // Add stuff to differentiate to other weapon
    }

    public void OnSelectUpgradeMenu()
    {
        ResetAllTriggers();
        _cameraAnimator.SetTrigger("Upgrades");
    }

    private void ResetAllTriggers()
    {
        foreach (var param in _cameraAnimator.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger)
            {
                _cameraAnimator.ResetTrigger(param.name);
            }
        }
    }
}
