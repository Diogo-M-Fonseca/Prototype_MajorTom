using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] private ShipStats _stats;

    [Header("Score")]
    [SerializeField, Min(0)] private int _scoreValue = 10;
    [SerializeField] private ScoreManager _scoreManager;

    [Header("Feedback")]
    [Tooltip("Força da explosão ao morrer, para o screen shake do jogador (0 = sem abanão).")]
    [SerializeField, Min(0f)] private float _explosionPower = 1f;

    [Header("Audio")]
    [SerializeField] private AudioClip _deathClip;

    private float _currentHealth;
    private bool _isDead;

    public event System.Action OnDamaged;
    public event System.Action OnDied;

    public float HealthFraction =>
        _stats != null && _stats.MaxHealth > 0f ? Mathf.Clamp01(_currentHealth / _stats.MaxHealth) : 1f;

    private void Awake()
    {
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

        _currentHealth -= damage;
        OnDamaged?.Invoke();

        if (_currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (_isDead)
            return;

        _isDead = true;

        OnDied?.Invoke();

        if (_explosionPower > 0f)
            ExplosionEvents.Raise(transform.position, _explosionPower);

        if (_scoreManager != null)
        {
            _scoreManager.AddScore(_scoreValue);
        }

        if (_deathClip != null)
        {
            AudioSource.PlayClipAtPoint(_deathClip, transform.position);
        }

        // Efeito visual da explosão (antes de destruir, porque usa o tamanho do modelo).
        ExplosionManager.Explode(gameObject);

        Destroy(gameObject);
    }
}