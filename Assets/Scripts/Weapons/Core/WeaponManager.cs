using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class WeaponManager : MonoBehaviour
{
    [Header("Weapon Slots")]
    [SerializeField] private WeaponData[] _weaponSlots;

    [Header("References")]
    [SerializeField] private Transform _firingPoint;
    [SerializeField] private ProjectilePool _projectilePool;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private Behaviour _movementController;
    [SerializeField] private LaserBeam _laserBeam;

    private Weapon[] _weapons;
    private int _selectedSlotIndex = -1;
    private bool _hasBeenEnabled;
    private Rigidbody _shipBody;
    private ShipBoost _shipBoost;
    private SpaceshipController _ship;

    public Transform FiringPoint => _firingPoint;

    public Vector3 ShooterVelocity => _shipBody != null ? _shipBody.linearVelocity : Vector3.zero;
    public float SpeedMultiplier => _shipBoost != null ? _shipBoost.CurrentMultiplier : 1f;

    public Weapon CurrentWeapon =>
        _selectedSlotIndex >= 0 ? _weapons[_selectedSlotIndex] : null;

    public int SelectedSlotIndex => _selectedSlotIndex;
    public int SlotCount => _weapons.Length;

    public Weapon GetWeapon(int slotIndex)
    {
        if (_weapons == null || slotIndex < 0 || slotIndex >= _weapons.Length)
            return null;

        return _weapons[slotIndex];
    }

    public event Action<Weapon> OnSelectedWeaponChanged;

    private void Awake()
    {
        _shipBody = GetComponentInParent<Rigidbody>();
        if (_shipBody == null && _firingPoint != null)
            _shipBody = _firingPoint.GetComponentInParent<Rigidbody>();

        Transform shipRoot = _shipBody != null ? _shipBody.transform : transform.root;
        _shipBoost = shipRoot.GetComponentInChildren<ShipBoost>();
        _ship = shipRoot.GetComponentInParent<SpaceshipController>();
        if (_ship == null)
            _ship = shipRoot.GetComponentInChildren<SpaceshipController>();

        InitializeWeapons();
    }

    private void Update()
    {
        foreach (Weapon weapon in _weapons)
        {
            weapon?.Tick(Time.deltaTime);
        }
    }

    private void OnEnable()
    {
        if (_hasBeenEnabled)
            CurrentWeapon?.Equip();

        _hasBeenEnabled = true;
    }

    private void OnDisable()
    {
        CurrentWeapon?.Unequip();
    }

    private void InitializeWeapons()
    {
        _weapons = new Weapon[_weaponSlots.Length];

        WeaponContext context = new WeaponContext(
            _firingPoint,
            this,
            _projectilePool,
            _audioSource,
            _laserBeam,
            SetMovementLocked,
            () => ShooterVelocity,
            () => SpeedMultiplier,
            SetMovementLimit
        );

        for (int i = 0; i < _weaponSlots.Length; i++)
        {
            WeaponData data = _weaponSlots[i];

            if (data == null)
                continue;

            if (data.WeaponBehaviour == null)
            {
                Debug.LogWarning(
                    $"A arma no slot {i + 1} não tem um comportamento associado.",
                    this
                );

                continue;
            }

            _weapons[i] = new Weapon(data, context);
        }

        for (int i = 0; i < _weapons.Length; i++)
        {
            if (_weapons[i] != null)
            {
                SelectSlot(i);
                break;
            }
        }
    }

    public void SelectNextWeapon()
    {
        SelectRelativeWeapon(1);
    }

    public void SelectPreviousWeapon()
    {
        SelectRelativeWeapon(-1);
    }

    public void SelectSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _weapons.Length)
            return;

        Weapon newWeapon = _weapons[slotIndex];

        if (newWeapon == null || slotIndex == _selectedSlotIndex)
            return;

        CurrentWeapon?.Unequip();

        _selectedSlotIndex = slotIndex;

        CurrentWeapon.Equip();

        OnSelectedWeaponChanged?.Invoke(CurrentWeapon);
    }

    private void SelectRelativeWeapon(int direction)
    {
        if (_weapons.Length <= 1 || _selectedSlotIndex < 0)
            return;

        for (int i = 1; i <= _weapons.Length; i++)
        {
            int nextIndex =
                (_selectedSlotIndex + direction * i + _weapons.Length)
                % _weapons.Length;

            if (_weapons[nextIndex] != null)
            {
                SelectSlot(nextIndex);
                return;
            }
        }
    }

    private void SetMovementLimit(float speedFraction, float turnScale)
    {
        if (_ship == null)
            return;

        if (speedFraction >= 0.999f && turnScale >= 0.999f)
            _ship.ClearMovementLimit();
        else
            _ship.SetMovementLimit(speedFraction, turnScale);
    }

    private void SetMovementLocked(bool locked)
    {
        if (_movementController != null)
            _movementController.enabled = !locked;
    }
}