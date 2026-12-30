using System.Collections.Generic;
using UnityEngine;

public class AttackTelegraph : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Armas do inimigo. Se ficar vazio, é procurado no próprio objeto e nos filhos.")]
    [SerializeField] private WeaponSystem _weapons;

    [Header("Som")]
    [Tooltip("Som de aviso tocado ao entrar no estado de aviso. Deve existir em todos os inimigos.")]
    [SerializeField] private AudioClip _warningClip;

    [Tooltip("Volume do som de aviso.")]
    [SerializeField, Range(0f, 1f)] private float _volume = 1f;

    [Header("Brilho (opcional)")]
    [Tooltip("Liga uma luz que pulsa nos pontos de disparo durante o aviso.")]
    [SerializeField] private bool _useGlow;

    [Tooltip("Cor da luz.")]
    [SerializeField] private Color _glowColor = new Color(1f, 0.35f, 0.1f);

    [Tooltip("Intensidade máxima da luz.")]
    [SerializeField, Min(0f)] private float _glowIntensity = 6f;

    [Tooltip("Alcance da luz.")]
    [SerializeField, Min(0.5f)] private float _glowRange = 10f;

    [Tooltip("Duração do brilho em segundos.")]
    [SerializeField, Min(0.05f)] private float _glowDuration = 0.6f;

    private readonly List<Light> _lights = new List<Light>();
    private AIFSM _fsm;
    private float _glowEnd;
    private bool _glowing;

    /// <summary>
    /// Guarda as referências.
    /// </summary>
    private void Awake()
    {
        _fsm = GetComponent<AIFSM>();

        if (_weapons == null)
            _weapons = GetComponentInChildren<WeaponSystem>();

        if (_weapons == null)
            Debug.LogError($"{name}: falta o WeaponSystem, o aviso não tem onde acender.", this);
    }

    /// <summary>
    /// Passa a ouvir as mudanças de estado.
    /// </summary>
    private void OnEnable()
    {
        if (_fsm != null)
            _fsm.OnStateChanged += HandleStateChanged;
    }

    /// <summary>
    /// Deixa de ouvir e apaga as luzes.
    /// </summary>
    private void OnDisable()
    {
        if (_fsm != null)
            _fsm.OnStateChanged -= HandleStateChanged;

        StopGlow();
    }

    /// <summary>
    /// Pulsa as luzes e mantém cada uma no ponto de disparo da sua arma.
    /// </summary>
    private void Update()
    {
        if (!_glowing)
            return;

        float remaining = (_glowEnd - Time.time) / _glowDuration;

        if (remaining <= 0f)
        {
            StopGlow();
            return;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
        float intensity = _glowIntensity * remaining * (0.4f + 0.6f * pulse);

        // Se alguma arma já está a disparar, só essas ficam acesas; senão acendem todas as que vão disparar.
        bool anyFiring = IsAnyFiring();

        for (int i = 0; i < _lights.Count; i++)
        {
            WeaponMount mount = _weapons.Mounts[i];
            Weapon weapon = mount.Weapon;
            bool lit = weapon != null && (!anyFiring || weapon.IsFiring);

            _lights[i].enabled = lit;
            _lights[i].intensity = intensity;

            if (lit)
                _lights[i].transform.position = mount.FiringPoint.position;
        }
    }

    /// <summary>
    /// Começa o aviso quando o estado novo é um estado de aviso.
    /// </summary>
    private void HandleStateChanged(AIState state)
    {
        if (state == null || !state.IsTelegraph)
            return;

        if (_warningClip != null)
            GameAudio.PlayAt(_warningClip, transform.position, _volume);

        if (_useGlow && _weapons != null)
        {
            CreateMissingLights();
            _glowEnd = Time.time + _glowDuration;
            _glowing = true;
        }
    }

    /// <summary>
    /// Indica se alguma arma está a disparar.
    /// </summary>
    private bool IsAnyFiring()
    {
        foreach (WeaponMount mount in _weapons.Mounts)
        {
            if (mount.Weapon != null && mount.Weapon.IsFiring)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Cria uma luz por ponto de montagem, apenas na primeira vez que é precisa.
    /// </summary>
    private void CreateMissingLights()
    {
        while (_lights.Count < _weapons.Mounts.Count)
        {
            GameObject lightObject = new GameObject("TelegraphGlow");
            lightObject.transform.SetParent(transform, false);

            Light glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = _glowColor;
            glow.range = _glowRange;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            _lights.Add(glow);
        }
    }

    /// <summary>
    /// Apaga todas as luzes.
    /// </summary>
    private void StopGlow()
    {
        _glowing = false;

        foreach (Light glow in _lights)
        {
            if (glow != null)
                glow.enabled = false;
        }
    }
}
