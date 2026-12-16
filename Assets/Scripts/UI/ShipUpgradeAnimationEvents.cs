using UnityEngine;

public class ShipUpgradeAnimationEvents : MonoBehaviour
{
    [SerializeField] private HangarController _hangar;
    [SerializeField] private GameObject _upgradesPanel;
    [SerializeField] private GameObject _weaponsPanel;

    private void OnEnable()
    {
        _hangar.OnStateChanged += HandleStateChanged;
        Show(null);
    }

    private void OnDisable()
    {
        _hangar.OnStateChanged -= HandleStateChanged;
    }

    // Esconde tudo enquanto a câmara se mexe.
    private void HandleStateChanged(HangarState state)
    {
        Show(null);
    }

    // Chamado pelos Animation Events. O número é ignorado: quem manda é o estado do hangar.
    public void OnEnableUI(int uiToEnable)
    {
        switch (_hangar.State)
        {
            case HangarState.Upgrades:
                Show(_upgradesPanel);
                break;
            case HangarState.Weapons:
                Show(_weaponsPanel);
                break;
            default:
                Show(null);
                break;
        }
    }

    private void Show(GameObject panel)
    {
        if (_upgradesPanel != null)
            _upgradesPanel.SetActive(_upgradesPanel == panel);
        if (_weaponsPanel != null)
            _weaponsPanel.SetActive(_weaponsPanel == panel);
    }
}