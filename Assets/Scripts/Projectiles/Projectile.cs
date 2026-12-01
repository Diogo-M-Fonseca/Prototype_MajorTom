using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Hit Detection")]
    [SerializeField] private LayerMask _hitMask;
    [SerializeField] private float _hitRadius = 0.2f;

    [Header("Audio")]
    [SerializeField] private AudioClip _hitClip;

    [Header("Debug")]
    [SerializeField] private bool _logHits = false;

    private ProjectilePool _projectilePool;

    private float _speed;
    private Vector3 _inheritedVelocity;
    private float _remainingRange;
    private float _damage;

    public void SetPool(ProjectilePool pool)
    {
        _projectilePool = pool;
    }

    public void Initialize(float projectileSpeed, float range, float projectileDamage, Vector3 shooterVelocity)
    {
        _speed = projectileSpeed;
        _inheritedVelocity = shooterVelocity;
        _remainingRange = range;
        _damage = projectileDamage;
    }

    public void Initialize(float projectileSpeed, float range, float projectileDamage, float shooterSpeed = 0f)
    {
        Initialize(projectileSpeed, range, projectileDamage, transform.forward * shooterSpeed);
    }

    private void Update()
    {
        Vector3 displacement = (transform.forward * _speed + _inheritedVelocity) * Time.deltaTime;
        float distanceThisFrame = displacement.magnitude;
        Vector3 moveDirection = distanceThisFrame > 1e-6f ? displacement / distanceThisFrame : transform.forward;

        if (_logHits &&
            Physics.SphereCast(transform.position, _hitRadius, moveDirection, out RaycastHit any,
                distanceThisFrame, ~0, QueryTriggerInteraction.Collide))
        {
            Debug.Log($"[Projectile] no caminho: {any.collider.name} " +
                      $"(layer={LayerMask.LayerToName(any.collider.gameObject.layer)}, " +
                      $"trigger={any.collider.isTrigger})", this);
        }

        if (Physics.SphereCast(transform.position, _hitRadius, moveDirection, out RaycastHit hit,
                distanceThisFrame, _hitMask, QueryTriggerInteraction.Ignore))
        {
            HandleHit(hit);
            return;
        }

        transform.position += displacement;

        _remainingRange -= _speed * Time.deltaTime;

        if (_remainingRange <= 0f)
        {
            ReturnToPool();
        }
    }

    private void HandleHit(RaycastHit hit)
    {
        IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

        if (_logHits)
        {
            Debug.Log($"[Projectile] HIT {hit.collider.name}, damageable={(damageable != null)}", this);
        }

        if (damageable != null)
        {
            if (_hitClip != null)
            {
                AudioSource.PlayClipAtPoint(_hitClip, hit.point);
            }

            damageable.TakeDamage(_damage);
        }

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (_projectilePool == null)
        {
            Debug.LogError("Projectile has no pool assigned!", this);
            gameObject.SetActive(false);
            return;
        }

        _projectilePool.ReturnProjectile(this);
    }
}