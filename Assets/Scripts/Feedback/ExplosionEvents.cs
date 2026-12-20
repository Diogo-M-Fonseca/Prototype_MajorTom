using System;
using UnityEngine;

public static class ExplosionEvents
{
    /// <summary>
    /// Posição da explosão e a sua força (1 = explosão normal).
    /// </summary>
    public static event Action<Vector3, float> OnExplosion;

    public static void Raise(Vector3 position, float power = 1f)
    {
        OnExplosion?.Invoke(position, power);
    }
}