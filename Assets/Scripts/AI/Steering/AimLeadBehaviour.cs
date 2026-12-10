using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Steering/Aim Lead")]
public class AimLeadBehaviour : SteeringBehaviour
{
    [Tooltip("0 = desligado. Abaixo desta distância deixa de puxar para o alvo.")]
    [SerializeField, Min(0f)] private float _minDistance = 0f;

    public override Vector3 Calculate(in SteeringContext context)
    {
        if (!context.HasTarget) return Vector3.zero;

        Vector3 direct = context.TargetPosition - context.Position;
        if (direct.sqrMagnitude < 0.0001f) return Vector3.zero;

        if (_minDistance > 0f && direct.sqrMagnitude < _minDistance * _minDistance)
            return Vector3.zero;

        if (context.ProjectileSpeed > 0.01f &&
            LeadSolver.Solve(context.Position, context.TargetPosition, context.TargetVelocity,
                context.ProjectileSpeed, context.Velocity, true, out Vector3 intercept, out _))
        {
            Vector3 lead = intercept - context.Position;
            if (lead.sqrMagnitude > 0.0001f)
                return lead.normalized;
        }

        return direct.normalized;
    }
}