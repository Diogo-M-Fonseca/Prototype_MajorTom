using UnityEngine;

public class PlayerCollisionDamage : MonoBehaviour
{
    [Tooltip("Vida do jogador. Vazio = usa a do mesmo objeto ou de um pai.")]
    [SerializeField] private PlayerHealth _health;

    [Header("Dano ao jogador")]
    [Tooltip("Dano ao bater num asteroide.")]
    [SerializeField, Min(0f)] private float _asteroidDamage = 40f;

    [Tooltip("Dano ao bater num inimigo.")]
    [SerializeField, Min(0f)] private float _enemyDamage = 60f;

    [Header("Dano ao que foi atingido")]
    [Tooltip("Dano que o asteroide leva.")]
    [SerializeField, Min(0f)] private float _damageToAsteroid = 9999f;

    [Tooltip("Dano que o inimigo leva.")]
    [SerializeField, Min(0f)] private float _damageToEnemy = 50f;

    [Header("Limite")]
    [Tooltip("Segundos mínimos entre duas colisões.")]
    [SerializeField, Min(0f)] private float _cooldown = 0.5f;

    private float _nextAllowedTime;

    private void Awake()
    {
        if (_health == null)
            _health = GetComponentInParent<PlayerHealth>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        Handle(collision.collider);
    }

    private void OnTriggerEnter(Collider other)
    {
        Handle(other);
    }

    private void Handle(Collider other)
    {
        if (_health == null || Time.time < _nextAllowedTime)
            return;

        Asteroid asteroid = other.GetComponentInParent<Asteroid>();
        if (asteroid != null)
        {
            Hit(_asteroidDamage, asteroid, _damageToAsteroid);
            return;
        }

        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy != null)
            Hit(_enemyDamage, enemy, _damageToEnemy);
    }

    private void Hit(float damageToPlayer, IDamageable other, float damageToOther)
    {
        _nextAllowedTime = Time.time + _cooldown;
        _health.TakeDamage(damageToPlayer);
        other.TakeDamage(damageToOther);
    }
}
