using UnityEngine;
using UnityEngine.InputSystem;

public class ShipInputAdapter : MonoBehaviour
{
    [SerializeField] SpaceshipController _ship;
    [SerializeField] InputActionReference _move;
    [SerializeField] InputActionReference _look;
    [SerializeField] bool _lockCursor = true;

    private bool _lockedNow;

    void OnEnable()
    {
        _move.action.Enable();
        _look.action.Enable();
        SetCursorLocked(_lockCursor);
    }

    void OnDisable()
    {
        _move.action.Disable();
        _look.action.Disable();
        SetCursorLocked(false);
    }

    void Update()
    {
        _lockedNow = Cursor.lockState == CursorLockMode.Locked;

        SettingsUI menu = SettingsUI.Instance;
        if (menu != null && menu.IsOpen)
        {
            if (_ship != null) _ship.SetInput(0f, 0f);
            return;
        }

        if (LevelManager.Instance != null && LevelManager.Instance.HasEnded)
        {
            if (_ship != null) _ship.SetInput(0f, 0f);
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_lockedNow)
            SetCursorLocked(true);

        Vector2 m = _move.action.ReadValue<Vector2>();
        _ship.SetInput(m.x, m.y);

        if (_lockedNow)
        {
            Vector2 l = _look.action.ReadValue<Vector2>();
            _ship.AddLook(l.x, l.y);
        }
    }

    void SetCursorLocked(bool locked)
    {
        _lockedNow = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}