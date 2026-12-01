using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private ShipStats _stats;
    [SerializeField] private AudioClip _deathClip;
    [SerializeField] private PlayerShield _shield;

    private float _currentHealth;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDied;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => _stats != null ? _stats.MaxHealth : 0f;

    private void Awake()
    {
        if (_shield == null)
            _shield = GetComponent<PlayerShield>();

        if (_stats == null)
        {
            Debug.LogError($"{name}: falta o ShipStats.", this);
            return;
        }

        _currentHealth = _stats.MaxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (_currentHealth <= 0f)
            return;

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

    private void Die()
    {
        if (_deathClip != null)
            AudioSource.PlayClipAtPoint(_deathClip, transform.position);

        OnDied?.Invoke();
    }
}
