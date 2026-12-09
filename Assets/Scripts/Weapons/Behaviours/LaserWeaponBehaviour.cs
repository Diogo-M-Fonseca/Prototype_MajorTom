using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewLaserWeapon", menuName = "Game/Weapons/Behaviours/Laser Weapon Behaviour")]
public class LaserWeaponBehaviour : WeaponBehaviour
{
    [Header("Laser Settings")]
    [Tooltip("Dano por segundo causado pelo feixe.")]
    [SerializeField, Min(0f)] private float _damagePerSecond = 20f;

    [Tooltip("Alcance do feixe.")]
    [SerializeField, Min(0.1f)] private float _range = 500f;

    [Header("Charge Settings")]
    [Tooltip("Segundos de carga antes de o feixe ligar.")]
    [FormerlySerializedAs("chargeTime")]
    [SerializeField, Min(0.1f)] private float _chargeTime = 1f;

    [Header("Movimento da nave")]
    [Tooltip("Escala da velocidade de viragem no fim da carga (1 = sem limite).")]
    [SerializeField, Range(0f, 1f)] private float _chargeTurnScale = 0.7f;

    [Tooltip("Escala da velocidade de viragem com o feixe ligado.")]
    [SerializeField, Range(0f, 1f)] private float _firingTurnScale = 0.6f;

    private float _progress;

    public bool IsCharging { get; private set; }
    public bool IsLaserActive { get; private set; }
    public float ChargeProgress => _progress;

    public override void WriteBaseStats(WeaponStats stats)
    {
        stats.Set(WeaponStatKey.Damage, _damagePerSecond);
        stats.Set(WeaponStatKey.Range, _range);
    }

    public override void StartFiring(Weapon weapon)
    {
        IsCharging = true;
        IsLaserActive = false;
        _progress = 0f;

        weapon.Mount.LaserBeam?.StopBeam();
        weapon.Owner.SetMovementLimit(1f, 1f);
    }

    public override void StopFiring(Weapon weapon)
    {
        IsCharging = false;
        IsLaserActive = false;
        _progress = 0f;

        weapon.Mount.LaserBeam?.StopBeam();
        weapon.Owner.SetMovementLimit(1f, 1f);
    }

    public override void Tick(Weapon weapon, float deltaTime)
    {
        if (!weapon.IsFiring || !IsCharging)
            return;

        _progress += deltaTime / _chargeTime;

        float charge = Mathf.Clamp01(_progress);
        weapon.Owner.SetMovementLimit(1f - charge, Mathf.Lerp(1f, _chargeTurnScale, charge));

        if (_progress < 1f)
            return;

        IsCharging = false;
        IsLaserActive = true;

        weapon.Owner.SetMovementLimit(0f, _firingTurnScale);

        weapon.Mount.LaserBeam?.StartBeam(
            weapon.Mount.FiringPoint,
            weapon.Stats.Get(WeaponStatKey.Damage),
            weapon.Stats.Get(WeaponStatKey.Range));
    }

    public override void OnUnequipped(Weapon weapon)
    {
        weapon.Mount.LaserBeam?.StopBeam();
        weapon.Owner.SetMovementLimit(1f, 1f);
    }
}