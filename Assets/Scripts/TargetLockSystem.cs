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

    [SerializeField]
    private InputActionReference _lockAction;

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

    [Header("Seta fora do ecrã")]
    [SerializeField]
    private float _arrowSize = 36f;

    [SerializeField, Min(0f)]
    private float _arrowEdgeMargin = 70f;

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
    private RectTransform _arrow;
    private Image _arrowImg;

    private void Awake()
    {
        if (!TryGetComponent(out AimAssist _))
            gameObject.AddComponent<AimAssist>();

        BindUI();
    }

    private void OnEnable()
    {
        if (_lockAction == null)
            Debug.LogWarning($"{name}: falta a ação de bloqueio de alvo (Player/LockTarget).", this);
        else
            _lockAction.action.Enable();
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

        if (_lockAction != null && _lockAction.action.WasPressedThisFrame())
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
            Mouse mouse = Mouse.current;
            refPoint =
                mouse != null
                    ? mouse.position.ReadValue()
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
        PlaceTargetMarker(_cam.WorldToScreenPoint(targetPos), out bool targetOnScreen);
        _distanceLabel.text = Mathf.RoundToInt(distance) + " m";

        if (!isProjectile || !_target.ShowLead)
        {
            _leadBox.gameObject.SetActive(false);
            _predictBox.gameObject.SetActive(false);
            _line.gameObject.SetActive(false);
            _targetImg.color = _idleColor;
            _arrowImg.color = _idleColor;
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
        _arrowImg.color = c;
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

    // Dentro do ecrã: quadrado normal. Fora: seta no limite do ecrã a apontar para o alvo.
    private void PlaceTargetMarker(Vector3 screen, out bool onScreen)
    {
        onScreen =
            screen.z > 0f
            && screen.x >= 0f
            && screen.x <= Screen.width
            && screen.y >= 0f
            && screen.y <= Screen.height;

        _targetImg.enabled = onScreen;
        _arrow.gameObject.SetActive(!onScreen);

        if (onScreen)
        {
            _targetBox.sizeDelta = Vector2.one * _targetBoxSize;
            _targetBox.position = new Vector3(screen.x, screen.y, 0f);
            return;
        }

        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 dir = (Vector2)screen - center;
        if (screen.z <= 0f)
            dir = -dir; // atrás da câmara, a projeção vem invertida
        if (dir.sqrMagnitude < 1f)
            dir = Vector2.down;

        float halfW = Mathf.Max(1f, center.x - _arrowEdgeMargin);
        float halfH = Mathf.Max(1f, center.y - _arrowEdgeMargin);
        float k = Mathf.Min(
            halfW / Mathf.Max(Mathf.Abs(dir.x), 1e-4f),
            halfH / Mathf.Max(Mathf.Abs(dir.y), 1e-4f)
        );
        Vector2 pos = center + dir * k;

        _targetBox.sizeDelta = Vector2.one * _arrowSize; // o rótulo de distância acompanha a seta
        _targetBox.position = new Vector3(pos.x, pos.y, 0f);
        _arrow.sizeDelta = Vector2.one * _arrowSize;
        _arrow.position = _targetBox.position;
        _arrow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    private void CreateArrow()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
        {
            float u = (px + 0.5f) / size;
            float v = Mathf.Abs((py + 0.5f) / size * 2f - 1f);
            bool inside = v <= 0.85f * (1f - u) && u >= 0.4f * (1f - v / 0.85f);
            tex.SetPixel(px, py, inside ? Color.white : Color.clear);
        }
        tex.Apply();

        var go = new GameObject("OffscreenArrow", typeof(RectTransform), typeof(Image));
        _arrow = (RectTransform)go.transform;
        _arrow.SetParent(_root, false);
        _arrowImg = go.GetComponent<Image>();
        _arrowImg.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        _arrowImg.raycastTarget = false;
        go.SetActive(false);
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

        CreateArrow();
        SetUIVisible(false);
    }
}