using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewLaserWeapon", menuName = "Game/Weapons/Behaviours/Laser Weapon Behaviour")]
public class LaserWeaponBehaviour : WeaponBehaviour
{
    [Header("Charge Settings")]
    [Tooltip("Segundos de carga até o feixe ser disparado.")]
    [FormerlySerializedAs("chargeTime")]
    [SerializeField, Min(0.1f)] private float _chargeTime = 1f;

    [Header("Movimento da nave")]
    [Tooltip("Fração da velocidade de rotação mantida ao fim da carga (1 = sem limite).")]
    [SerializeField, Range(0f, 1f)] private float _chargeTurnScale = 0.7f;

    [Tooltip("Fração da velocidade de rotação mantida enquanto o feixe está ativo (1 = sem limite).")]
    [SerializeField, Range(0f, 1f)] private float _firingTurnScale = 0.6f;

    /// <summary>
    /// Inicia a carga do laser e liberta qualquer limite de movimento anterior.
    /// </summary>
    public override void StartFiring(Weapon weapon)
    {
        weapon.SetCharging(true);
        weapon.SetChargeProgress(0f);
        weapon.SetLaserActive(false);

        weapon.Context.SetMovementLimit(1f, 1f);

        weapon.Context.LaserBeam?.StopBeam();
    }

    /// <summary>
    /// Cancela a carga, desliga o feixe e repõe o movimento da nave.
    /// </summary>
    public override void StopFiring(Weapon weapon)
    {
        weapon.SetCharging(false);
        weapon.SetChargeProgress(0f);
        weapon.SetLaserActive(false);

        weapon.Context.LaserBeam?.StopBeam();

        weapon.Context.SetMovementLimit(1f, 1f);
    }

    /// <summary>
    /// Avança a carga e liga o feixe quando esta completa.
    /// </summary>
    public override void Tick(Weapon weapon, float deltaTime)
    {
        if (!weapon.IsFiring)
            return;

        if (!weapon.IsCharging)
            return;

        float progress =
            weapon.ChargeProgress + deltaTime / _chargeTime;

        weapon.SetChargeProgress(progress);

        float charge = Mathf.Clamp01(progress);
        weapon.Context.SetMovementLimit(1f - charge, Mathf.Lerp(1f, _chargeTurnScale, charge));

        if (progress >= 1f)
        {
            weapon.SetCharging(false);
            weapon.SetLaserActive(true);

            weapon.Context.SetMovementLimit(0f, _firingTurnScale);

            weapon.Context.LaserBeam?.StartBeam(
                weapon.Context.FiringPoint
            );
        }
    }
}
