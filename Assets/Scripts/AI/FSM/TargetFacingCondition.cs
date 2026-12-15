using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/Target Facing")]
public class TargetFacingCondition : StateCondition
{
    [Tooltip("Below = o alvo está virado para mim (estou na frente dele). Above = estou atrás do alvo.")]
    [SerializeField] private ComparisonMode _mode = ComparisonMode.Above;

    [Tooltip("Ângulo entre a direção de tiro do alvo e a linha alvo até inimigo. 180 = mesmo atrás, 0 = mesmo à frente.")]
    [SerializeField, Range(0f, 180f)] private float _angle = 110f;

    public override bool Evaluate(in StateContext context)
    {
        return context.HasTarget && Compare(context.AimedAtAngle, _mode, _angle);
    }
}
