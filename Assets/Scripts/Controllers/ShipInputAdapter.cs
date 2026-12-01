using UnityEngine;
using UnityEngine.InputSystem;

public class ShipInputAdapter : MonoBehaviour
{
    [SerializeField] SpaceshipController _ship;
    [SerializeField] InputActionReference _move;
    [SerializeField] InputActionReference _look;
    [SerializeField] bool _lockCursor = true;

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
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_lockedNow)
            SetCursorLocked(true);

        Vector2 m = _move.action.ReadValue<Vector2>();
        _ship.SetInput(m.x, m.y);

        if (_lockedNow)
        {
            Vector2 l = _look.action.ReadValue<Vector2>();
            _ship.AddLook(l.x, l.y);
        }
    }

    bool _lockedNow;

    void SetCursorLocked(bool locked)
    {
        _lockedNow = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}