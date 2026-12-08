using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(11000)]
public class TargetLockSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private TargetLockUI _ui;

    private InputAction _lock;
    private InputAction _point;

    [Header("Selection")]
    [SerializeField, Range(0.02f, 1f)]
    private float _selectionRadius = 0.25f;

    [Header("Camera")]
    [SerializeField, Range(0f, 1f)]
    private float _cameraFocusBlend = 0.5f;

    [Header("Lead")]
    [SerializeField]
    private float _fallbackProjectileSpeed = 100f;

    [SerializeField]
    private float _aimDistance = 100f;

    [SerializeField, Min(0f)]
    private float _leadSmoothing = 0.05f;

    [Header("UI")]
    [SerializeField]
    private float _leadBoxSize = 44f;

    [SerializeField]
    private float _targetBoxSize = 70f;

    [SerializeField]
    private float _predictBoxSize = 26f;

    [SerializeField]
    private float _aimedTolerance = 1f;

    [SerializeField]
    private Color _idleColor = new Color(1f, 0.85f, 0.2f, 1f);

    [SerializeField]
    private Color _aimedColor = new Color(0.2f, 1f, 0.3f, 1f);

    [SerializeField]
    private Color _unreachableColor = new Color(1f, 0.25f, 0.25f, 0.8f);

    private SpaceshipController _ship;
    private CameraFollow _cameraFollow;
    private Camera _cam;
    private WeaponManager _weaponManager;
    private GunController _gunController;
    private AimPositioner _aimPositioner;

    private IAimLockable _target;
    private Rigidbody _targetBody;
    private Vector3 _lastTargetPos;
    private Vector3 _targetVel;
    private Vector3 _smoothedLead;
    private bool _hasSmoothedLead;

    private bool _leadValid;
    private bool _predictedValid;
    private bool _directValid;
    private Vector3 _directDirection;
    private Vector3 _predictedWorld;
    private Vector3 _smoothedPredicted;
    private Transform _leadMuzzle;
    private Vector3 _leadDirection;

    private float _nextResolveTime;

    private static bool IsAlive(IAimLockable lockable) =>
        lockable != null && !(lockable is Object unityObject && unityObject == null);

    public IAimLockable CurrentTarget => IsAlive(_target) && _target.IsLockable ? _target : null;

    public bool TryGetLead(out Transform muzzle, out Vector3 direction)
    {
        muzzle = _leadMuzzle;
        direction = _leadDirection;
        return _leadValid && muzzle != null;
    }

    public bool TryGetAimDirection(out Transform muzzle, out Vector3 direction)
    {
        if (TryGetLead(out muzzle, out direction))
            return true;

        muzzle = _leadMuzzle;
        direction = _directDirection;
        return _directValid && muzzle != null;
    }

    public bool TryGetPredictedPosition(out Vector3 worldPosition)
    {
        worldPosition = _predictedWorld;
        return _predictedValid;
    }

    private RectTransform _root;
    private RectTransform _targetBox;
    private RectTransform _leadBox;
    private RectTransform _predictBox;
    private RectTransform _line;
    private Image _targetImg,
        _leadImg,
        _lineImg,
        _predictImg;
    private TMP_Text _distanceLabel;

    private void Awake()
    {
        if (!TryGetComponent(out AimAssist _))
            gameObject.AddComponent<AimAssist>();

        BindUI();
    }

    private void OnEnable()
    {
        InputActionAsset projectWide = InputSystem.actions;
        _lock = projectWide?.FindAction("Player/Lock");
        _point = projectWide?.FindAction("UI/Point");

        if (_lock == null)
            Debug.LogWarning($"{name}: falta a ação de bloqueio de alvo (Player/Lock nas Project-Wide Actions).", this);
    }

    private void OnDisable()
    {
        if (_cameraFollow != null)
            _cameraFollow.FocusTarget = null;
    }

    private void ResolveReferences()
    {
        bool missing =
            _ship == null
            || _cameraFollow == null
            || _cam == null
            || (_weaponManager == null && _gunController == null)
            || _aimPositioner == null;
        if (!missing || Time.unscaledTime < _nextResolveTime)
            return;
        _nextResolveTime = Time.unscaledTime + 0.5f;

        if (_ship == null)
            _ship = FindFirstObjectByType<SpaceshipController>();
        if (_cameraFollow == null)
            _cameraFollow = FindFirstObjectByType<CameraFollow>();
        if (_cam == null)
            _cam = _cameraFollow != null ? _cameraFollow.GetComponent<Camera>() : Camera.main;

        if (_ship != null)
        {
            if (_weaponManager == null)
                _weaponManager = _ship.GetComponentInChildren<WeaponManager>();
            if (_weaponManager == null && _gunController == null)
                _gunController = _ship.GetComponentInChildren<GunController>();
        }
        if (_aimPositioner == null)
            _aimPositioner = AimPositioner.Instance;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        ResolveReferences();
        if (_ship == null || _cam == null)
        {
            SetUIVisible(false);
            return;
        }

        if (_lock != null && _lock.WasPressedThisFrame())
            HandleSelectionClick();

        if (_target != null && (!IsAlive(_target) || !_target.IsLockable))
            ClearTarget();
    }

    private void LateUpdate()
    {
        _leadValid = false;
        _predictedValid = false;
        _directValid = false;

        if (_target != null && !IsAlive(_target))
            ClearTarget();

        if (_target == null || _ship == null || _cam == null)
        {
            SetUIVisible(false);
            return;
        }

        UpdateTargetVelocity();
        UpdateUI();
    }

    private void HandleSelectionClick()
    {
        Vector2 refPoint;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            GetMuzzle(out Transform muzzle, out _, out _, out _, out _);
            GetCrosshair(muzzle, out Vector3 aimOrigin, out Vector3 aimOffset);
            Vector3 sp = _cam.WorldToScreenPoint(aimOrigin + aimOffset);
            refPoint =
                sp.z > 0f ? (Vector2)sp : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }
        else
        {
            refPoint =
                _point != null
                    ? _point.ReadValue<Vector2>()
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        float maxDist = _selectionRadius * Screen.height;
        IAimLockable best = null;
        float bestDist = maxDist;

        for (int i = 0; i < AimLockRegistry.All.Count; i++)
        {
            IAimLockable candidate = AimLockRegistry.All[i];
            if (!IsAlive(candidate) || !candidate.IsLockable)
                continue;

            Vector3 sp = _cam.WorldToScreenPoint(candidate.LockPoint.position);
            if (sp.z <= 0f)
                continue;

            float dist = Vector2.Distance(refPoint, sp);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = candidate;
            }
        }

        if (best == null || best == _target)
            ClearTarget();
        else
            SetTarget(best);
    }

    private void SetTarget(IAimLockable newTarget)
    {
        Transform point = newTarget.LockPoint;
        _target = newTarget;
        _targetBody = point.GetComponentInParent<Rigidbody>();
        _lastTargetPos = point.position;
        _targetVel = _targetBody != null ? _targetBody.linearVelocity : Vector3.zero;
        _hasSmoothedLead = false;

        if (_cameraFollow != null)
        {
            _cameraFollow.FocusBlend = _cameraFocusBlend;
            _cameraFollow.FocusTarget = point;
        }
    }

    private void ClearTarget()
    {
        _target = null;
        _targetBody = null;
        _hasSmoothedLead = false;
        if (_cameraFollow != null)
            _cameraFollow.FocusTarget = null;
        SetUIVisible(false);
    }

    private void UpdateTargetVelocity()
    {
        if (_targetBody != null)
        {
            _targetVel = _targetBody.linearVelocity;
        }
        else if (Time.deltaTime > 0f)
        {
            _targetVel = (_target.LockPoint.position - _lastTargetPos) / Time.deltaTime;
        }

        _lastTargetPos = _target.LockPoint.position;
    }

    private void GetMuzzle(
        out Transform muzzle,
        out float speed,
        out float range,
        out bool inheritShipSpeed,
        out bool isProjectile
    )
    {
        muzzle = _ship.transform;
        speed = _fallbackProjectileSpeed;
        range = float.MaxValue;
        inheritShipSpeed = false;
        isProjectile = true;

        if (_weaponManager != null)
        {
            if (_weaponManager.FiringPoint != null)
                muzzle = _weaponManager.FiringPoint;

            Weapon weapon = _weaponManager.CurrentWeapon;
            if (weapon != null && weapon.Data != null)
            {
                if (weapon.Data.WeaponBehaviour is ProjectileWeaponBehaviour projectile)
                {
                    speed = projectile.ProjectileSpeed * _weaponManager.SpeedMultiplier;
                    range = projectile.Range;
                    inheritShipSpeed = true;
                }
                else
                {
                    isProjectile = false;
                }
            }
        }
        else if (_gunController != null)
        {
            if (_gunController.FiringPoint != null)
                muzzle = _gunController.FiringPoint;
            speed = _gunController.ProjectileSpeed;
            range = _gunController.Range;
            inheritShipSpeed = true;
        }
    }

    private void GetCrosshair(Transform muzzle, out Vector3 origin, out Vector3 offset)
    {
        if (_aimPositioner != null && _aimPositioner.HasAimRay)
        {
            Ray ray = _aimPositioner.AimRay;
            origin = ray.origin;
            offset = ray.direction * Mathf.Abs(_aimPositioner.AimDistance);
        }
        else
        {
            origin = muzzle.position;
            offset = muzzle.forward * _aimDistance;
        }
    }

    private void UpdateUI()
    {
        GetMuzzle(
            out Transform muzzle,
            out float speed,
            out float range,
            out bool inherit,
            out bool isProjectile
        );

        Vector3 targetPos = _target.LockPoint.position;
        Vector3 shipVel = _ship.TryGetComponent(out Rigidbody shipBody)
            ? shipBody.linearVelocity
            : Vector3.zero;
        float distance = Vector3.Distance(muzzle.position, targetPos);

        _leadMuzzle = muzzle;
        Vector3 toTarget = targetPos - muzzle.position;
        _directValid = toTarget.sqrMagnitude > 1e-4f;
        _directDirection = _directValid ? toTarget.normalized : Vector3.zero;

        SetUIVisible(true);
        PlaceOnScreen(_targetBox, _cam.WorldToScreenPoint(targetPos), out bool targetOnScreen);
        _targetBox.sizeDelta = Vector2.one * _targetBoxSize;
        _distanceLabel.text = Mathf.RoundToInt(distance) + " m";

        if (!isProjectile || !_target.ShowLead)
        {
            _leadBox.gameObject.SetActive(false);
            _predictBox.gameObject.SetActive(false);
            _line.gameObject.SetActive(false);
            _targetImg.color = _idleColor;
            return;
        }

        bool solved = LeadSolver.Solve(
            muzzle.position,
            targetPos,
            _targetVel,
            speed,
            shipVel,
            inherit,
            out Vector3 intercept,
            out float time
        );

        Vector3 predicted = solved ? targetPos + _targetVel * time : targetPos;

        if (_hasSmoothedLead && _leadSmoothing > 0f)
        {
            float a = 1f - Mathf.Exp(-Time.deltaTime / _leadSmoothing);
            _smoothedLead = Vector3.Lerp(_smoothedLead, intercept, a);
            _smoothedPredicted = Vector3.Lerp(_smoothedPredicted, predicted, a);
        }
        else
        {
            _smoothedLead = intercept;
            _smoothedPredicted = predicted;
            _hasSmoothedLead = true;
        }

        bool outOfRange = solved && speed * time > range;

        Vector3 leadDir = (_smoothedLead - muzzle.position).normalized;
        GetCrosshair(muzzle, out Vector3 aimOrigin, out Vector3 aimOffset);
        Vector3 aimNow = aimOffset.normalized;
        Quaternion toLead = Quaternion.FromToRotation(aimNow, leadDir);
        Vector3 leadScreen = _cam.WorldToScreenPoint(aimOrigin + toLead * aimOffset);
        Vector3 aimScreen = _cam.WorldToScreenPoint(aimOrigin + aimOffset);

        PlaceOnScreen(_leadBox, leadScreen, out bool leadOnScreen);
        _leadBox.sizeDelta = Vector2.one * _leadBoxSize;
        _leadBox.gameObject.SetActive(true);

        PlaceOnScreen(_predictBox, _cam.WorldToScreenPoint(_smoothedPredicted), out _);
        _predictBox.sizeDelta = Vector2.one * _predictBoxSize;
        _predictBox.gameObject.SetActive(solved);
        _predictedWorld = _smoothedPredicted;
        _predictedValid = solved && !outOfRange;

        _leadMuzzle = muzzle;
        _leadDirection = leadDir;
        _leadValid = solved && !outOfRange;

        bool aimed =
            solved
            && !outOfRange
            && aimScreen.z > 0f
            && leadScreen.z > 0f
            && Vector2.Distance(aimScreen, leadScreen) <= _leadBoxSize * 0.5f * _aimedTolerance;

        Color c = !solved || outOfRange ? _unreachableColor : (aimed ? _aimedColor : _idleColor);
        _leadImg.color = c;
        _predictImg.color = c;
        _targetImg.color = c;
        _lineImg.color = new Color(c.r, c.g, c.b, 0.45f);
        _distanceLabel.color = c;

        bool showLine = targetOnScreen && leadOnScreen;
        _line.gameObject.SetActive(showLine);
        if (showLine)
        {
            Vector2 a2 = _targetBox.position;
            Vector2 b2 = _leadBox.position;
            Vector2 diff = b2 - a2;
            _line.position = (a2 + b2) * 0.5f;
            _line.sizeDelta = new Vector2(diff.magnitude, 2f);
            _line.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
        }
    }

    private void PlaceOnScreen(RectTransform rect, Vector3 screen, out bool onScreen)
    {
        const float margin = 40f;
        onScreen =
            screen.z > 0f
            && screen.x >= 0f
            && screen.x <= Screen.width
            && screen.y >= 0f
            && screen.y <= Screen.height;

        if (screen.z <= 0f)
        {
            screen.x = Screen.width - screen.x;
            screen.y = Screen.height - screen.y;
        }

        screen.x = Mathf.Clamp(screen.x, margin, Screen.width - margin);
        screen.y = Mathf.Clamp(screen.y, margin, Screen.height - margin);
        rect.position = new Vector3(screen.x, screen.y, 0f);
    }

    private void SetUIVisible(bool visible)
    {
        if (_root != null)
            _root.gameObject.SetActive(visible);
    }

    private void BindUI()
    {
        if (_ui == null)
        {
            Debug.LogError($"{name}: falta o TargetLockUI (Tools > Game Tools > Ship Creator > Sistemas).", this);
            enabled = false;
            return;
        }

        _root = _ui.Root;
        _line = _ui.Line;
        _targetBox = _ui.TargetBox;
        _leadBox = _ui.LeadBox;
        _predictBox = _ui.PredictBox;
        _lineImg = _ui.LineImage;
        _targetImg = _ui.TargetImage;
        _leadImg = _ui.LeadImage;
        _predictImg = _ui.PredictImage;
        _distanceLabel = _ui.DistanceLabel;

        SetUIVisible(false);
    }
}