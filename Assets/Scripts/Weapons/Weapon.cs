using System.Collections.Generic;
using UnityEngine;


public class Weapon
{
    private readonly WeaponBehaviour _behaviour;
    private bool _triggerHeld;

    public WeaponData Data { get; }
    public WeaponMount Mount { get; }
    public WeaponSystem Owner { get; }
    public WeaponStats Stats { get; }

    /// <summary>
    /// Limitador desta arma, ou null se não tiver.
    /// </summary>
    public WeaponLimiter Limiter { get; }

    /// <summary>
    /// Cópia em runtime do comportamento (para leitura de estado, ex.: carga do laser).
    /// </summary>
    public WeaponBehaviour Behaviour => _behaviour;

    /// <summary>
    /// Verdadeiro enquanto a arma está efetivamente a disparar (gatilho premido e limitador a permitir).
    /// </summary>
    public bool IsFiring { get; private set; }

    public Weapon(WeaponData data, WeaponMount mount, WeaponSystem system, IReadOnlyList<WeaponModifier> modifiers)
    {
        Data = data;
        Mount = mount;
        Owner = system;
        Stats = new WeaponStats();

        _behaviour = data.WeaponBehaviour.CreateRuntime();
        _behaviour.WriteBaseStats(Stats);

        if (data.Limiter != null)
        {
            Limiter = data.Limiter.CreateRuntime();
            Limiter.WriteBaseStats(Stats);
        }

        Stats.Apply(modifiers);

        _behaviour.Initialize(this);
        Limiter?.Initialize(this);
    }

    /// <summary>
    /// Define se o gatilho está premido. O disparo efetivo é decidido no Tick.
    /// </summary>
    public void SetTrigger(bool held)
    {
        _triggerHeld = held;
    }

    public void Tick(float deltaTime)
    {
        Limiter?.Tick(deltaTime, IsFiring);

        bool shouldFire = _triggerHeld && (Limiter == null || Limiter.CanFire);

        if (shouldFire && !IsFiring)
        {
            IsFiring = true;
            _behaviour.StartFiring(this);
        }
        else if (!shouldFire && IsFiring)
        {
            IsFiring = false;
            _behaviour.StopFiring(this);
        }

        _behaviour.Tick(this, deltaTime);
    }

    /// <summary>
    /// Pede um disparo ao limitador. Falso se a arma não pode disparar agora.
    /// </summary>
    public bool TryConsumeShot()
    {
        if (Limiter == null)
            return true;

        if (!Limiter.CanFire)
            return false;

        Limiter.OnShot();
        return true;
    }

    public void Reload()
    {
        Limiter?.Reload();
    }

    public void Equip()
    {
        _behaviour.OnEquipped(this);
    }

    public void Unequip()
    {
        _triggerHeld = false;

        if (IsFiring)
        {
            IsFiring = false;
            _behaviour.StopFiring(this);
        }

        _behaviour.OnUnequipped(this);
    }

    /// <summary>
    /// Liberta as cópias em runtime. A arma não pode ser usada depois disto.
    /// </summary>
    public void Dispose()
    {
        Unequip();

        if (_behaviour != null)
            Object.Destroy(_behaviour);

        if (Limiter != null)
            Object.Destroy(Limiter);
    }
}
