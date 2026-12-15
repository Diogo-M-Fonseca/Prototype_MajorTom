using UnityEngine;

public class AttackTelegraph : MonoBehaviour
{
    [Header("Som")]
    [Tooltip("Som de aviso tocado ao entrar no estado de aviso. Deve existir em todos os inimigos.")]
    [SerializeField] private AudioClip _warningClip;

    [SerializeField, Range(0f, 1f)] private float _volume = 1f;

    [Header("Brilho (opcional)")]
    [Tooltip("Liga uma luz que pulsa durante o aviso.")]
    [SerializeField] private bool _useGlow;

    [SerializeField] private Color _glowColor = new Color(1f, 0.35f, 0.1f);

    [SerializeField, Min(0f)] private float _glowIntensity = 6f;

    [SerializeField, Min(0.5f)] private float _glowRange = 10f;

    [Tooltip("Duração do brilho em segundos.")]
    [SerializeField, Min(0.05f)] private float _glowDuration = 0.6f;

    private AIFSM _fsm;
    private Light _light;
    private float _glowEnd;

    private void Awake()
    {
        _fsm = GetComponent<AIFSM>();

        if (_useGlow)
            CreateLight();
    }

    private void OnEnable()
    {
        if (_fsm != null)
            _fsm.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (_fsm != null)
            _fsm.OnStateChanged -= HandleStateChanged;

        if (_light != null)
            _light.enabled = false;
    }

    private void Update()
    {
        if (_light == null || !_light.enabled)
            return;

        float remaining = (_glowEnd - Time.time) / _glowDuration;

        if (remaining <= 0f)
        {
            _light.enabled = false;
            return;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
        _light.intensity = _glowIntensity * remaining * (0.4f + 0.6f * pulse);
    }

    private void HandleStateChanged(AIState state)
    {
        if (state == null || !state.IsTelegraph)
            return;

        if (_warningClip != null)
            AudioSource.PlayClipAtPoint(_warningClip, transform.position, _volume);

        if (_light != null)
        {
            _glowEnd = Time.time + _glowDuration;
            _light.enabled = true;
        }
    }

    private void CreateLight()
    {
        GameObject lightObject = new GameObject("TelegraphGlow");
        lightObject.transform.SetParent(transform, false);

        _light = lightObject.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = _glowColor;
        _light.range = _glowRange;
        _light.intensity = 0f;
        _light.shadows = LightShadows.None;
        _light.enabled = false;
    }
}


