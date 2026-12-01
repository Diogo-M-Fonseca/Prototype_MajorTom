using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Steering/Avoid Obstacles")]
public class AvoidObstaclesBehaviour : SteeringBehaviour
{
    [SerializeField] private LayerMask _obstacleMask;
    [SerializeField] private float _distance = 30f;
    [SerializeField] private float _radius = 2f;

    public override Vector3 Calculate(in SteeringContext context)
    {
        if (!Physics.SphereCast(context.Position, _radius, context.Forward, out RaycastHit hit,
                _distance, _obstacleMask, QueryTriggerInteraction.Ignore))
            return Vector3.zero;

        float urgency = 1f - hit.distance / _distance;

        Vector3 away = context.Position - hit.collider.bounds.center;
        Vector3 side = Vector3.ProjectOnPlane(away, context.Forward);

        if (side.sqrMagnitude < 0.01f)
            side = Vector3.Cross(context.Forward, Vector3.up);
        if (side.sqrMagnitude < 0.01f)
            side = Vector3.Cross(context.Forward, Vector3.right);

        return side.normalized * urgency;
    }
}
