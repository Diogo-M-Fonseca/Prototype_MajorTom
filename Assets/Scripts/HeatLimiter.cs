using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewHeatLimiter", menuName = "Game/Weapons/Limiters/Heat Limiter")]
public class HeatLimiter : WeaponLimiter
{
    [SerializeField, Min(0.01f)] private float _heatPerSecond = 0.25f;
    [SerializeField, Min(0.01f)] private float _coolingPerSecond = 0.15f;

    [Tooltip("Depois de sobreaquecer, a arma volta a disparar quando o calor descer até este valor.")]
    [SerializeField, Range(0f, 1f)] private float _resumeThreshold = 0.3f;

    private WeaponStats _stats;
    private float _heat;

    public float Heat => _heat;
    public bool IsOverheated { get; private set; }

    public override bool CanFire => !IsOverheated;
    public override float Fraction => _heat;

    public event Action<bool> OnOverheatChanged;

    public override void WriteBaseStats(WeaponStats stats)
    {
        stats.Set(WeaponStatKey.HeatPerSecond, _heatPerSecond);
        stats.Set(WeaponStatKey.CoolingPerSecond, _coolingPerSecond);
    }

    public override void Initialize(Weapon weapon)
    {
        _stats = weapon.Stats;
        _heat = 0f;
        IsOverheated = false;
    }

    public override void Tick(float deltaTime, bool isFiring)
    {
        if (isFiring)
        {
            _heat = Mathf.Min(1f, _heat + _stats.Get(WeaponStatKey.HeatPerSecond) * deltaTime);

            if (_heat >= 1f)
                SetOverheated(true);
        }
        else if (_heat > 0f)
        {
            _heat = Mathf.Max(0f, _heat - _stats.Get(WeaponStatKey.CoolingPerSecond) * deltaTime);
        }

        if (IsOverheated && _heat <= _resumeThreshold)
            SetOverheated(false);
    }

    private void SetOverheated(bool value)
    {
        if (IsOverheated == value)
            return;

        IsOverheated = value;
        OnOverheatChanged?.Invoke(value);
    }
}