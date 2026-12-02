using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private Image _healthBar;

    [Header("Options")]
    [Tooltip("Suaviza a barra em vez de saltar de imediato para o novo valor.")]
    [SerializeField] private bool _smooth = true;
    [Tooltip("Velocidade da suavização (só se _smooth estiver ligado).")]
    [SerializeField, Min(0.1f)] private float _smoothSpeed = 8f;

    [Header("Diagnóstico")]
    [SerializeField] private bool _debug;

    private float _targetFill;
    private float _nextDebugTime;

    private void Start()
    {
        if (_playerHealth == null || _healthBar == null)
        {
            Debug.LogError(
                $"[HealthUI] Referências em falta. PlayerHealth={(_playerHealth != null ? "OK" : "NULL")}, " +
                $"HealthBar={(_healthBar != null ? "OK" : "NULL")}", this);
            enabled = false;
            return;
        }

        if (_healthBar.type != Image.Type.Filled)
        {
            Debug.LogError(
                $"[HealthUI] O Image da barra tem Type={_healthBar.type}. " +
                $"Tem de ser FILLED para o fillAmount funcionar!", this);
        }

        _targetFill = ComputeTarget();
        _healthBar.fillAmount = _targetFill;
    }

    private void Update()
    {
        if (_playerHealth == null || _healthBar == null)
            return;

        _targetFill = ComputeTarget();

        if (_smooth)
        {
            float t = 1f - Mathf.Exp(-_smoothSpeed * Time.deltaTime);
            _healthBar.fillAmount = Mathf.Lerp(_healthBar.fillAmount, _targetFill, t);
        }
        else
        {
            _healthBar.fillAmount = _targetFill;
        }

        if (_debug && Time.unscaledTime >= _nextDebugTime)
        {
            _nextDebugTime = Time.unscaledTime + 1f;
            Debug.Log(
                $"[HealthUI] HP={_playerHealth.CurrentHealth:F1}/{_playerHealth.MaxHealth:F1} " +
                $"target={_targetFill:F2} bar={_healthBar.fillAmount:F2} " +
                $"Image.Type={_healthBar.type}", this);
        }
    }

    private float ComputeTarget()
    {
        float max = _playerHealth.MaxHealth;
        if (max <= 0.001f) return 0f;

        return Mathf.Clamp01(_playerHealth.CurrentHealth / max);
    }
}

