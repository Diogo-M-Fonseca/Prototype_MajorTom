using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;

public class GunController : MonoBehaviour
{
    [Header("Gun Configuration")]
    [SerializeField]
    private GunData _gunData;

    [SerializeField]
    private ProjectilePool _projectilePool;

    [Header("Firing Point")]
    [SerializeField]
    private Transform _firingPoint;

    [Header("Velocity Inheritance")]
    [SerializeField]
    private Transform _shipTransform;

    [SerializeField]
    private bool _scaleSpeedWithBoost = true;

    [SerializeField]
    private ShipBoost _shipBoost;

    [Header("Audio")]
    [SerializeField]
    private AudioSource _audioSource;

    [SerializeField]
    private AudioClip _shootClip;

    [SerializeField]
    private AudioClip _reloadClip;

    [Header("Input")]
    [SerializeField]
    private InputActionReference _fireAction;

    [SerializeField]
    private InputActionReference _reloadAction;

    [Header("Aim Animation")]
    [SerializeField]
    private Transform _aimTransform;

    [SerializeField]
    private AnimationCurve _aimCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.3f, 1f),
        new Keyframe(1f, 0f)
    );

    [SerializeField]
    private float _aimDuration = 0.1f;

    [SerializeField]
    private float _aimScaleAmount = 0.3f;

    private Vector3 _aimBaseScale = Vector3.one;
    private Coroutine _aimCoroutine;

    private float _nextFireTime;
    private bool _isFiring;
    private bool _playerInputAllowed = true;
    private bool _isReloading;
    private Coroutine _reloadCoroutine;

    private Vector3 _lastShipPosition;
    private Vector3 _shipVelocity;
    private Rigidbody _shipBody;

    private const int MaxShotsPerFrame = 5;

    public float Range => _gunData != null ? _gunData.Range : 0f;
    public float ProjectileSpeed => _gunData != null ? _gunData.ProjectileSpeed * BoostMultiplier : 0f;

    private float BoostMultiplier =>
        _scaleSpeedWithBoost && _shipBoost != null ? _shipBoost.CurrentMultiplier : 1f;
    public Transform FiringPoint => _firingPoint;
    public event Action<int, int> OnAmmoChanged;
    public int CurrentAmmo { get; private set; }
    public int MaxAmmo => _gunData != null ? _gunData.MaxAmmo : 0;
    public bool IsReloading => _isReloading;

    private void NotifyAmmoChanged()
    {
        OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
    }

    public void SetFiring(bool firing)
    {
        _isFiring = firing;
    }

    public void SetPlayerInput(bool allowed)
    {
        _playerInputAllowed = allowed;
    }

    private void Awake()
    {
        if (_shipTransform == null)
        {
            Rigidbody body = GetComponentInParent<Rigidbody>();
            _shipTransform = body != null ? body.transform : transform.root;
        }
        _lastShipPosition = _shipTransform.position;
        _shipTransform.TryGetComponent(out _shipBody);

        if (_shipBoost == null)
        {
            _shipBoost = _shipTransform.GetComponentInChildren<ShipBoost>();
            if (_shipBoost == null)
                _shipBoost = _shipTransform.GetComponentInParent<ShipBoost>();
        }

        if (_aimTransform != null)
        {
            _aimBaseScale = _aimTransform.localScale;
        }

        if (_gunData == null)
        {
            Debug.LogError("GunController: GunData não foi atribuído.", this);
            return;
        }
        CurrentAmmo = MaxAmmo;
        NotifyAmmoChanged();
    }

    private void OnEnable()
    {
        if (_fireAction != null && _fireAction.action != null)
        {
            _fireAction.action.Enable();
        }

        if (_reloadAction != null && _reloadAction.action != null)
        {
            _reloadAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (_fireAction != null && _fireAction.action != null)
        {
            _fireAction.action.Disable();
        }

        if (_reloadAction != null && _reloadAction.action != null)
        {
            _reloadAction.action.Disable();
        }

        if (_reloadCoroutine != null)
        {
            StopCoroutine(_reloadCoroutine);
            _reloadCoroutine = null;
        }

        _isReloading = false;
    }

    private void Update()
    {
        if (Time.deltaTime > 0f)
        {
            _shipVelocity = _shipBody != null
                ? _shipBody.linearVelocity
                : (_shipTransform.position - _lastShipPosition) / Time.deltaTime;
            _lastShipPosition = _shipTransform.position;
        }

        if (_gunData == null || _projectilePool == null || _firingPoint == null)
        {
            return;
        }

        if (
            _playerInputAllowed
            && _reloadAction != null
            && _reloadAction.action != null
            && _reloadAction.action.WasPressedThisFrame()
        )
        {
            StartReload();
        }

        if (_isReloading)
        {
            return;
        }

        bool inputPressed =
            _playerInputAllowed
            && _fireAction != null
            && _fireAction.action != null
            && _fireAction.action.IsPressed();

        if (_isFiring || inputPressed)
        {
            TryFire();
        }
    }

    private void TryFire()
    {
        if (_isReloading || Time.time < _nextFireTime)
        {
            return;
        }

        if (_gunData.FireRate <= 0f)
        {
            return;
        }

        float fireInterval = 1f / _gunData.FireRate;

        if (Time.time - _nextFireTime > fireInterval)
        {
            _nextFireTime = Time.time;
        }
        int shots = 0;

        while (Time.time >= _nextFireTime && shots < MaxShotsPerFrame)
        {
            if (CurrentAmmo <= 0)
            {
                StartReload();
                return;
            }

            _nextFireTime += fireInterval;
            shots++;

            float lateBy = Time.time - (_nextFireTime - fireInterval);
            FireOne(lateBy);

            if (_isReloading)
            {
                return;
            }
        }

        if (Time.time >= _nextFireTime)
        {
            _nextFireTime = Time.time + fireInterval;
        }
    }

    private void FireOne(float lateBy)
    {
        Vector3 position = _firingPoint.position;
        float range = _gunData.Range;
        float projectileSpeed = ProjectileSpeed;

        if (lateBy > 0f)
        {
            float advance = Mathf.Min(projectileSpeed * lateBy, range);
            position += _firingPoint.forward * advance;
            range -= advance;
        }

        _projectilePool.GetProjectile(
            position,
            _firingPoint.rotation,
            projectileSpeed,
            range,
            _gunData.Damage,
            _shipVelocity
        );

        CurrentAmmo--;
        NotifyAmmoChanged();

        if (_audioSource != null && _shootClip != null)
            _audioSource.PlayOneShot(_shootClip);

        AnimateAIM();

        if (CurrentAmmo <= 0)
        {
            StartReload();
        }
    }

    private void StartReload()
    {
        if (_isReloading || CurrentAmmo == MaxAmmo)
        {
            return;
        }

        _isReloading = true;

        if (_audioSource != null && _reloadClip != null)
        {
            _audioSource.PlayOneShot(_reloadClip);
        }

        _reloadCoroutine = StartCoroutine(ReloadCoroutine());
    }

    private IEnumerator ReloadCoroutine()
    {
        yield return new WaitForSeconds(_gunData.ReloadDuration);

        CurrentAmmo = MaxAmmo;
        NotifyAmmoChanged();
        _isReloading = false;
        _reloadCoroutine = null;

        NotifyAmmoChanged();
    }

    private void AnimateAIM()
    {
        if (_aimTransform == null)
        {
            return;
        }

        if (_aimCoroutine != null)
        {
            StopCoroutine(_aimCoroutine);
        }

        _aimCoroutine = StartCoroutine(AimAnimation());
    }

    private IEnumerator AimAnimation()
    {
        float t = 0f;
        while (t < _aimDuration)
        {
            t += Time.deltaTime;
            float curveValue = _aimCurve.Evaluate(Mathf.Clamp01(t / _aimDuration));
            _aimTransform.localScale = _aimBaseScale * (1f + curveValue * _aimScaleAmount);
            yield return null;
        }

        _aimTransform.localScale = _aimBaseScale;
        _aimCoroutine = null;
    }
}