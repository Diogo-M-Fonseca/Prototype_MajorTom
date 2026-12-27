using System.Collections.Generic;
using UnityEngine;

public class AIGunTrigger : MonoBehaviour
{
    [SerializeField] private WeaponSystem _weapons;
    [SerializeField] private SteeringAgent _agent;

    [Tooltip("Ângulo máximo entre o cano e o ponto de mira para começar a disparar.")]
    [SerializeField, Range(0f, 90f)] private float _coneAngle = 25f;

    [Tooltip("Fração do range da arma a partir da qual deixa de disparar.")]
    [SerializeField, Range(0f, 1f)] private float _rangeFraction = 0.95f;

    [Header("Dificuldade")]
    [Tooltip("Graus que o cano pode rodar para acertar onde o alvo vai estar. Mais = acertam mais (0 = disparam só em frente).")]
    [SerializeField, Range(0f, 45f)] private float _aimCorrection = 10f;

    [Tooltip("Tempo seguido a disparar antes de uma pausa (0 = dispara sempre que puder).")]
    [SerializeField, Min(0f)] private float _burstDuration = 1.5f;

    [Tooltip("Pausa entre rajadas.")]
    [SerializeField, Min(0f)] private float _burstPause = 1f;

    [Tooltip("Tempo que o alvo tem de estar no cone antes de o inimigo começar a disparar.")]
    [SerializeField, Min(0f)] private float _reactionDelay = 0.35f;

    [Tooltip("Liga para ver na consola mensagem de Debug.")]
    [SerializeField] private bool _debug;

    private AIFSM _fsm;
    private float _timeInCone;
    private float _burstTimer;
    private bool _inPause;
    private Vector3 _aimPoint;
    private readonly Dictionary<Transform, Quaternion> _restRotations = new Dictionary<Transform, Quaternion>();

    private void Awake()
    {
        if (_agent == null)
            _agent = GetComponentInParent<SteeringAgent>();

        if (_weapons == null)
            _weapons = GetComponentInParent<WeaponSystem>();

        _fsm = GetComponentInParent<AIFSM>();
    }

    private void Update()
    {
        if (_weapons == null)
            return;

        bool wantsToFire = ShouldFire();
        AimMuzzles(wantsToFire);
        _weapons.SetFiring(ApplyDiscipline(wantsToFire, Time.deltaTime));
    }

    /// <summary>
    /// Roda cada ponto de disparo para o ponto de mira, até ao limite de correção. Sem alvo, volta ao repouso.
    /// </summary>
    private void AimMuzzles(bool hasShot)
    {
        Transform ship = _agent != null ? _agent.transform : transform;

        foreach (WeaponMount mount in _weapons.Mounts)
        {
            Transform muzzle = mount.FiringPoint;

            // Se o ponto de disparo for a própria nave, rodá-lo rodava a nave inteira.
            if (muzzle == ship)
                continue;

            if (!_restRotations.TryGetValue(muzzle, out Quaternion rest))
            {
                rest = muzzle.localRotation;
                _restRotations.Add(muzzle, rest);
            }

            muzzle.localRotation = rest;

            if (!hasShot)
                continue;

            Vector3 wanted = _aimPoint - muzzle.position;
            Vector3 direction = Vector3.RotateTowards(muzzle.forward, wanted.normalized, _aimCorrection * Mathf.Deg2Rad, 0f);
            muzzle.rotation = Quaternion.LookRotation(direction, ship.up);
        }
    }

    // O inimigo não abre fogo no instante em que a mira passa e faz pausas.
    private bool ApplyDiscipline(bool wantsToFire, float dt)
    {
        if (!wantsToFire)
        {
            _timeInCone = 0f;
            _burstTimer = 0f;
            _inPause = false;
            return false;
        }

        _timeInCone += dt;

        if (_timeInCone < _reactionDelay)
            return false;

        if (_burstDuration <= 0f)
            return true;

        _burstTimer += dt;

        if (_inPause)
        {
            if (_burstTimer >= _burstPause)
            {
                _inPause = false;
                _burstTimer = 0f;
            }

            return false;
        }

        if (_burstTimer >= _burstDuration)
        {
            _inPause = true;
            _burstTimer = 0f;
            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        if (_weapons == null)
            return;

        _weapons.SetFiring(false);

        foreach (KeyValuePair<Transform, Quaternion> rest in _restRotations)
        {
            if (rest.Key != null)
                rest.Key.localRotation = rest.Value;
        }
    }

    private bool ShouldFire()
    {
        if (_agent == null || _weapons == null)
            return false;

        // A FSM decide em que estados se pode disparar.
        if (_fsm != null && !_fsm.AllowFire)
            return false;

        Transform target = _agent.TargetTransform;
        if (target == null)
            return false;

        Transform muzzle = _weapons.FiringPoint != null ? _weapons.FiringPoint : transform;
        Vector3 muzzlePos = muzzle.position;
        Vector3 shipForward = _agent.transform.forward;

        Vector3 targetPos = target.position;
        Rigidbody targetRb = target.GetComponentInParent<Rigidbody>();
        Vector3 targetVel = targetRb != null ? targetRb.linearVelocity : Vector3.zero;
        Vector3 shooterVel = _agent.Velocity;

        Vector3 aimPoint = targetPos;
        float projectileSpeed = _weapons.PrimaryProjectileSpeed;

        if (projectileSpeed > 0.01f &&
            LeadSolver.Solve(muzzlePos, targetPos, targetVel, projectileSpeed, shooterVel, true,
                out Vector3 intercept, out _))
        {
            aimPoint = intercept;
        }

        _aimPoint = aimPoint;

        Vector3 toAim = aimPoint - muzzlePos;
        float distance = toAim.magnitude;

        if (distance < 0.01f)
            return false;

        float maxRange = _weapons.PrimaryRange * _rangeFraction;
        if (distance > maxRange)
        {
            if (_debug && Time.frameCount % 60 == 0)
                Debug.Log($"[AIGun:{name}] fora de range ({distance:F0} > {maxRange:F0})");

            return false;
        }

        float angle = Vector3.Angle(shipForward, toAim);
        bool inCone = angle <= _coneAngle;

        if (_debug && Time.frameCount % 60 == 0)
            Debug.Log($"[AIGun:{name}] dist={distance:F0}/{maxRange:F0} angle={angle:F0}/{_coneAngle} inCone={inCone}", this);

        return inCone;
    }
}