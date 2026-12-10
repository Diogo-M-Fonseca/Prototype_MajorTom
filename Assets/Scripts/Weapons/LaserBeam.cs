using UnityEngine;

public class LaserBeam : MonoBehaviour
{
    [Header("Laser Settings")]
    [Tooltip("Layers que o feixe atinge. O dano e o alcance vêm da arma (LaserWeaponBehaviour).")]
    [SerializeField] private LayerMask _hitMask = ~0;

    [Header("Visual")]
    [SerializeField] private LineRenderer _laserLine;

    private Transform _firingPoint;
    private bool _isActive;
    private float _range;
    private float _damagePerSecond;

    private void Awake()
    {
        if (_laserLine == null)
        {
            Debug.LogError("LaserBeam: LineRenderer não configurado.", this);
            return;
        }

        _laserLine.useWorldSpace = true;
        _laserLine.positionCount = 2;
        _laserLine.enabled = false;
    }

    private void Update()
    {
        if (!_isActive || _firingPoint == null || _laserLine == null)
            return;

        UpdateBeam();
    }

    public void StartBeam(Transform origin, float damagePerSecond, float range)
    {
        if (origin == null || _laserLine == null)
            return;

        _firingPoint = origin;
        _damagePerSecond = damagePerSecond;
        _range = range;
        _isActive = true;
        _laserLine.enabled = true;
    }

    public void StopBeam()
    {
        _isActive = false;
        _firingPoint = null;

        if (_laserLine != null)
            _laserLine.enabled = false;
    }

    private void UpdateBeam()
    {
        Vector3 origin = _firingPoint.position;
        Vector3 direction = _firingPoint.forward;

        Vector3 endPosition = origin + direction * _range;

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            _range,
            _hitMask,
            QueryTriggerInteraction.Ignore))
        {
            endPosition = hit.point;

            IDamageable damageable =
                hit.collider.GetComponentInParent<IDamageable>();

            if (damageable != null)
            {
                damageable.TakeDamage(_damagePerSecond * Time.deltaTime);
            }
        }

        _laserLine.SetPosition(0, origin);
        _laserLine.SetPosition(1, endPosition);
    }
}