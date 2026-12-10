using UnityEngine;

public class AIGunTrigger : MonoBehaviour
{
    [SerializeField] private WeaponSystem _weapons;
    [SerializeField] private SteeringAgent _agent;

    [Tooltip("Ângulo máximo entre o cano e o ponto de mira para começar a disparar.")]
    [SerializeField, Range(0f, 90f)] private float _coneAngle = 25f;

    [Tooltip("Fração do range da arma a partir da qual deixa de disparar.")]
    [SerializeField, Range(0f, 1f)] private float _rangeFraction = 0.95f;

    [Tooltip("Liga para ver na consola porque é que o inimigo (não) está a disparar.")]
    [SerializeField] private bool _debug;

    private void Awake()
    {
        if (_agent == null)
            _agent = GetComponentInParent<SteeringAgent>();

        if (_weapons == null)
            _weapons = GetComponentInParent<WeaponSystem>();
    }

    private void Update()
    {
        if (_weapons == null)
            return;

        _weapons.SetFiring(ShouldFire());
    }

    private void OnDisable()
    {
        if (_weapons != null)
            _weapons.SetFiring(false);
    }

    private bool ShouldFire()
    {
        if (_agent == null || _weapons == null)
            return false;

        Transform target = _agent.TargetTransform;
        if (target == null)
            return false;

        Transform muzzle = _weapons.FiringPoint != null ? _weapons.FiringPoint : transform;
        Vector3 muzzlePos = muzzle.position;
        Vector3 muzzleFwd = muzzle.forward;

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

        float angle = Vector3.Angle(muzzleFwd, toAim);
        bool inCone = angle <= _coneAngle;

        if (_debug && Time.frameCount % 60 == 0)
            Debug.Log($"[AIGun:{name}] dist={distance:F0}/{maxRange:F0} angle={angle:F0}/{_coneAngle} inCone={inCone}", this);

        return inCone;
    }
}