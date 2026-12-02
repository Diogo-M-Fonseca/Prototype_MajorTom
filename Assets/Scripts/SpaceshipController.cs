using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class SpaceshipController : MonoBehaviour
{
    [Header("Flight Mode")]
    [SerializeField]
    FlightMode _flightMode = FlightMode.DirectNose;

    [SerializeField, Range(5f, 89f)]
    float _reticleConeAngle = 35f;

    [SerializeField]
    bool _reticleConeBySpeed = true;

    [SerializeField, Range(5f, 89f)]
    float _reticleConeAtMaxSpeed = 60f;

    [SerializeField, Range(0.05f, 2f)]
    float _alignSpeedAtStandstill = 0.4f;

    [SerializeField, Min(0.1f)]
    float _alignSpeedAtMaxSpeed = 2f;

    [SerializeField, Min(0.1f)]
    float _reticleConeResponse = 6f;

    [SerializeField, Min(1f)]
    float _maxPitchRate = 70f;

    [SerializeField, Min(1f)]
    float _maxYawRate = 90f;

    [SerializeField, Min(1f)]
    float _turnAcceleration = 300f;

    [SerializeField, Range(0f, 80f)]
    float _bankAngle = 35f;

    [SerializeField, Range(0f, 45f)]
    float _pitchTiltAngle = 12f;

    [SerializeField, Min(0.1f)]
    float _bankResponse = 8f;

    [SerializeField]
    Transform _bankVisual;

    [Header("Movement")]
    [SerializeField, Min(0.1f)]
    float _maxSpeed = 15f;

    [SerializeField, Min(0.1f)]
    float _enginePower = 30f;

    [SerializeField, Range(0f, 1f)]
    float _reverseRatio = 0.5f;

    [SerializeField, Min(0.1f)]
    float _throttleResponse = 4f;

    [SerializeField, Range(0f, 1f)]
    float _idleThrottle = 0.3f;

    [SerializeField, Min(1f)]
    float _limitBrakeDecel = 40f;

    [SerializeField, Min(0f)]
    float _lateralGrip = 4f;

    [SerializeField]
    bool _invertForward = true;

    [SerializeField, Min(0f)]
    float _mouseSensitivity = 0.15f;

    [SerializeField]
    bool _invertMouseY = true;

    [SerializeField]
    bool _invertMouseX = false;

    [SerializeField, Range(0f, 0.1f)]
    float _aimSmoothing = 0.03f;

    [Header("Roll (A/D)")]
    [SerializeField, Min(1f)]
    float _maxRollRate = 120f;

    [SerializeField, Min(1f)]
    float _rollAcceleration = 600f;

    Rigidbody _rb;
    float _pendingPitch,
        _pendingYaw,
        _rollRate,
        _roll,
        _thrust,
        _throttle;
    Vector2 _smoothedStep;
    float _boostMultiplier = 1f;
    bool _boostForcesThrottle;

    float DirSign => _invertForward ? -1f : 1f;

    Vector3 _aimDir = Vector3.forward;
    Vector2 _turnRate;
    float _bank;
    float _pitchTilt;
    Quaternion _bankBaseRotation = Quaternion.identity;

    float _currentCone = -1f;

    public bool UsesFreeReticle => _flightMode == FlightMode.FreeReticle;

    public float CurrentReticleCone => _currentCone < 0f ? _reticleConeAngle : _currentCone;

    public Vector3 Nose => transform.rotation * Vector3.forward * DirSign;

    public Vector3 AimDirection => UsesFreeReticle ? _aimDir : Nose;

    float _speedLimit = 1f;
    float _turnLimit = 1f;

    public void SetMovementLimit(float speedFraction, float turnScale)
    {
        _speedLimit = Mathf.Clamp01(speedFraction);
        _turnLimit = Mathf.Max(0f, turnScale);
    }

    public void ClearMovementLimit()
    {
        _speedLimit = 1f;
        _turnLimit = 1f;
    }

    public void SetBoost(float multiplier, bool forceThrottle)
    {
        _boostMultiplier = Mathf.Max(1f, multiplier);
        _boostForcesThrottle = forceThrottle;
    }

    public void SetInput(float roll, float thrust)
    {
        _roll = Mathf.Clamp(roll, -1f, 1f);
        _thrust = Mathf.Clamp(thrust, -1f, 1f);
    }

    Vector3 _assistDir;
    Vector3 _assistLocalFrom;
    float _assistSharpness;
    float _assistMaxDegPerSec;
    bool _hasAssist;

    // DirectNose: pede à nave para alinhar 'fromWorld' (ex.: direção do cano) com 'targetWorld'.
    // O pedido é guardado (o último ganha) e aplicado no FixedUpdate com o estado real da nave.
    public void SetAimAssist(
        Vector3 targetWorld,
        Vector3 fromWorld,
        float sharpness,
        float maxDegPerSec
    )
    {
        if (UsesFreeReticle || targetWorld.sqrMagnitude < 1e-6f || fromWorld.sqrMagnitude < 1e-6f)
        {
            _hasAssist = false;
            return;
        }

        _assistDir = targetWorld.normalized;
        _assistLocalFrom = Quaternion.Inverse(transform.rotation) * fromWorld.normalized;
        _assistSharpness = Mathf.Max(0f, sharpness);
        _assistMaxDegPerSec = Mathf.Max(0f, maxDegPerSec);
        _hasAssist = true;
    }

    public void ClearAimAssist() => _hasAssist = false;

    Quaternion ApplyAimAssist(Quaternion rot, float dt)
    {
        if (!_hasAssist)
            return rot;

        Vector3 from = rot * _assistLocalFrom;
        float err = Vector3.Angle(from, _assistDir);
        if (err < 0.01f)
            return rot;

        float speed = Mathf.Min(err * _assistSharpness, _assistMaxDegPerSec);
        float step = Mathf.Min(err, speed * dt);
        if (step <= 0f)
            return rot;

        Quaternion turn = Quaternion.Slerp(
            Quaternion.identity,
            Quaternion.FromToRotation(from, _assistDir),
            step / err
        );
        return turn * rot;
    }

    public void RotateAimToward(Vector3 worldDirection, float fraction)
    {
        if (!UsesFreeReticle || worldDirection.sqrMagnitude < 1e-6f)
            return;

        _aimDir = Vector3
            .Slerp(_aimDir, worldDirection.normalized, Mathf.Clamp01(fraction))
            .normalized;
    }

    public void AddRotationDegrees(float pitch, float yaw)
    {
        _pendingPitch += pitch;
        _pendingYaw += yaw;
    }

    public void AddLook(float mouseX, float mouseY)
    {
        float x = _invertMouseX ? -mouseX : mouseX;
        float y = _invertMouseY ? -mouseY : mouseY;
        _pendingYaw += x * _mouseSensitivity * DirSign;
        _pendingPitch += -y * _mouseSensitivity * DirSign;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.linearDamping = 0f;
        _rb.angularDamping = 0f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.constraints = RigidbodyConstraints.None;
        _mouseSensitivity = GameSettings.MouseSensitivity;

        _aimDir = Nose;
        if (_bankVisual == null)
            _bankVisual = transform.Find("Model");
        if (_bankVisual != null)
            _bankBaseRotation = _bankVisual.localRotation;
    }

    void LateUpdate()
    {
        if (_bankVisual == null)
            return;

        float target = 0f;
        if (UsesFreeReticle && _bankAngle > 0f)
            target = -Mathf.Clamp(_turnRate.y / _maxYawRate, -1f, 1f) * _bankAngle * DirSign;

        float tiltTarget = UsesFreeReticle
            ? Mathf.Clamp(_turnRate.x / _maxPitchRate, -1f, 1f) * _pitchTiltAngle
            : 0f;

        float a = 1f - Mathf.Exp(-_bankResponse * Time.deltaTime);
        _bank = Mathf.Lerp(_bank, target, a);
        _pitchTilt = Mathf.Lerp(_pitchTilt, tiltTarget, a);
        _bankVisual.localRotation = _bankBaseRotation * Quaternion.Euler(_pitchTilt, 0f, _bank);
    }

    static float DesiredRate(float error, float maxRate, float accel, float dt)
    {
        float a = Mathf.Abs(error);
        float rate = Mathf.Min(maxRate, Mathf.Sqrt(2f * accel * a), a / dt);
        return Mathf.Sign(error) * rate;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        Vector2 raw = new Vector2(_pendingPitch, _pendingYaw);
        _pendingPitch = 0f;
        _pendingYaw = 0f;

        float a = _aimSmoothing <= 0f ? 1f : 1f - Mathf.Exp(-dt / _aimSmoothing);
        _smoothedStep += (raw - _smoothedStep) * a;
        if (raw == Vector2.zero && _smoothedStep.sqrMagnitude < 1e-6f)
            _smoothedStep = Vector2.zero;

        float pitchStep = _smoothedStep.x;
        float yawStep = _smoothedStep.y;

        _rollRate = Mathf.MoveTowards(_rollRate, _roll * _maxRollRate, _rollAcceleration * dt);
        float rollStep = -_rollRate * DirSign * dt;

        _rb.angularVelocity = Vector3.zero;

        if (UsesFreeReticle)
        {
            Quaternion rot = _rb.rotation;
            Vector3 nose = rot * Vector3.forward * DirSign;

            if (pitchStep != 0f || yawStep != 0f)
            {
                Vector3 local = Quaternion.Inverse(rot) * _aimDir;
                _aimDir = rot * (Quaternion.Euler(pitchStep, yawStep, 0f) * local);
            }

            float speedFraction = Mathf.Clamp01(_rb.linearVelocity.magnitude / _maxSpeed);
            float targetCone = _reticleConeBySpeed
                ? Mathf.Lerp(_reticleConeAngle, _reticleConeAtMaxSpeed, speedFraction)
                : _reticleConeAngle;
            float alignScale = _reticleConeBySpeed
                ? Mathf.Lerp(_alignSpeedAtStandstill, _alignSpeedAtMaxSpeed, speedFraction)
                : 1f;
            alignScale *= _turnLimit;

            _currentCone =
                _currentCone < 0f
                    ? targetCone
                    : Mathf.Lerp(
                        _currentCone,
                        targetCone,
                        1f - Mathf.Exp(-_reticleConeResponse * dt)
                    );

            if (Vector3.Angle(nose, _aimDir) > _currentCone)
                _aimDir = Vector3.RotateTowards(nose, _aimDir, _currentCone * Mathf.Deg2Rad, 0f);
            _aimDir.Normalize();

            Quaternion world = Quaternion.FromToRotation(nose, _aimDir);
            Quaternion localErr = Quaternion.Inverse(rot) * world * rot;
            localErr.ToAngleAxis(out float errAngle, out Vector3 errAxis);
            if (errAngle > 180f)
                errAngle -= 360f;
            Vector3 err =
                float.IsNaN(errAxis.x) || float.IsInfinity(errAxis.x)
                    ? Vector3.zero
                    : errAxis * errAngle;

            float alignAccel = _turnAcceleration * alignScale;
            float wantPitch = DesiredRate(err.x, _maxPitchRate * alignScale, alignAccel, dt);
            float wantYaw = DesiredRate(err.y, _maxYawRate * alignScale, alignAccel, dt);
            _turnRate.x = Mathf.MoveTowards(_turnRate.x, wantPitch, alignAccel * dt);
            _turnRate.y = Mathf.MoveTowards(_turnRate.y, wantYaw, alignAccel * dt);

            _rb.MoveRotation(rot * Quaternion.Euler(_turnRate.x * dt, _turnRate.y * dt, rollStep));
        }
        else
        {
            _turnRate = Vector2.zero;
            Quaternion next = _rb.rotation * Quaternion.Euler(pitchStep, yawStep, rollStep);
            next = ApplyAimAssist(next, dt);
            _rb.MoveRotation(next);
            _aimDir = Nose;
        }

        Vector3 fwd = _rb.rotation * Vector3.forward * DirSign;
        Vector3 v = _rb.linearVelocity;
        float vf = Vector3.Dot(v, fwd);
        Vector3 sideways = v - fwd * vf;

        float targetThrottle = _boostForcesThrottle
            ? 1f
            : (_thrust < -0.01f ? _thrust : Mathf.Max(_thrust, _idleThrottle));

        if (_speedLimit < 0.999f)
            targetThrottle = 0f;
        _throttle = Mathf.MoveTowards(_throttle, targetThrottle, _throttleResponse * dt);
        float power = _throttle >= 0f ? _throttle : _throttle * _reverseRatio;

        float effectivePower = _enginePower * _boostMultiplier;
        float effectiveMaxSpeed = _maxSpeed * _boostMultiplier;
        Vector3 accel =
            fwd * (power * effectivePower - vf * (effectivePower / effectiveMaxSpeed))
            - sideways * _lateralGrip;
        _rb.AddForce(accel, ForceMode.Acceleration);

        if (_speedLimit < 0.999f)
        {
            float cap = effectiveMaxSpeed * _speedLimit;
            Vector3 current = _rb.linearVelocity;

            if (current.magnitude > cap)
            {
                Vector3 goal = cap <= 0.01f ? Vector3.zero : current.normalized * cap;
                _rb.linearVelocity = Vector3.MoveTowards(current, goal, _limitBrakeDecel * dt);
            }
        }
    }

    public void SetMouseSensitivity(float value)
    {
        _mouseSensitivity = Mathf.Max(0.01f, value);
    }
}
