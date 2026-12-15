using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Steering/Flank Target")]
public class FlankTargetBehaviour : SteeringBehaviour
{
    [Tooltip("Distância atrás do alvo (no lado oposto ao que ele dispara) a que o inimigo quer chegar.")]
    [SerializeField, Min(1f)] private float _behindDistance = 60f;

    [Tooltip("Desvio lateral do ponto, para o inimigo chegar em arco e não em linha reta.")]
    [SerializeField, Min(0f)] private float _sideOffset = 40f;

    [Tooltip("Quanto contorna o alvo por fora enquanto ainda está na linha de tiro dele (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float _avoidFrontArc = 0.7f;

    public override Vector3 Calculate(in SteeringContext context)
    {
        if (!context.HasTarget)
            return Vector3.zero;

        Vector3 aim = context.TargetForward;

        if (aim.sqrMagnitude < 0.0001f)
        {
            Vector3 direct = context.TargetPosition - context.Position;
            return direct.sqrMagnitude < 0.0001f ? context.Forward : direct.normalized;
        }

        aim.Normalize();

        // Cada inimigo escolhe um lado (pela seed) para não irem todos para o mesmo sítio.
        Vector3 side = Vector3.Cross(aim, Vector3.up);

        if (side.sqrMagnitude < 0.0001f)
            side = Vector3.Cross(aim, Vector3.right);

        side.Normalize();

        if (Mathf.Sin(context.Seed * 12.9898f) < 0f)
            side = -side;

        Vector3 point = context.TargetPosition - aim * _behindDistance + side * _sideOffset;
        Vector3 toPoint = point - context.Position;

        if (toPoint.sqrMagnitude < 0.0001f)
            return context.Forward;

        Vector3 desired = toPoint.normalized;

        // Na frente do alvo (linha de tiro): contorna por fora em vez de atravessar.
        Vector3 fromTarget = context.Position - context.TargetPosition;
        float frontness = fromTarget.sqrMagnitude > 0.0001f ? Vector3.Dot(fromTarget.normalized, aim) : 0f;

        if (frontness > 0f && _avoidFrontArc > 0f)
        {
            Vector3 outward = fromTarget - aim * Vector3.Dot(fromTarget, aim);
            outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : side;
            desired = Vector3.Slerp(desired, outward, frontness * _avoidFrontArc).normalized;
        }

        return desired;
    }
}

