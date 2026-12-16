using System.Collections;
using UnityEngine;

public class WeaponMount : MonoBehaviour
{
    [Tooltip("Arma montada por defeito. O hangar pode substituí-la antes do nível começar.")]
    [SerializeField] private WeaponData _weapon;

    [Tooltip("De onde sai o tiro se o modelo da arma não tiver ponto de disparo. Vazio = este objeto.")]
    [SerializeField] private Transform _firingPoint;

    [Tooltip("Feixe usado por armas laser montadas aqui (opcional).")]
    [SerializeField] private LaserBeam _laserBeam;

    [Header("Aim Animation")]
    [Tooltip("Objeto do reticle que dá um pulso a cada disparo (opcional).")]
    [SerializeField] private Transform _aimTransform;

    [SerializeField]
    private AnimationCurve _aimCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.3f, 1f),
        new Keyframe(1f, 0f));

    [SerializeField, Min(0.01f)] private float _aimDuration = 0.1f;
    [SerializeField] private float _aimScaleAmount = 0.3f;

    private Vector3 _aimBaseScale = Vector3.one;
    private Coroutine _aimCoroutine;

    private Weapon _runtimeWeapon;
    private WeaponVisual _visualInstance;
    private WeaponVisual _visualSource;

    /// <summary>
    /// Arma por defeito deste ponto.
    /// </summary>
    public WeaponData DefaultWeapon => _weapon;

    /// <summary>
    /// Boca do cano do modelo equipado; se não houver, o ponto definido no mount; se não, este objeto.
    /// </summary>
    public Transform FiringPoint
    {
        get
        {
            if (_visualInstance != null && _visualInstance.Muzzle != null)
                return _visualInstance.Muzzle;

            return _firingPoint != null ? _firingPoint : transform;
        }
    }

    /// <summary>
    /// Muda a arma por defeito. Chamar antes de o WeaponSystem criar as armas (usado ao carregar o loadout do hangar).
    /// </summary>
    public void SetDefaultWeapon(WeaponData weapon)
    {
        _weapon = weapon;
    }

    public LaserBeam LaserBeam => _laserBeam;

    /// <summary>
    /// Arma em runtime, criada pelo WeaponSystem. Null se não houver arma.
    /// Ao mudar, o modelo da arma é trocado na posição deste mount.
    /// </summary>
    public Weapon Weapon
    {
        get => _runtimeWeapon;
        set
        {
            _runtimeWeapon = value;
            RefreshVisual(value != null ? value.Data.Visual : null);
        }
    }

    private void Awake()
    {
        if (_aimTransform != null)
            _aimBaseScale = _aimTransform.localScale;
    }

    private void OnDisable()
    {
        if (_aimCoroutine != null)
        {
            StopCoroutine(_aimCoroutine);
            _aimCoroutine = null;
        }

        if (_aimTransform != null)
            _aimTransform.localScale = _aimBaseScale;
    }

    private void RefreshVisual(WeaponVisual source)
    {
        if (source == _visualSource && (source == null || _visualInstance != null))
            return;

        if (_visualInstance != null)
            Destroy(_visualInstance.gameObject);

        _visualInstance = null;
        _visualSource = source;

        if (source == null)
            return;

        _visualInstance = Instantiate(source, transform);

        Transform visual = _visualInstance.transform;
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Pulso do reticle a cada disparo.
    /// </summary>
    public void PlayShotFeedback()
    {
        if (_aimTransform == null || !isActiveAndEnabled)
            return;

        if (_aimCoroutine != null)
            StopCoroutine(_aimCoroutine);

        _aimCoroutine = StartCoroutine(AimAnimation());
    }

    private IEnumerator AimAnimation()
    {
        float t = 0f;

        while (t < _aimDuration)
        {
            t += Time.deltaTime;
            float curve = _aimCurve.Evaluate(Mathf.Clamp01(t / _aimDuration));
            _aimTransform.localScale = _aimBaseScale * (1f + curve * _aimScaleAmount);
            yield return null;
        }

        _aimTransform.localScale = _aimBaseScale;
        _aimCoroutine = null;
    }
}