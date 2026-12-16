using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HangarEscape : MonoBehaviour
{
    [Tooltip("Todos os botões Return. O Esc carrega no que estiver visível.")]
    [SerializeField] private Button[] _returnButtons;

    private const string CancelActionName = "UI/Cancel";

    private InputAction _cancel;

    private void Awake()
    {
        _cancel = InputSystem.actions.FindAction(CancelActionName);
    }

    private void Update()
    {
        if (_cancel == null || !_cancel.WasPressedThisFrame())
            return;

        foreach (Button button in _returnButtons)
        {
            if (button != null && button.isActiveAndEnabled && button.IsInteractable())
            {
                button.onClick.Invoke();
                return;
            }
        }
    }
}
