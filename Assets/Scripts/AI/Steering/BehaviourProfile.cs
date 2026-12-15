using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/Behaviour Profile")]
public class BehaviourProfile : ScriptableObject
{
    [SerializeField] private float _neighbourRadius = 40f;
    [SerializeField] private float _separationRadius = 12f;
    [SerializeField] private BehaviourEntry[] _entries;

    [Header("Velocidade")]
    [Tooltip("Throttle mínimo neste perfil (1 = vai sempre à velocidade máxima, útil para um 'dash').")]
    [SerializeField, Range(0f, 1f)] private float _throttleMin;

    [Tooltip("Throttle máximo neste perfil (valores baixos fazem o inimigo abrandar, ex.: aviso ou espera).")]
    [SerializeField, Range(0f, 1f)] private float _throttleMax = 1f;

    public float NeighbourRadius => _neighbourRadius;
    public float SeparationRadius => _separationRadius;
    public BehaviourEntry[] Entries => _entries;
    public float ThrottleMin => _throttleMin;
    public float ThrottleMax => Mathf.Max(_throttleMin, _throttleMax);
}
