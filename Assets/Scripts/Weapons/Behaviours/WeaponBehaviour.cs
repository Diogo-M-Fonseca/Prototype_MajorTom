using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    /// <summary>
    /// Verdadeiro se dispara projéteis com velocidade e alcance (usado pela mira e pela IA).
    /// </summary>
    public virtual bool FiresProjectiles => false;

    /// <summary>
    /// Escreve os valores base nos stats da arma, antes dos modificadores.
    /// </summary>
    public virtual void WriteBaseStats(WeaponStats stats) { }

    public virtual void Initialize(Weapon weapon) { }

    public abstract void StartFiring(Weapon weapon);
    public abstract void StopFiring(Weapon weapon);
    public abstract void Tick(Weapon weapon, float deltaTime);

    public virtual void OnEquipped(Weapon weapon) { }
    public virtual void OnUnequipped(Weapon weapon) { }

    public WeaponBehaviour CreateRuntime()
    {
        WeaponBehaviour runtime = Instantiate(this);
        runtime.name = name;
        runtime.hideFlags = HideFlags.DontSave;
        return runtime;
    }
}