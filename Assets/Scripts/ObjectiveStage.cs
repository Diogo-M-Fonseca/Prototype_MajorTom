using System;
using UnityEngine;

[Serializable]
public class ObjectiveStage
{
    [SerializeField] private string _name = "Fase";
    [SerializeField] private Objective[] _objectives;

    public string Name => _name;
    public Objective[] Objectives => _objectives ?? Array.Empty<Objective>();

    public bool IsComplete
    {
        get
        {
            foreach (Objective objective in Objectives)
            {
                if (objective != null && !objective.IsComplete)
                    return false;
            }

            return true;
        }
    }
}