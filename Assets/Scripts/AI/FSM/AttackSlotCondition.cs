using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Conditions/Attack Slot Free")]
public class AttackSlotCondition : StateCondition
{
    public override bool Evaluate(in StateContext context)
    {
        return context.AttackSlotFree;
    }
}
