using UnityEngine;
using UnityEngine.Serialization;

public class GunAimer : MonoBehaviour
{
    [SerializeField] private SpaceshipController _ship;

    [SerializeField, Range(0f, 89f)] private float _maxTraverseAngle;

    [SerializeField, Min(0f)] private float _turnSpeed = 150f;

    [SerializeField, Min(0f)] private float _convergeDistance;

    private Quaternion _restLocalRotation;
    private Quaternion _currentWorld;

    private void Awake()
    {
        _restLocalRotation = transform.localRotation;
        _currentWorld = transform.rotation;

        if (_ship == null)
            _ship = GetComponentInParent<SpaceshipController>();
    }
    private void Update()
    {
        if (_ship == null || !_ship.UsesFreeReticle)
            return;

        Quaternion? target = ComputeTarget(out bool fixedToHull);
        transform.rotation = fixedToHull && target.HasValue ? target.Value : _currentWorld;
    }

    private void LateUpdate()
    {
        if (_ship == null)
            return;

        if (!_ship.UsesFreeReticle)
        {
            transform.localRotation = _restLocalRotation;
            _currentWorld = transform.rotation;
            return;
        }

        Quaternion? target = ComputeTarget(out bool fixedToHull);

        if (target == null)
            return;

        _currentWorld = fixedToHull || _turnSpeed <= 0f
            ? target.Value
            : Quaternion.RotateTowards(_currentWorld, target.Value, _turnSpeed * Time.deltaTime);

        transform.rotation = _currentWorld;
    }

    private Quaternion? ComputeTarget(out bool fixedToHull)
    {
        fixedToHull = _maxTraverseAngle <= 0.01f;

        Vector3 nose = _ship.Nose;
        Vector3 dir = nose;

        if (!fixedToHull)
        {
            Vector3 ideal = _ship.AimDirection;

            if (ideal.sqrMagnitude > 1e-6f)
                dir = Vector3.RotateTowards(nose, ideal, _maxTraverseAngle * Mathf.Deg2Rad, 0f);
        }

        if (_convergeDistance > 0f)
        {
            Vector3 toPoint = _ship.transform.position + dir * _convergeDistance - transform.position;

            if (toPoint.sqrMagnitude > 1e-4f)
                dir = toPoint.normalized;
        }

        if (dir.sqrMagnitude < 1e-6f)
            return null;

        return Quaternion.LookRotation(dir, _ship.transform.up);
    }
}