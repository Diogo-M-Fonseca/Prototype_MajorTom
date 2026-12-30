using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWeaponInput : MonoBehaviour
{
    [SerializeField] private WeaponSystem _weapons;

    private InputAction _attack;
    private InputAction _attackSecondary;
    private InputAction _reload;

    private void Awake()
    {
        if (_weapons == null)
            _weapons = GetComponentInParent<WeaponSystem>();

        if (_weapons == null)
            Debug.LogError($"{name}: falta o WeaponSystem.", this);
    }

    private void OnEnable()
    {
        _attack = ProjectInput.Get("Player/Attack", this);
        _attackSecondary = ProjectInput.Get("Player/AttackSecondary", this);
        _reload = ProjectInput.Get("Player/Reload", this);
    }

    private void OnDisable()
    {
        if (_weapons != null)
            _weapons.SetFiring(false);
    }

    private void Update()
    {
        if (_weapons == null)
            return;

        // Em pausa o clique não dispara.
        if (LevelManager.Instance != null && LevelManager.Instance.IsPaused)
        {
            _weapons.SetFiring(false);
            return;
        }

        bool primary = _attack != null && _attack.IsPressed();
        bool secondary = _attackSecondary != null && _attackSecondary.IsPressed();

        for (int group = 0; group < _weapons.GroupCount; group++)
            _weapons.SetGroupFiring(group, group == 0 ? primary : secondary);

        if (_reload != null && _reload.WasPressedThisFrame())
            _weapons.Reload();
    }
}
