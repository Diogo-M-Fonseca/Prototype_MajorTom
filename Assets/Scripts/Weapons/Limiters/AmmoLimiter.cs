using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewAmmoLimiter", menuName = "Game/Weapons/Limiters/Ammo Limiter")]
public class AmmoLimiter : WeaponLimiter
{
    [SerializeField, Min(1)] private int _maxAmmo = 50;
    [SerializeField, Min(0f)] private float _reloadDuration = 2f;
    [SerializeField] private AudioClip _reloadClip;

    private Weapon _weapon;
    private WeaponStats _stats;
    private int _ammo;
    private float _reloadTimer;

    public int CurrentAmmo => _ammo;
    public int MaxAmmo => Mathf.Max(1, Mathf.RoundToInt(_stats != null ? _stats.Get(WeaponStatKey.MaxAmmo) : _maxAmmo));
    public bool IsReloading { get; private set; }

    public override bool CanFire => !IsReloading && _ammo > 0;
    public override float Fraction => MaxAmmo > 0 ? (float)_ammo / MaxAmmo : 0f;

    public event Action<int, int> OnAmmoChanged;

    public override void WriteBaseStats(WeaponStats stats)
    {
        stats.Set(WeaponStatKey.MaxAmmo, _maxAmmo);
        stats.Set(WeaponStatKey.ReloadDuration, _reloadDuration);
    }

    public override void Initialize(Weapon weapon)
    {
        _weapon = weapon;
        _stats = weapon.Stats;
        _ammo = MaxAmmo;
        IsReloading = false;
        OnAmmoChanged?.Invoke(_ammo, MaxAmmo);
    }

    public override void Tick(float deltaTime, bool isFiring)
    {
        if (!IsReloading)
            return;

        _reloadTimer -= deltaTime;

        if (_reloadTimer > 0f)
            return;

        IsReloading = false;
        _ammo = MaxAmmo;
        OnAmmoChanged?.Invoke(_ammo, MaxAmmo);
    }

    public override void OnShot()
    {
        if (_ammo <= 0)
            return;

        _ammo--;
        OnAmmoChanged?.Invoke(_ammo, MaxAmmo);

        if (_ammo <= 0)
            Reload();
    }

    public override void Reload()
    {
        if (IsReloading || _ammo >= MaxAmmo)
            return;

        IsReloading = true;
        _reloadTimer = _stats.Get(WeaponStatKey.ReloadDuration);

        if (_reloadClip != null && _weapon != null && _weapon.Owner != null && _weapon.Owner.AudioSource != null)
            _weapon.Owner.AudioSource.PlayOneShot(_reloadClip);
    }
}