using UnityEngine;

public readonly struct StateContext
{
    public float TimeInState { get; }

    public float StateDuration { get; }

    public float DeltaTime { get; }

    public float Roll { get; }

    public bool HasTarget { get; }

    public float DistanceToTarget { get; }

    public float AngleToTarget { get; }

    public float HealthFraction { get; }

    public float AimedAtAngle { get; }

    public float SecondsSinceDamaged { get; }

    /// <summary>
    /// Há lugar para atacar o alvo (AttackSlots). Verdadeiro se o alvo não limita atacantes.
    /// </summary>
    public bool AttackSlotFree { get; }

    /// <summary>
    /// Número sorteado (0 a 1) quando o inimigo entrou neste estado. Serve para escolhas ao acaso com pesos.
    /// </summary>
    public float EntryRoll { get; }

    /// <summary>
    /// Velocidade do alvo em m/s.
    /// </summary>
    public float TargetSpeed { get; }

    public StateContext(float timeInState, float stateDuration, float deltaTime, float roll, bool hasTarget, float distanceToTarget, float angleToTarget, float healthFraction,
        float aimedAtAngle = 180f, float secondsSinceDamaged = float.PositiveInfinity, bool attackSlotFree = true,
        float entryRoll = 0f, float targetSpeed = 0f)
    {
        TimeInState = timeInState;
        StateDuration = stateDuration;
        DeltaTime = deltaTime;
        Roll = roll;
        HasTarget = hasTarget;
        DistanceToTarget = distanceToTarget;
        AngleToTarget = angleToTarget;
        HealthFraction = healthFraction;
        AimedAtAngle = aimedAtAngle;
        SecondsSinceDamaged = secondsSinceDamaged;
        AttackSlotFree = attackSlotFree;
        EntryRoll = entryRoll;
        TargetSpeed = targetSpeed;
    }
}