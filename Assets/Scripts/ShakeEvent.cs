using System;

public static class ShakeEvents
{
    /// <summary>
    /// Trauma pedido (0 a 1).
    /// </summary>
    public static event Action<float> OnShake;

    /// <summary>
    /// Pede um abanão. 0 a 1: 0.2 leve, 0.5 médio, 0.9 forte.
    /// </summary>
    public static void Raise(float trauma)
    {
        if (trauma > 0f)
            OnShake?.Invoke(trauma);
    }
}