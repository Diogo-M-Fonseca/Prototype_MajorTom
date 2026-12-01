using UnityEngine;
using UnityEngine.Serialization;

public class CameraFollow : MonoBehaviour
{
    [SerializeField]
    Transform _target;

    [SerializeField]
    bool _invertForward = true;

    [SerializeField, Min(0f)]
    float _distance = 10f;

    [SerializeField]
    float _height = 3f;

    [SerializeField, Min(0f)]
    float _lookAheadDistance = 15f;

    [SerializeField, Min(0.01f)]
    float _positionSmoothTime = 0.08f;

    [SerializeField, Min(0.1f)]
    float _rotationSharpness = 8f;

    [Header("Target Focus")]
    [Tooltip("Quanto a nave do player pode afastar-se do centro do ecrã ao focar um alvo, " + "como fração do meio-FOV vertical. 0.7 = a nave nunca passa dos 70% até à borda.")]
    [SerializeField, Range(0.1f, 0.95f)]
    float _shipSafeZone = 0.7f;

    Vector3 _posVelocity;
    Camera _cam;

    public float ExtraDistance { get; set; }

    /// <summary>
    /// Alvo para onde a câmara roda (parcialmente). Null = comportamento normal.
    /// </summary>
    public Transform FocusTarget { get; set; }

    /// <summary>
    /// 0 = ignora o alvo, 1 = olha diretamente para o alvo.
    /// </summary>
    public float FocusBlend { get; set; } = 0.5f;

    void Awake()
    {
        _cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (_target == null)
        {
            enabled = false;
            return;
        }
        SnapToTarget();
    }

    Vector3 Forward => _target.forward * (_invertForward ? -1f : 1f);

    Vector3 DesiredPosition => _target.position - Forward * (_distance + ExtraDistance) + _target.up * _height;

    Quaternion DesiredRotation()
    {
        Vector3 lookPoint = _target.position + Forward * _lookAheadDistance;
        Vector3 dir = lookPoint - transform.position;

        if (FocusTarget != null)
        {
            Vector3 toFocus = FocusTarget.position - transform.position;
            if (toFocus.sqrMagnitude > 0.01f)
            {
                Vector3 baseDir = dir.normalized;
                dir = Vector3.Slerp(baseDir, toFocus.normalized, FocusBlend);
                dir = KeepShipInView(dir, baseDir);
            }
        }

        return Quaternion.LookRotation(dir, _target.up);
    }

    Vector3 KeepShipInView(Vector3 dir, Vector3 baseDir)
    {
        Vector3 toShip = _target.position - transform.position;
        if (toShip.sqrMagnitude < 0.0001f)
            return dir;
        toShip.Normalize();

        float halfFov = (_cam != null ? _cam.fieldOfView : 60f) * 0.5f;
        float baseline = Vector3.Angle(baseDir, toShip);
        float limit = Mathf.Max(halfFov * _shipSafeZone, baseline);

        if (Vector3.Angle(dir, toShip) <= limit)
            return dir;

        return Vector3.RotateTowards(toShip, dir.normalized, limit * Mathf.Deg2Rad, 0f);
    }

    void SnapToTarget()
    {
        transform.position = DesiredPosition;
        transform.rotation = DesiredRotation();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            DesiredPosition,
            ref _posVelocity,
            _positionSmoothTime
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            DesiredRotation(),
            1f - Mathf.Exp(-_rotationSharpness * dt)
        );

        if (FocusTarget != null)
        {
            Vector3 baseDir = (_target.position + Forward * _lookAheadDistance - transform.position).normalized;
            Vector3 limited = KeepShipInView(transform.forward, baseDir);
            if (limited != transform.forward)
                transform.rotation = Quaternion.LookRotation(limited, _target.up);
        }
    }
}