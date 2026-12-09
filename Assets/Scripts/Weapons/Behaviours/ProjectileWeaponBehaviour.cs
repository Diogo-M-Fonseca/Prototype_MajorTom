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

    [Tooltip("Velocidade do projétil, em unidades por segundo.")]
    [FormerlySerializedAs("projectileSpeed")]
    [SerializeField, Min(0.1f)] private float _projectileSpeed = 100f;

    [Tooltip("Distância máxima que o projétil percorre.")]
    [FormerlySerializedAs("range")]
    [SerializeField, Min(1f)] private float _range = 500f;

    [Tooltip("Dano por projétil.")]
    [FormerlySerializedAs("damage")]
    [SerializeField, Min(0f)] private float _damage = 10f;

    [Header("Audio Settings")]
    [FormerlySerializedAs("shootClip")]
    [SerializeField] private AudioClip _shootClip;

    private const int MaxShotsPerFrame = 5;

    private float _nextFireTime;

    public override bool FiresProjectiles => true;

    public override void WriteBaseStats(WeaponStats stats)
    {
        stats.Set(WeaponStatKey.FireRate, _fireRate);
        stats.Set(WeaponStatKey.ProjectileSpeed, _projectileSpeed);
        stats.Set(WeaponStatKey.Range, _range);
        stats.Set(WeaponStatKey.Damage, _damage);
    }

    public override void StartFiring(Weapon weapon)
    {
        // O disparo é tratado continuamente no Tick.
    }

    public override void StopFiring(Weapon weapon)
    {
        // Não é preciso interromper um projétil já disparado.
    }

    public override void Tick(Weapon weapon, float deltaTime)
    {
        if (!weapon.IsFiring)
            return;

        float fireRate = weapon.Stats.Get(WeaponStatKey.FireRate);

        if (fireRate <= 0f || Time.time < _nextFireTime)
            return;

        float interval = 1f / fireRate;

        if (Time.time - _nextFireTime > interval)
            _nextFireTime = Time.time;

        int shots = 0;

        while (Time.time >= _nextFireTime && shots < MaxShotsPerFrame)
        {
            if (!weapon.TryConsumeShot())
                return;

            _nextFireTime += interval;
            shots++;

            float lateBy = Time.time - (_nextFireTime - interval);
            Fire(weapon, lateBy);
        }

        if (Time.time >= _nextFireTime)
            _nextFireTime = Time.time + interval;
    }

    private void Fire(Weapon weapon, float lateBy)
    {
        WeaponSystem system = weapon.Owner;
        Transform muzzle = weapon.Mount.FiringPoint;

        if (system.ProjectilePool == null || muzzle == null)
            return;

        float speed = weapon.Stats.Get(WeaponStatKey.ProjectileSpeed) * system.SpeedMultiplier;
        float range = weapon.Stats.Get(WeaponStatKey.Range);
        Vector3 position = muzzle.position;

        if (lateBy > 0f)
        {
            float advance = Mathf.Min(speed * lateBy, range);
            position += muzzle.forward * advance;
            range -= advance;
        }

        system.ProjectilePool.GetProjectile(
            position,
            muzzle.rotation,
            speed,
            range,
            weapon.Stats.Get(WeaponStatKey.Damage),
            system.ShooterVelocity);

        if (_shootClip != null && system.AudioSource != null)
            system.AudioSource.PlayOneShot(_shootClip);

        weapon.Mount.PlayShotFeedback();
    }
}