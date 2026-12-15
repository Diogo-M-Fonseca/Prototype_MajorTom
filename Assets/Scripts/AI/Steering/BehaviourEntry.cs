using System;
using UnityEngine;
using UnityEngine.Serialization;
public class BehaviourEntry
{
    [Tooltip("Comportamento de steering (asset).")]
    [SerializeField] private SteeringBehaviour _behaviour;

    [Tooltip("Peso deste comportamento na soma final do perfil.")]
    [SerializeField] private float _weight;

    public SteeringBehaviour Behaviour => _behaviour;
    public float Weight => _weight;
}
