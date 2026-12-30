using UnityEngine;
using UnityEngine.InputSystem;

public class ShipInputAdapter : MonoBehaviour
{
    [SerializeField] SpaceshipController _ship;
    [SerializeField] bool _lockCursor = true;

    private InputAction _move;
    private InputAction _look;
    private InputAction _click;
    private bool _lockedNow;

    void OnEnable()
    {
        _move = ProjectInput.Get("Player/Move", this);
        _look = ProjectInput.Get("Player/Look", this);
        _click = ProjectInput.Get("UI/Click", this);
        SetCursorLocked(_lockCursor);
    }

    void OnDisable()
    {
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

        // Em pausa o rato não pode acumular rotação para quando o jogo retomar.
        if (LevelManager.Instance != null && LevelManager.Instance.IsPaused)
        {
            if (_ship != null) _ship.SetInput(0f, 0f);
            return;
        }

        if (LevelManager.Instance != null && LevelManager.Instance.HasEnded)
        {
            if (_ship != null) _ship.SetInput(0f, 0f);
            return;
        }

        if (_click != null && _click.WasPressedThisFrame() && !_lockedNow)
            SetCursorLocked(true);

        Vector2 m = _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        _ship.SetInput(m.x, m.y);

        if (_lockedNow)
        {
            Vector2 l = _look != null ? _look.ReadValue<Vector2>() : Vector2.zero;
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