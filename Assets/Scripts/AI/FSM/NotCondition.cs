using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/Not")]
public class NotCondition : StateCondition
{
    [Tooltip("Verdadeira quando esta condição for falsa.")]
    [SerializeField] private StateCondition _condition;

    public override bool Evaluate(in StateContext context)
    {
        return _condition != null && !_condition.Evaluate(context);
    }
}
