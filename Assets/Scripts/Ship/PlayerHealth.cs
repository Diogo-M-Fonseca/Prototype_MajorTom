using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private ShipStats _stats;
    [SerializeField] private AudioClip _deathClip;
    [SerializeField] private PlayerShield _shield;

    private bool _invincible;


    private float _currentHealth;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;

    /// <summary>
    /// Golpe recebido, com o dano ANTES do escudo. Dispara mesmo que o escudo absorva tudo (usado no screen shake).
    /// </summary>
    public event Action<float> OnHit;
    public event Action OnDied;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => _stats != null ? _stats.MaxHealth : 0f;
    public bool IsInvincible => _invincible;

    private void Awake()
    {
        if (_stats == null)
        {
            Debug.LogError($"{name}: falta o ShipStats.", this);
            return;
        }

        _currentHealth = _stats.MaxHealth;
    }

    /// <summary>
    /// Chamado pelo PlayerShield ao aparecer (null quando desaparece).
    /// </summary>
    public void SetShield(PlayerShield shield)
    {
        _shield = shield;
    }

    public void TakeDamage(float damage)
    {
        if (_invincible) return;

        if (_currentHealth <= 0f)
            return;

        if (damage > 0f)
            OnHit?.Invoke(damage);

        if (_shield != null)
            damage = _shield.Absorb(damage);

        if (damage <= 0f)
            return;

        _currentHealth = Mathf.Max(0f, _currentHealth - damage);
        OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
        OnDamaged?.Invoke();

        if (_currentHealth <= 0f)
            Die();
    }

    public void SetInvincible(bool invincible)
    {
        _invincible = invincible;
    }

    private void Die()
    {
        if (_deathClip != null)
            AudioSource.PlayClipAtPoint(_deathClip, transform.position);

        ExplosionManager.Explode(gameObject);
        HideShip();

        OnDied?.Invoke();
    }

    /// <summary>
    /// Esconde o modelo da nave para se ver a explosão no lugar dela.
    /// </summary>
    private void HideShip()
    {
        foreach (Renderer shipRenderer in GetComponentsInChildren<Renderer>())
            shipRenderer.enabled = false;
    }
}