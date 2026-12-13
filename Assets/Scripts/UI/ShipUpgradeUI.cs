using UnityEngine;

public class ShipUpgradeUI : MonoBehaviour
{
    [SerializeField]
    private Animator _cameraAnimator;

    public void Return()
    {
        _cameraAnimator.SetTrigger("Return");
    }
}
