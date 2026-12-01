using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Steering/Pursue Target")]
public class PursueTargetBehaviour : SteeringBehaviour
{
    [SerializeField] private float _leadFactor = 1f;

    [Tooltip("0 = desligado. Abaixo desta distância o inimigo vira-se progressivamente para fora.")]
    [SerializeField, Min(0f)] private float _keepDistance = 0f;

    [SerializeField, Min(1f)] private float _keepRange = 30f;

    public override Vector3 Calculate(in SteeringContext context)
    {
        if (!context.HasTarget) return Vector3.zero;

        Vector3 toTarget = context.TargetPosition - context.Position;
        float distance = toTarget.magnitude;
        float time = distance / Mathf.Max(context.MaxSpeed, 0.01f) * _leadFactor;
        Vector3 predicted = context.TargetPosition + context.TargetVelocity * time;
        Vector3 toPredicted = (predicted - context.Position).normalized;

        if (_keepDistance <= 0f || distance >= _keepDistance)
            return toPredicted;

        float t = Mathf.Clamp01((_keepDistance - distance) / _keepRange);
        Vector3 away = -toTarget / Mathf.Max(distance, 0.01f);
        return Vector3.Slerp(toPredicted, away, t).normalized;
    }

}
