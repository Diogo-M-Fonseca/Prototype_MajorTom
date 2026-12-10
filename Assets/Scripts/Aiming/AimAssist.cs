using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(100)]
public class AimAssist : MonoBehaviour
{
    [Header("Auto-track (alvo bloqueado)")]
    [SerializeField]
    private bool _autoTrackLockedTarget = true;

    [SerializeField, Min(1f)]
    private float _lockOnDegreesPerSecond = 180f;

    [SerializeField, Min(0.1f)]
    private float _lockOnSharpness = 8f;

    [Header("Assist suave (só quando o auto-track está desligado)")]
    [SerializeField, Range(0f, 1f)]
    private float _assistLevel = 0.5f;

    [SerializeField, Min(1f)]
    private float _maxCaptureAngle = 20f;

    [SerializeField, Min(0.1f)]
    private float _maxPullRate = 8f;

    [SerializeField, Min(1f)]
    private float _maxDegreesPerSecond = 90f;

    [Header("Debug")]
    [Tooltip("Desenha no Scene/Game (Gizmos): azul = nariz, amarelo = cano, verde = direção para onde a mira deve ir.")]
    [SerializeField]
    private bool _debugDraw;

    private TargetLockSystem _lockSystem;
    private SpaceshipController _ship;
    private bool _warnedMuzzleMismatch;

    public float AssistLevel
    {
        get => _assistLevel;
        set => _assistLevel = Mathf.Clamp01(value);
    }

    public bool AutoTrackLockedTarget
    {
        get => _autoTrackLockedTarget;
        set => _autoTrackLockedTarget = value;
    }

    private void Awake()
    {
        _lockSystem = GetComponent<TargetLockSystem>();
    }

    private void Update()
    {
        if (_ship == null)
            _ship = FindFirstObjectByType<SpaceshipController>();
        if (_ship == null)
            return;

        // O pedido do frame anterior termina aqui; só é renovado se houver assistência ativa.
        _ship.ClearAimAssist();

        if (Time.timeScale <= 0f)
            return;

        if (!_autoTrackLockedTarget && _assistLevel <= 0f)
            return;

        if (_lockSystem == null)
            _lockSystem = FindFirstObjectByType<TargetLockSystem>();
        if (_lockSystem == null)
            return;

        if (!_lockSystem.TryGetAimDirection(out Transform muzzle, out Vector3 aimTarget))
            return;

        bool free = _ship.UsesFreeReticle;
        Vector3 nose = _ship.Nose;
        Vector3 from;

        if (free)
        {
            from = _ship.AimDirection;
        }
        else
        {
            from = muzzle.forward;

            // Cano a apontar para trás do nariz = prefab/flags inconsistentes (invertForward vs FiringPoint).
            // Nesse caso alinha o NARIZ com o alvo (é o que a câmara mostra) e avisa.
            if (Vector3.Dot(from, nose) < 0f)
            {
                from = nose;
                if (!_warnedMuzzleMismatch)
                {
                    _warnedMuzzleMismatch = true;
                    Debug.LogWarning(
                        "[AimAssist] O FiringPoint aponta para o lado oposto do nariz da nave "
                        + "(SpaceshipController.invertForward vs rotação do FiringPoint). "
                        + "A assistência usa o nariz, mas as balas saem para trás: corrige a prefab.",
                        this);
                }
            }
        }

        if (_debugDraw)
        {
            Vector3 o = muzzle.position;
            Debug.DrawRay(o, nose * 30f, Color.blue);
            Debug.DrawRay(o, muzzle.forward * 30f, Color.yellow);
            Debug.DrawRay(o, aimTarget * 30f, Color.green);
        }

        float error = Vector3.Angle(from, aimTarget);
        if (error < 0.02f)
            return;

        float sharpness;
        float maxDegPerSec;

        if (_autoTrackLockedTarget)
        {
            sharpness = _lockOnSharpness;
            maxDegPerSec = _lockOnDegreesPerSecond;
        }
        else
        {
            float capture = _maxCaptureAngle * _assistLevel;
            if (error > capture)
                return;

            float weight = Mathf.Clamp01((capture - error) / (capture * 0.4f));
            sharpness = _maxPullRate * _assistLevel * weight;
            maxDegPerSec = _maxDegreesPerSecond * _assistLevel;
        }

        if (free)
        {
            float speed = Mathf.Min(error * sharpness, maxDegPerSec);
            float step = Mathf.Min(error, speed * Time.deltaTime);
            if (step > 0f)
                _ship.RotateAimToward(aimTarget, step / error);
        }
        else
        {
            _ship.SetAimAssist(aimTarget, from, sharpness, maxDegPerSec);
        }
    }

    private void OnDisable()
    {
        if (_ship != null)
            _ship.ClearAimAssist();
    }
}