using UnityEngine;

public class HangarCameraAnimator : MonoBehaviour
{
    private static readonly int ReturnTrigger = Animator.StringToHash("Return");
    private static readonly int UpgradesTrigger = Animator.StringToHash("Upgrades");
    private static readonly int WeaponTrigger = Animator.StringToHash("Weapon");

    [Tooltip("Estado do hangar.")]
    [SerializeField] private HangarController _hangar;

    [Tooltip("Animator da câmara com os triggers Return, Upgrades e Weapon.")]
    [SerializeField] private Animator _cameraAnimator;

    private void OnEnable()
    {
        _hangar.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _hangar.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(HangarState state)
    {
        ResetAllTriggers();

        switch (state)
        {
            case HangarState.Hub:
                _cameraAnimator.SetTrigger(ReturnTrigger);
                break;
            case HangarState.Upgrades:
                _cameraAnimator.SetTrigger(UpgradesTrigger);
                break;
            case HangarState.Weapons:
                _cameraAnimator.SetTrigger(WeaponTrigger);
                break;
        }
    }

    private void ResetAllTriggers()
    {
        foreach (AnimatorControllerParameter param in _cameraAnimator.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger)
                _cameraAnimator.ResetTrigger(param.nameHash);
        }
    }
}