using UnityEngine;
using UnityEngine.UI;


[DefaultExecutionOrder(10000)]
public class AimPositioner : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private Transform _shipTransform;

    [SerializeField]
    private Transform _aimOrigin;

    [SerializeField]
    private RectTransform _aimRect;

    [SerializeField]
    private Camera _aimCamera;

    [Header("Visual")]
    [Tooltip("Aspeto da mira (sprite, tamanho, cor). Vazio = a mira fica como está no Canvas.")]
    [SerializeField]
    private AimStyle _style;

    [Header("Settings")]
    [SerializeField]
    private float _aimDistance = 100f;

    [Header("Armas")]
    [SerializeField]
    private bool _followWeapons = true;

    [SerializeField]
    private WeaponMount[] _mounts;

    [Header("Proximidade (a mira cresce perto de objetos)")]
    [SerializeField]
    private bool _scaleNearObjects = true;

    [SerializeField]
    private LayerMask _proximityMask = ~0;

    [SerializeField, Min(1f)]
    private float _proximityRange = 150f;

    [SerializeField, Min(0f)]
    private float _proximityRadius = 2f;

    [SerializeField, Min(1f)]
    private float _maxScale = 2.2f;

    [SerializeField, Min(0.1f)]
    private float _scaleSharpness = 12f;

    [Header("Profundidade da mira")]
    [SerializeField]
    private bool _snapToTargetDepth = true;

    [SerializeField, Min(1f)]
    private float _depthRange = 500f;

    [SerializeField, Min(0.1f)]
    private float _depthSharpness = 6f;

    [Header("Conforto")]
    [SerializeField, Min(0f)]
    private float _screenSmoothing = 18f;

    [SerializeField, Min(0f)]
    private float _maxLag = 120f;

    public float AimDistance => _aimDistance;

    public static AimPositioner Instance { get; private set; }

    public RectTransform AimRect => _aimRect;

    public bool HasAimRay { get; private set; }
    public Ray AimRay { get; private set; }

    public Transform AimOriginTransform => _aimOrigin != null ? _aimOrigin : _shipTransform;

    private SpaceshipController _ship;
    private RectTransform _aimParentRect;
    private Camera _aimUICamera;
    private Vector3 _baseScale = Vector3.one;
    private float _currentScale = 1f;
    private float _currentDepth = -1f;
    private Vector2 _smoothedLocal;
    private bool _hasSmoothedLocal;
    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private readonly System.Collections.Generic.List<Transform> _muzzles = new System.Collections.Generic.List<Transform>();

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Awake()
    {
        Instance = this;

        if (_aimCamera == null)
        {
            _aimCamera = Camera.main;
        }

        if (_aimCamera == null)
        {
            Debug.LogError("AimPositioner: não há câmara (Aim Camera vazio e sem Camera.main).", this);
        }

        // Sem referencia atribuida, procura a nave do jogador na cena.
        if (_shipTransform == null && _aimOrigin == null)
        {
            SpaceshipController found = FindFirstObjectByType<SpaceshipController>();

            if (found != null)
                _shipTransform = found.transform;
        }

        Transform shipRoot = _shipTransform != null ? _shipTransform : _aimOrigin;
        if (shipRoot != null)
            _ship = shipRoot.GetComponentInParent<SpaceshipController>();

        if (_followWeapons && _ship != null)
        {
            if (_mounts == null || _mounts.Length == 0)
                _mounts = _ship.GetComponentsInChildren<WeaponMount>();
        }

        if (_shipTransform == null && _aimOrigin == null)
        {
            Debug.LogError("AimPositioner: Ship Transform (ou Aim Origin) não foi atribuído.", this);
        }

        if (_aimRect == null)
        {
            Debug.LogError("AimPositioner: Aim Rect não foi atribuído.", this);
            return;
        }

        ApplyStyle();

        _aimParentRect = _aimRect.parent as RectTransform;
        _baseScale = _aimRect.localScale;

        Canvas canvas = _aimRect.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            _aimUICamera = canvas.worldCamera;
        }
    }

    private void LateUpdate()
    {
        UpdateAimPosition();
    }

    private void ApplyStyle()
    {
        if (_style == null || _aimRect == null)
            return;

        _aimRect.sizeDelta = _style.CrosshairSize;

        if (_aimRect.TryGetComponent(out Image image))
        {
            if (_style.CrosshairSprite != null)
                image.sprite = _style.CrosshairSprite;

            image.color = _style.CrosshairColor;
        }
    }

    private static Vector3 AimPoint(Transform muzzle, float distance) =>
        muzzle.position + muzzle.forward * distance;

    private void UpdateProximityScale(float nearest)
    {
        float target = 1f;

        if (_scaleNearObjects && _aimRect != null && nearest < _proximityRange)
            target = Mathf.Lerp(_maxScale, 1f, nearest / _proximityRange);

        _currentScale = Mathf.Lerp(_currentScale, target, 1f - Mathf.Exp(-_scaleSharpness * Time.deltaTime));

        if (_aimRect != null)
            _aimRect.localScale = _baseScale * _currentScale;
    }

    private float NearestHit(Vector3 start, Vector3 direction, float range)
    {
        int count = Physics.SphereCastNonAlloc(start, _proximityRadius, direction, _hits, range,
            _proximityMask, QueryTriggerInteraction.Ignore);

        Transform self = _ship != null ? _ship.transform : null;
        float nearest = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider collider = _hits[i].collider;

            if (self != null && collider.transform.IsChildOf(self))
                continue;

            nearest = Mathf.Min(nearest, _hits[i].distance);
        }

        return nearest;
    }

    private void UpdateAimPosition()
    {
        Transform origin = _aimOrigin != null ? _aimOrigin : _shipTransform;

        if (_aimRect == null || _aimParentRect == null || _aimCamera == null || origin == null)
        {
            return;
        }

        _muzzles.Clear();

        if (_followWeapons)
        {
            if (_mounts != null)
            {
                foreach (WeaponMount source in _mounts)
                {
                    Transform muzzle = source != null ? source.FiringPoint : null;

                    if (muzzle != null && !_muzzles.Contains(muzzle))
                        _muzzles.Add(muzzle);
                }
            }
        }

        float castRange = Mathf.Max(_proximityRange, _snapToTargetDepth ? _depthRange : 0f);
        float nearest = float.MaxValue;

        if (_muzzles.Count == 0)
        {
            Vector3 direction = _ship != null && _ship.UsesFreeReticle
                ? _ship.AimDirection
                : origin.forward * Mathf.Sign(_aimDistance);
            nearest = NearestHit(origin.position, direction, castRange);
        }
        else
        {
            foreach (Transform muzzle in _muzzles)
                nearest = Mathf.Min(nearest, NearestHit(muzzle.position, muzzle.forward, castRange));
        }

        float targetDepth = _snapToTargetDepth && nearest < castRange ? Mathf.Max(nearest, 5f) : Mathf.Abs(_aimDistance);
        _currentDepth = _currentDepth < 0f
            ? targetDepth
            : Mathf.Lerp(_currentDepth, targetDepth, 1f - Mathf.Exp(-_depthSharpness * Time.deltaTime));
        float distance = _currentDepth;

        Vector3 worldPoint;
        Vector3 rayOrigin;

        if (_muzzles.Count > 0)
        {
            Vector3 sum = Vector3.zero;
            Vector3 originSum = Vector3.zero;

            foreach (Transform muzzle in _muzzles)
            {
                sum += AimPoint(muzzle, distance);
                originSum += muzzle.position;
            }

            worldPoint = sum / _muzzles.Count;
            rayOrigin = originSum / _muzzles.Count;
        }
        else if (_ship != null && _ship.UsesFreeReticle)
        {
            worldPoint = origin.position + _ship.AimDirection * distance;
            rayOrigin = origin.position;
        }
        else
        {
            worldPoint = origin.position + origin.forward * (distance * Mathf.Sign(_aimDistance));
            rayOrigin = origin.position;
        }

        Vector3 rayDirection = worldPoint - rayOrigin;
        HasAimRay = rayDirection.sqrMagnitude > 1e-6f;

        if (HasAimRay)
            AimRay = new Ray(rayOrigin, rayDirection.normalized);

        UpdateProximityScale(nearest);
        Vector3 screenPoint = _aimCamera.WorldToScreenPoint(worldPoint);

        if (screenPoint.z <= 0f)
        {
            return;
        }

        if (
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _aimParentRect,
                screenPoint,
                _aimUICamera,
                out Vector2 localPoint
            )
        )
        {
            if (_screenSmoothing > 0f && _hasSmoothedLocal)
            {
                _smoothedLocal = Vector2.Lerp(
                    _smoothedLocal, localPoint, 1f - Mathf.Exp(-_screenSmoothing * Time.deltaTime));

                Vector2 lag = _smoothedLocal - localPoint;

                if (_maxLag > 0f && lag.magnitude > _maxLag)
                    _smoothedLocal = localPoint + lag.normalized * _maxLag;
            }
            else
            {
                _smoothedLocal = localPoint;
                _hasSmoothedLocal = true;
            }

            _aimRect.localPosition = new Vector3(
                _smoothedLocal.x,
                _smoothedLocal.y,
                _aimRect.localPosition.z
            );
        }
    }
}