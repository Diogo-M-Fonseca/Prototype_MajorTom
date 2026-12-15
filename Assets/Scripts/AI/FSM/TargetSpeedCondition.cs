using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/Target Speed")]
public class TargetSpeedCondition : StateCondition
{
    [Tooltip("Below = o alvo está lento ou parado. Above = o alvo está rápido.")]
    [SerializeField] private ComparisonMode _mode = ComparisonMode.Below;

    [Tooltip("Velocidade do alvo em m/s.")]
    [SerializeField, Min(0f)] private float _speed = 8f;

    public override bool Evaluate(in StateContext context)
    {
        return context.HasTarget && Compare(context.TargetSpeed, _mode, _speed);
    }
}
