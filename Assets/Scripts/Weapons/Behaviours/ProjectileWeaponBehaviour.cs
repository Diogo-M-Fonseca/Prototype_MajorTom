using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Projectile Weapon", menuName = "Game/Weapons/Behaviours/Projectile Weapon Behaviour")]
public class ProjectileWeaponBehaviour : WeaponBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField, Min(0.1f)] private float _fireRate = 10f;
    [SerializeField, Min(0.1f)] private float _projectileSpeed = 100f;
    [SerializeField, Min(1f)] private float _range = 500f;
    [SerializeField, Min(0f)] private float _damage = 10f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip _shootClip;

    public float ProjectileSpeed => _projectileSpeed;
    public float Range => _range;

    public override void Tick(Weapon weapon, float deltaTime)
    {
        if (!weapon.IsFiring || !weapon.CanFire)
            return;

        FireProjectile(weapon);
        weapon.StartFireCooldown(1f / _fireRate);
    }

    public override void StartFiring(Weapon weapon)
    {
        // O disparo é tratado continuamente no Tick.
    }

    public override void StopFiring(Weapon weapon)
    {
        // Não é necessário interromper um projétil já disparado.
    }

    private void FireProjectile(Weapon weapon)
    {
        WeaponContext context = weapon.Context;

        if (context.ProjectilePool == null || context.FiringPoint == null)
            return;

        context.ProjectilePool.GetProjectile(
            context.FiringPoint.position,
            context.FiringPoint.rotation,
            _projectileSpeed * context.SpeedMultiplier,
            _range,
            _damage,
            context.ShooterVelocity);

        if (_shootClip != null && context.AudioSource != null)
        {
            context.AudioSource.PlayOneShot(_shootClip);
        }
    }
}