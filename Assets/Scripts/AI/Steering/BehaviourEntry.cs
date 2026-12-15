using System;
using UnityEngine;

[Serializable]
public class BehaviourEntry
{
    [SerializeField] private SteeringBehaviour _behaviour;
    [SerializeField] private float _weight;
    public SteeringBehaviour Behaviour => _behaviour;
    public float Weight => _weight;
}
