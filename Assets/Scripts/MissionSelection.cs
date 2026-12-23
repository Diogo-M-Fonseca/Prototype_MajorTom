using System;
using UnityEngine;

public static class MissionSelection
{
    /// <summary>
    /// Missão escolhida. Null se ainda não foi escolhida nenhuma.
    /// </summary>
    public static MissionData Current { get; private set; }

    /// <summary>
    /// Disparado quando a escolha muda (null = limpa).
    /// </summary>
    public static event Action<MissionData> OnSelectionChanged;

    public static void Select(MissionData mission)
    {
        Current = mission;
        OnSelectionChanged?.Invoke(Current);
    }

    public static void Clear()
    {
        Select(null);
    }

    // Garante um arranque limpo mesmo com o "Enter Play Mode" sem recarregar o domínio.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Current = null;
        OnSelectionChanged = null;
    }
}
