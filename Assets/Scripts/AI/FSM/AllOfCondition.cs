using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/All Of (AND)")]
public class AllOfCondition : StateCondition
{
    [Tooltip("Verdadeira só quando todas estas condições forem verdadeiras.")]
    [SerializeField] private StateCondition[] _conditions;

    public override bool Evaluate(in StateContext context)
    {
        if (_conditions == null || _conditions.Length == 0)
            return false;

        for (int i = 0; i < _conditions.Length; i++)
        {
            if (_conditions[i] != null && !_conditions[i].Evaluate(context))
                return false;
        }

        return true;
    }
}
