using UnityEngine;

[RequireComponent(typeof(ShipMovementVelocity))]
public class SteeringAgent : MonoBehaviour
{
    [SerializeField] private BehaviourProfile _behaviour;
    [SerializeField] private Transform _target;
    [SerializeField] private Flock _flock;

    [Header("Distância ao alvo")]
    [Tooltip("Liga para abrandar perto do alvo (comportamento antigo).")]
    [SerializeField] private bool _slowNearTarget = true;
    [Tooltip("Abaixo desta distância o inimigo abranda.")]
    [SerializeField, Min(1f)] private float _slowRadius = 40f;
    [Tooltip("Mínimo de throttle perto do alvo (0 = pode parar, 1 = nunca abranda).")]
    [SerializeField, Range(0f, 1f)] private float _minThrottleNearTarget = 0.5f;

    [Header("Depuração")]
    [Tooltip("Mostra na Scene view o perfil, o throttle e a direção desejada deste inimigo.")]
    [SerializeField] private bool _debugInfo;

    private readonly TargetTracker _tracker = new();
    private ShipMovementVelocity _movement;
    private WeaponSystem _weapons;
    private Vector3 _desiredDirection;
    private float _throttle;
    private float _seed;

    public BehaviourProfile Behaviour => _behaviour;
    public Vector3 Position => transform.position;
    public Vector3 Velocity => _movement.Velocity;

    public Transform TargetTransform => _target != null ? _target : (_flock != null ? _flock.Target : null);

    private void Awake()
    {
        _movement = GetComponent<ShipMovementVelocity>();

        if (!TryGetComponent(out _weapons))
            _weapons = GetComponentInChildren<WeaponSystem>();

        _seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        if (_flock != null) _flock.Register(this);
    }

    private void OnDisable()
    {
        if (_flock != null) _flock.Unregister(this);
    }

    private void FixedUpdate()
    {
        if (_flock != null) return;

        float dt = Time.fixedDeltaTime;
        Think(default, default, dt);
        Act(dt);
    }

    public void SetTarget(Transform newTarget) => _target = newTarget;

    public void SetBehaviour(BehaviourProfile profile) => _behaviour = profile;

    public void JoinFlock(Flock newFlock)
    {
        if (_flock != null) _flock.Unregister(this);
        _flock = newFlock;
        _flock.Register(this);
    }

    public void LeaveFlock()
    {
        if (_flock == null) return;
        _flock.Unregister(this);
        _flock = null;
    }

    public void Think(Neighbourhood neighbourhood, TargetInfo flockTarget, float dt)
    {
        // Sem perfil de comportamento ou sem perfil de movimento: não há nada a decidir.
        if (_behaviour == null || _movement.Profile == null)
        {
            _desiredDirection = Vector3.zero;
            _throttle = 0f;
            return;
        }

        TargetInfo own = _tracker.Sample(_target, dt);
        TargetInfo target = own.HasTarget ? own : flockTarget;

        SteeringContext context = new SteeringContext(Position, transform.forward, _movement.Profile.MaxSpeed,
            neighbourhood, target.HasTarget, target.Position, target.Velocity, _seed,
            target.Forward, Velocity, _weapons != null ? _weapons.PrimaryProjectileSpeed : 0f);

        Vector3 sum = transform.forward;
        BehaviourEntry[] entries = _behaviour.Entries;

        // Um perfil sem lista não decide nada em vez de rebentar.
        if (entries == null)
        {
            _desiredDirection = Vector3.zero;
            _throttle = 0f;
            return;
        }

        foreach (BehaviourEntry entry in entries)
        {
            if (entry == null || entry.Behaviour == null)
                continue;

            sum += entry.Behaviour.Calculate(context) * entry.Weight;
        }

        _desiredDirection = sum;
        _throttle = sum.sqrMagnitude > 0.0001f ? Vector3.Dot(transform.forward, sum.normalized) : 0f;

        if (target.HasTarget && Mathf.Abs(_throttle) < 0.1f)
            _throttle = 0.1f;

        if (_slowNearTarget && target.HasTarget)
        {
            float dist = Vector3.Distance(Position, target.Position);
            float slow = Mathf.InverseLerp(_slowRadius * 0.5f, _slowRadius, dist);
            slow = Mathf.Max(slow, _minThrottleNearTarget);
            _throttle *= slow;
        }

        // O perfil do estado tem a última palavra na velocidade (dash a afastar, abrandar a avisar).
        _throttle = Mathf.Clamp(Mathf.Max(_throttle, 0f), _behaviour.ThrottleMin, _behaviour.ThrottleMax);
    }

    public void Act(float dt) => _movement.Steer(_desiredDirection, _throttle, dt);

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!_debugInfo)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + _desiredDirection.normalized * 20f);

        string profile = _behaviour != null ? _behaviour.name : "SEM PERFIL";
        int entries = _behaviour != null && _behaviour.Entries != null ? _behaviour.Entries.Length : 0;
        string movement = _movement != null && _movement.Profile != null ? "ok" : "SEM MOVEMENT PROFILE";

        UnityEditor.Handles.Label(transform.position + Vector3.up * 6f,
            $"perfil: {profile} ({entries} comportamentos)\nthrottle: {_throttle:0.00}\nmovimento: {movement}\nalvo: {(TargetTransform != null ? TargetTransform.name : "nenhum")}");
    }
#endif
}