using System;
using UnityEngine;

public interface ISaveParticipant
{
    /// <summary>
    /// Avisa que o estado mudou e deve ser gravado.
    /// </summary>
    event Action OnChanged;

    /// <summary>
    /// Escreve o estado atual dentro do SaveData.
    /// </summary>
    void Capture(SaveData data);

    /// <summary>
    /// Repõe o estado a partir do SaveData (só chamado se existir save).
    /// </summary>
    void Restore(SaveData data);
}