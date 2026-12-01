public interface IDamageable
{
    event System.Action OnDamaged;
    void TakeDamage(float damage);
}

