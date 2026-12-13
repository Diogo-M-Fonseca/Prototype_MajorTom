using UnityEngine;

public class ShipUpgradeAnimationEvents : MonoBehaviour
{
    [SerializeField]
    private GameObject[] _UIElements;

    public void OnEnableUI(int uiToEnable)
    {
        foreach (GameObject element in _UIElements)
        {
            element.SetActive(false);
        }
        _UIElements[uiToEnable].SetActive(true);
    }
}
