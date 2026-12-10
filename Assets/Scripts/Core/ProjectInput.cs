using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectInput : MonoBehaviour
{
    public static InputAction Get(string path, Object context = null)
    {
        InputActionAsset actions = InputSystem.actions;

        if (actions == null)
        {
            Debug.LogError("Input: não há Project-Wide Actions definidas (Project Settings/Input System Package).", context);
            return null;
        }

        InputAction action = actions.FindAction(path, false);

        if (action == null)
            Debug.LogError($"Input: a ação '{path}' não existe nas Project-Wide Actions.", context);

        return action;
    }
}
