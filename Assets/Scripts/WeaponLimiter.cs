using UnityEngine;

public abstract class WeaponLimiter : ScriptableObject
{
    /// <summary>
    /// Verdadeiro se a arma pode disparar agora.
    /// </summary>
    public abstract bool CanFire { get; }

    /// <summary>
    /// 0 a 1 para o HUD (calor, ou munição restante).
    /// </summary>
    public abstract float Fraction { get; }

    /// <summary>
    /// Escreve os valores base nos stats da arma, antes dos modificadores.
    /// </summary>
    public virtual void WriteBaseStats(WeaponStats stats) { }

    public virtual void Initialize(Weapon weapon) { }

    public virtual void Tick(float deltaTime, bool isFiring) { }

    /// <summary>
    /// Chamado por cada disparo efetivamente feito.
    /// </summary>
    public virtual void OnShot() { }

    public virtual void Reload() { }

    public WeaponLimiter CreateRuntime()
    {
        WeaponLimiter runtime = Instantiate(this);
        runtime.name = name;
        runtime.hideFlags = HideFlags.DontSave;
        return runtime;
    }
}