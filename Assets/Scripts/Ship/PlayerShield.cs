using System;
using UnityEngine;

public class PlayerShield : MonoBehaviour
{
    private float _current;
    private float _max;
    private float _regenPerSecond;
    private float _regenDelay;
    private float _timeSinceHit;

    private PlayerHealth _health;
    private GameObject _visual;

    /// <summary>
    /// Escudo atual, máximo.
    /// </summary>
    public event Action<float, float> OnChanged;

    /// <summary>
    /// Quanto dano o escudo absorveu num golpe.
    /// </summary>
    public event Action<float> OnAbsorbed;

    public bool IsActive => _current > 0f;
    public float Current => _current;
    public float Max => _max;

    private void OnEnable()
    {
        _health = GetComponentInParent<PlayerHealth>();
        if (_health != null)
            _health.SetShield(this);
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.SetShield(null);
    }

    private void OnDestroy()
    {
        if (_visual != null)
            Destroy(_visual);
    }

    /// <summary>
    /// Visual do escudo (opcional): aparece enquanto houver escudo e é destruído com este componente.
    /// </summary>
    public void SetVisual(GameObject visual)
    {
        _visual = visual;
        RefreshVisual();
    }

    /// <summary>
    /// Acrescenta escudo (upgrade). Vários upgrades somam.
    /// </summary>
    public void Add(float capacity, float regenPerSecond, float regenDelay)
    {
        _max += Mathf.Max(0f, capacity);
        _current += Mathf.Max(0f, capacity);
        _regenPerSecond += Mathf.Max(0f, regenPerSecond);
        _regenDelay = Mathf.Max(_regenDelay, regenDelay);
        Refresh();
    }

    /// <summary>
    /// Tira o escudo que um upgrade tinha acrescentado.
    /// </summary>
    public void Remove(float capacity, float regenPerSecond)
    {
        _max = Mathf.Max(0f, _max - capacity);
        _current = Mathf.Min(_current, _max);
        _regenPerSecond = Mathf.Max(0f, _regenPerSecond - regenPerSecond);
        Refresh();
    }

    /// <summary>
    /// Absorve dano e devolve o que sobrou para a vida.
    /// </summary>
    public float Absorb(float damage)
    {
        if (damage <= 0f)
            return damage;

        // Qualquer golpe, mesmo com o escudo vazio, reinicia a espera da recarga.
        _timeSinceHit = 0f;

        float absorbed = Mathf.Min(_current, damage);
        if (absorbed <= 0f)
            return damage;

        _current -= absorbed;
        Refresh();
        OnAbsorbed?.Invoke(absorbed);

        return damage - absorbed;
    }

    private void Update()
    {
        if (_max <= 0f || _current >= _max || _regenPerSecond <= 0f)
            return;

        _timeSinceHit += Time.deltaTime;

        if (_timeSinceHit < _regenDelay)
            return;

        _current = Mathf.Min(_max, _current + _regenPerSecond * Time.deltaTime);
        Refresh();
    }

    private void Refresh()
    {
        RefreshVisual();
        OnChanged?.Invoke(_current, _max);
    }

    private void RefreshVisual()
    {
        if (_visual != null)
            _visual.SetActive(IsActive);
    }
}