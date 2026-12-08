using System;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New Projectile Weapon", menuName = "Game/Weapons/Behaviours/Projectile Weapon Behaviour")]
public class ProjectileWeaponBehaviour : WeaponBehaviour
{
    [Header("Projectile Settings")]
    [Tooltip("Disparos por segundo.")]
    [FormerlySerializedAs("fireRate")]
    [SerializeField, Min(0.1f)] private float _fireRate = 10f;

    [Tooltip("Velocidade do projétil em unidades por segundo.")]
    [FormerlySerializedAs("projectileSpeed")]
    [SerializeField, Min(0.1f)] private float _projectileSpeed = 100f;

    [Tooltip("Distância máxima que o projétil percorre antes de desaparecer.")]
    [FormerlySerializedAs("range")]
    [SerializeField, Min(1f)] private float _range = 500f;

    [Tooltip("Dano causado por projétil.")]
    [FormerlySerializedAs("damage")]
    [SerializeField, Min(0f)] private float _damage = 10f;

    [Header("Audio Settings")]
    [Tooltip("Som tocado a cada disparo.")]
    [FormerlySerializedAs("shootClip")]
    [SerializeField] private AudioClip _shootClip;

    /// <summary>
    /// Velocidade do projétil.
    /// </summary>
    public float ProjectileSpeed => _projectileSpeed;

    /// <summary>
    /// Alcance máximo do projétil.
    /// </summary>
    public float Range => _range;

    /// <summary>
    /// Dispara um projétil quando a arma está a disparar e fora do tempo de recarga.
    /// </summary>
    public override void Tick(Weapon weapon, float deltaTime)
    {
        if (!weapon.IsFiring || !weapon.CanFire)
            return;

        FireProjectile(weapon);
        weapon.StartFireCooldown(1f / _fireRate);
    }

    /// <summary>
    /// Sem efeito: o disparo é tratado continuamente no <see cref="Tick"/>.
    /// </summary>
    public override void StartFiring(Weapon weapon)
    {
        // O disparo é tratado continuamente no Tick.
    }

    /// <summary>
    /// Sem efeito: não é necessário interromper um projétil já disparado.
    /// </summary>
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