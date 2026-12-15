using UnityEngine;

public class EntryRollCondition : StateCondition
{
    [Tooltip("Início do intervalo (inclusivo).")]
    [SerializeField, Range(0f, 1f)] private float _from;

    [Tooltip("Fim do intervalo (exclusivo; 1 inclui o último valor).")]
    [SerializeField, Range(0f, 1f)] private float _to = 0.5f;

    public override bool Evaluate(in StateContext context)
    {
        float roll = context.EntryRoll;
        return roll >= _from && (roll < _to || _to >= 1f);
    }
}
