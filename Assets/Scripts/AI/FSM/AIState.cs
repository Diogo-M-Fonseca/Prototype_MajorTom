using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/AI/State")]
public class AIState : ScriptableObject
{
    [SerializeField] private BehaviourProfile _profile;

    [SerializeField] private float _minDuration = 3f;

    [SerializeField] private float _maxDuration = 6f;

    [SerializeField, Min(0f)] private float _commitTime;

    [SerializeField] private StateTransition[] _transitions;

    [Header("Combate")]
    [Tooltip("Se desligado, a arma não dispara neste estado (ex.: afastar, flanquear, fugir).")]
    [SerializeField] private bool _allowFire = true;

    [Tooltip("Se ligado, o estado ocupa um lugar de ataque no alvo (AttackSlots) enquanto durar.")]
    [SerializeField] private bool _usesAttackSlot;

    [Tooltip("Estado de aviso antes de uma passagem de ataque: ao entrar toca o som e o efeito do AttackTelegraph.")]
    [SerializeField] private bool _isTelegraph;

    public BehaviourProfile Profile => _profile;

    public float CommitTime => _commitTime;

    public StateTransition[] Transitions => _transitions;

    public bool AllowFire => _allowFire;

    public bool UsesAttackSlot => _usesAttackSlot;

    public bool IsTelegraph => _isTelegraph;

    public float RollDuration()
    {
        return _maxDuration > _minDuration ? UnityEngine.Random.Range(_minDuration, _maxDuration) : _minDuration;
    }

}
