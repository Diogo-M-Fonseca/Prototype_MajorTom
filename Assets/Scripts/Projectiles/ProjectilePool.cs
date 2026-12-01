using UnityEngine;
using UnityEngine.Pool;

public class ProjectilePool : MonoBehaviour
{
    [Header("Pool Settings")]
    [SerializeField] private Projectile _projectilePrefab;
    [SerializeField] private int _initialCapacity = 10;
    [SerializeField] private int _maxCapacity = 100;

    private ObjectPool<Projectile> _pool;

    private void Awake()
    {
        _pool = new ObjectPool<Projectile>(
            createFunc: CreateProjectile,
            actionOnGet: OnTakeFromPool,
            actionOnRelease: OnReturnedToPool,
            actionOnDestroy: OnDestroyPoolObject,
            collectionCheck: true,
            defaultCapacity: _initialCapacity,
            maxSize: _maxCapacity
        );
    }

    private Projectile CreateProjectile()
    {
        Projectile projectile = Instantiate(_projectilePrefab, transform);
        projectile.SetPool(this);
        projectile.gameObject.SetActive(false);

        return projectile;
    }

    private void OnTakeFromPool(Projectile projectile)
    {
        projectile.transform.SetParent(null);
        projectile.gameObject.SetActive(true);
    }

    private void OnReturnedToPool(Projectile projectile)
    {
        projectile.transform.SetParent(transform);
        projectile.gameObject.SetActive(false);
    }

    private void OnDestroyPoolObject(Projectile projectile)
    {
        Destroy(projectile.gameObject);
    }

    public Projectile GetProjectile(Vector3 position, Quaternion rotation, float speed, float range, float damage, Vector3 shooterVelocity)
    {
        Projectile projectile = _pool.Get();
        projectile.transform.SetPositionAndRotation(position, rotation);
        projectile.Initialize(speed, range, damage, shooterVelocity);

        return projectile;
    }

    public Projectile GetProjectile(Vector3 position, Quaternion rotation, float speed, float range, float damage, float shooterSpeed = 0f)
    {
        Projectile projectile = _pool.Get();
        projectile.transform.SetPositionAndRotation(position, rotation);
        projectile.Initialize(speed, range, damage, shooterSpeed);

        return projectile;
    }

    public void ReturnProjectile(Projectile projectile)
    {
        _pool.Release(projectile);
    }
}