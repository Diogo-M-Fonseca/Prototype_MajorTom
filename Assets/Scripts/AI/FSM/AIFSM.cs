using UnityEngine;

[RequireComponent(typeof(SteeringAgent))]
public class AIFSM : MonoBehaviour
{
    [SerializeField] private AIState _initialState;

    [SerializeField] private EnemyHealth _health;

    [SerializeField, Min(1f)] private float _maxTimeAwayFromInitial = 15f;

    [SerializeField, Min(1f)] private float _combatRange = 300f;


    private SteeringAgent _agent;

    private BehaviourProfile _baseProfile;

    private AIState _current;

    private float _elapsed;

    private float _duration;

    private float _timeAway;

    private float _lastDamageTime = float.NegativeInfinity;

    private readonly TargetAim _targetAim = new();

    private AttackSlots _slots;

    private Transform _slotsTarget;

    private bool _holdsSlot;

    private float _entryRoll;

    private Transform _bodyTarget;

    private Rigidbody _targetBody;

    [Tooltip("Mostra no Scene view o estado atual por cima do inimigo (útil para afinar).")]
    [SerializeField] private bool _debugLabel;


    public AIState Current => _current;

    /// <summary>
    /// Disparado sempre que o inimigo entra num estado.
    /// </summary>
    public event System.Action<AIState> OnStateChanged;

    /// <summary>
    /// O estado atual deixa a arma disparar.
    /// </summary>
    public bool AllowFire => _current == null || _current.AllowFire;

    private void Awake()
    {
        _agent = GetComponent<SteeringAgent>();

        _baseProfile = _agent.Behaviour;

        if (_health == null)
        {
            _health = GetComponent<EnemyHealth>();
        }
    }

    private void OnEnable()
    {
        if (_health != null)
            _health.OnDamaged += HandleDamaged;

        Enter(_initialState);
    }

    private void OnDisable()
    {
        ReleaseSlot();

        if (_health != null)
            _health.OnDamaged -= HandleDamaged;
    }

    private AttackSlots GetSlots(Transform target)
    {
        if (target != _slotsTarget)
        {
            ReleaseSlot();
            _slotsTarget = target;
            _slots = target != null ? target.GetComponentInParent<AttackSlots>() : null;
        }

        return _slots;
    }

    private float GetTargetSpeed(Transform target)
    {
        if (target == null)
            return 0f;

        if (target != _bodyTarget)
        {
            _bodyTarget = target;
            _targetBody = target.GetComponentInParent<Rigidbody>();
        }

        return _targetBody != null ? _targetBody.linearVelocity.magnitude : 0f;
    }

    private void AcquireSlot()
    {
        AttackSlots slots = GetSlots(_agent.TargetTransform);

        if (slots != null)
            _holdsSlot = slots.TryAcquire(this);
    }

    private void ReleaseSlot()
    {
        if (_holdsSlot && _slots != null)
            _slots.Release(this);

        _holdsSlot = false;
    }

    private void HandleDamaged()
    {
        _lastDamageTime = Time.time;
    }

    private void Update()
    {
        if (_current == null)
        {
            return;
        }

        float dt = Time.deltaTime;
        _elapsed += dt;

        if (_current != _initialState)
        {
            Transform target = _agent.TargetTransform;
            bool targetNear = target != null &&
                (target.position - transform.position).sqrMagnitude < _combatRange * _combatRange;
            if (targetNear)
                _timeAway = 0f;
            else
                _timeAway += dt;

            if (_initialState != null && _timeAway > _maxTimeAwayFromInitial)
            {
                Enter(_initialState);
                return;
            }
        }

        if (_elapsed < _current.CommitTime)
        {
            return;
        }

        StateTransition[] transitions = _current.Transitions;

        if (transitions == null || transitions.Length == 0)
        {
            return;
        }

        StateContext context = BuildContext(dt);

        for (int i = 0; i < transitions.Length; i++)
        {
            StateTransition transition = transitions[i];

            if (transition.Next == null || transition.Condition == null)
                continue;

            if (!transition.Condition.Evaluate(context))
                continue;

            Enter(transition.Next);
            return;
        }
    }

    private void Enter(AIState state)
    {
        ReleaseSlot();

        _current = state;
        _elapsed = 0f;

        if (state == _initialState)
            _timeAway = 0f;

        if (state == null)
            return;

        _duration = state.RollDuration();
        _entryRoll = Random.value;

        if (state.UsesAttackSlot)
            AcquireSlot();

        BehaviourProfile profile = state.Profile != null ? state.Profile : _baseProfile;
        if (profile != null)
            _agent.SetBehaviour(profile);

        OnStateChanged?.Invoke(state);
    }

    private StateContext BuildContext(float dt)
    {
        Transform target = _agent.TargetTransform;

        bool hasTarget = target != null;
        float distance = 0f;
        float angle = 0f;
        float aimedAt = 180f;

        if (hasTarget)
        {
            Vector3 toTarget = target.position - transform.position;
            distance = toTarget.magnitude;

            if (distance > 0.0001f)
            {
                angle = Vector3.Angle(transform.forward, toTarget);

                Vector3 aim = _targetAim.Get(target);
                if (aim.sqrMagnitude > 0.0001f)
                    aimedAt = Vector3.Angle(aim, -toTarget);
            }
        }

        float health = _health != null ? _health.HealthFraction : 1f;
        float sinceDamaged = Time.time - _lastDamageTime;

        AttackSlots slots = GetSlots(target);
        bool slotFree = slots == null || slots.HasFree(this);

        return new StateContext(_elapsed, _duration, dt, Random.value, hasTarget, distance, angle, health,
            aimedAt, sinceDamaged, slotFree, _entryRoll, GetTargetSpeed(target));
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!_debugLabel || _current == null)
            return;

        Transform labelTarget = _agent != null ? _agent.TargetTransform : null;
        string distance = labelTarget != null ? $"{Vector3.Distance(transform.position, labelTarget.position):0} m" : "sem alvo";
        int transitionCount = _current.Transitions != null ? _current.Transitions.Length : 0;

        string label = _current.name + (_current.AllowFire ? string.Empty : "  (sem tiro)") + (_holdsSlot ? "  [ataque]" : string.Empty) +
                       $"\ndistancia ao alvo: {distance}  |  transicoes: {transitionCount}  |  {_elapsed:0.0}s (min {_current.CommitTime:0.0}s)";
        // Em Play, mostra o resultado de cada transicao do estado atual (V = verdadeira, F = falsa).
        if (Application.isPlaying && _current.Transitions != null)
        {
            StateContext context = BuildContext(0f);

            foreach (StateTransition transition in _current.Transitions)
            {
                if (transition.Condition == null || transition.Next == null)
                {
                    label += "\n  ?  transicao incompleta (condicao ou destino vazio)";
                    continue;
                }

                label += $"\n  {(transition.Condition.Evaluate(context) ? "V" : "F")}  {transition.Condition.name} -> {transition.Next.name}";
            }
        }

        UnityEditor.Handles.Label(transform.position + Vector3.up * 4f, label);
    }
#endif
}