using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/Any Of (OR)")]
public class AnyOfCondition : StateCondition
{
    [Tooltip("Verdadeira quando pelo menos uma destas condições for verdadeira.")]
    [SerializeField] private StateCondition[] _conditions;

    public override bool Evaluate(in StateContext context)
    {
        if (_conditions == null)
            return false;

        for (int i = 0; i < _conditions.Length; i++)
        {
            if (_conditions[i] != null && _conditions[i].Evaluate(context))
                return true;
        }

        return false;
    }
}