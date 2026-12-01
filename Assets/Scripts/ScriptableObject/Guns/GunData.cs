using UnityEngine;
using UnityEngine.Serialization;


[CreateAssetMenu(fileName = "NewGun", menuName = "Game/Weapons/Gun Data")]
public class GunData : ScriptableObject
{
    [Header("Gun Info")]
    [FormerlySerializedAs("gunName")]
    [SerializeField] private string _gunName;

    [Header("Gun Stats")]
    [SerializeField] private float _damage;
    [SerializeField] private float _fireRate;
    [SerializeField] private float _projectileSpeed;
    [SerializeField] private float _range;
    [SerializeField] private int _maxAmmo;
    [SerializeField] private float _reloadDuration;

    public string GunName => _gunName;
    public float Damage => _damage;
    public float FireRate => _fireRate;
    public float ProjectileSpeed => _projectileSpeed;
    public float Range => _range;
    public int MaxAmmo => _maxAmmo;
    public float ReloadDuration => _reloadDuration;
}
