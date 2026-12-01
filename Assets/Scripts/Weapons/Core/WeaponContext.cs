using System;
using UnityEngine;

public class WeaponContext
{
    public Transform FiringPoint { get; }
    public MonoBehaviour CoroutineRunner { get; }
    public ProjectilePool ProjectilePool { get; }
    public AudioSource AudioSource { get; }
    public LaserBeam LaserBeam { get; }

    private readonly Action<bool> _setMovementLocked;
    private readonly Action<float, float> _setMovementLimit;
    private readonly Func<Vector3> _getShooterVelocity;
    private readonly Func<float> _getSpeedMultiplier;

    public Vector3 ShooterVelocity => _getShooterVelocity != null ? _getShooterVelocity() : Vector3.zero;
    public float SpeedMultiplier => _getSpeedMultiplier != null ? _getSpeedMultiplier() : 1f;

    public WeaponContext(Transform firingPoint, MonoBehaviour coroutineRunner, ProjectilePool projectilePool, AudioSource audioSource, LaserBeam laserBeam, Action<bool> setMovementLocked,
        Func<Vector3> getShooterVelocity = null, Func<float> getSpeedMultiplier = null,
        Action<float, float> setMovementLimit = null)
    {
        _setMovementLimit = setMovementLimit;
        _getShooterVelocity = getShooterVelocity;
        _getSpeedMultiplier = getSpeedMultiplier;
        FiringPoint = firingPoint;
        CoroutineRunner = coroutineRunner;
        ProjectilePool = projectilePool;
        AudioSource = audioSource;
        LaserBeam = laserBeam;
        _setMovementLocked = setMovementLocked;
    }

    public void SetMovementLimit(float speedFraction, float turnScale)
    {
        _setMovementLimit?.Invoke(speedFraction, turnScale);
    }

    public void SetMovementLocked(bool locked)
    {
        _setMovementLocked?.Invoke(locked);
    }
}