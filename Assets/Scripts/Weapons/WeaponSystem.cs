using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class WeaponSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ProjectilePool _projectilePool;
    [SerializeField] private AudioSource _audioSource;

    [Header("Multiplicadores da nave")]
    [Tooltip("Aplicados a todas as armas desta nave (ex.: inimigos com dano ×0.5). Os upgrades do hangar somam-se a estes.")]
    [SerializeField] private WeaponModifier[] _modifiers;

    private WeaponMount[] _mounts;
    private List<WeaponModifier>[] _mountUpgrades;
    private int[] _groupOfMount;
    private int _groupCount;

    private Transform _shipTransform;
    private Rigidbody _shipBody;
    private ShipBoost _shipBoost;
    private SpaceshipController _ship;
    private Vector3 _lastShipPosition;
    private Vector3 _shipVelocity;

    public ProjectilePool ProjectilePool => _projectilePool;
    public AudioSource AudioSource => _audioSource;
    public IReadOnlyList<WeaponMount> Mounts => _mounts;

    /// <summary>
    /// Velocidade da nave, herdada pelos projéteis.
    /// </summary>
    public Vector3 ShooterVelocity => _shipVelocity;

    /// <summary>
    /// Multiplicador de velocidade dos projéteis causado pelo boost.
    /// </summary>
    public float SpeedMultiplier => _shipBoost != null ? _shipBoost.CurrentMultiplier : 1f;

    /// <summary>
    /// Número de grupos de armas (1 se todas forem iguais).
    /// </summary>
    public int GroupCount => _groupCount;

    /// <summary>
    /// Primeira arma montada: referência para a mira e para a IA.
    /// </summary>
    public Weapon PrimaryWeapon
    {
        get
        {
            if (_mounts == null)
                return null;

            foreach (WeaponMount mount in _mounts)
            {
                if (mount != null && mount.Weapon != null)
                    return mount.Weapon;
            }

            return null;
        }
    }

    /// <summary>
    /// Ponto de disparo da primeira montagem.
    /// </summary>
    public Transform FiringPoint =>
        _mounts != null && _mounts.Length > 0 && _mounts[0] != null ? _mounts[0].FiringPoint : null;

    /// <summary>
    /// Velocidade do projétil da arma principal, já com o boost. Zero se não disparar projéteis.
    /// </summary>
    public float PrimaryProjectileSpeed
    {
        get
        {
            Weapon weapon = PrimaryWeapon;
            return weapon != null && weapon.Data.WeaponBehaviour.FiresProjectiles
                ? weapon.Stats.Get(WeaponStatKey.ProjectileSpeed) * SpeedMultiplier
                : 0f;
        }
    }

    /// <summary>
    /// Alcance da arma principal. Zero se não houver arma.
    /// </summary>
    public float PrimaryRange
    {
        get
        {
            Weapon weapon = PrimaryWeapon;
            return weapon != null ? weapon.Stats.Get(WeaponStatKey.Range) : 0f;
        }
    }

    /// <summary>
    /// As armas foram criadas ou trocadas.
    /// </summary>
    public event Action OnWeaponsChanged;

    private void Awake()
    {
        // Os tiros saem pelo canal de efeitos.
        if (_audioSource != null && _audioSource.outputAudioMixerGroup == null)
            _audioSource.outputAudioMixerGroup = GameAudio.SfxGroup;

        Rigidbody body = GetComponentInParent<Rigidbody>();
        _shipTransform = body != null ? body.transform : transform.root;
        _shipBody = body;
        _lastShipPosition = _shipTransform.position;

        _shipBoost = _shipTransform.GetComponentInChildren<ShipBoost>();
        _ship = _shipTransform.GetComponentInParent<SpaceshipController>();

        if (_ship == null)
            _ship = _shipTransform.GetComponentInChildren<SpaceshipController>();

        if (_projectilePool == null)
            Debug.LogWarning($"{name}: o WeaponSystem não tem ProjectilePool; as armas de projétil não vão disparar.", this);

        _mounts = GetComponentsInChildren<WeaponMount>(true);
        _mountUpgrades = new List<WeaponModifier>[_mounts.Length];

        for (int i = 0; i < _mounts.Length; i++)
        {
            _mountUpgrades[i] = new List<WeaponModifier>();
            BuildWeapon(i, _mounts[i].DefaultWeapon);
        }

        RebuildGroups();
    }

    private void OnEnable()
    {
        EquipAll();
    }

    private void OnDisable()
    {
        if (_mounts == null)
            return;

        foreach (WeaponMount mount in _mounts)
            mount?.Weapon?.Unequip();
    }

    private void OnDestroy()
    {
        if (_mounts == null)
            return;

        foreach (WeaponMount mount in _mounts)
        {
            mount?.Weapon?.Dispose();

            if (mount != null)
                mount.Weapon = null;
        }
    }

    private void Update()
    {
        if (Time.deltaTime > 0f)
        {
            _shipVelocity = _shipBody != null
                ? _shipBody.linearVelocity
                : (_shipTransform.position - _lastShipPosition) / Time.deltaTime;
            _lastShipPosition = _shipTransform.position;
        }

        foreach (WeaponMount mount in _mounts)
            mount?.Weapon?.Tick(Time.deltaTime);
    }

    private void EquipAll()
    {
        if (_mounts == null)
            return;

        foreach (WeaponMount mount in _mounts)
            mount?.Weapon?.Equip();
    }

    /// <summary>
    /// Troca a arma de uma montagem, com os upgrades escolhidos no hangar. Passar null tira a arma.
    /// </summary>
    public void SetWeapon(int mountIndex, WeaponData data, IReadOnlyList<WeaponUpgrade> upgrades = null)
    {
        if (_mounts == null || mountIndex < 0 || mountIndex >= _mounts.Length)
            return;

        List<WeaponModifier> list = _mountUpgrades[mountIndex];
        list.Clear();

        if (upgrades != null)
        {
            foreach (WeaponUpgrade upgrade in upgrades)
            {
                if (upgrade != null)
                    list.AddRange(upgrade.Modifiers);
            }
        }

        BuildWeapon(mountIndex, data);
        RebuildGroups();

        if (isActiveAndEnabled)
            _mounts[mountIndex].Weapon?.Equip();

        OnWeaponsChanged?.Invoke();
    }

    private void BuildWeapon(int index, WeaponData data)
    {
        WeaponMount mount = _mounts[index];

        mount.Weapon?.Dispose();
        mount.Weapon = null;

        if (data == null)
            return;

        if (data.WeaponBehaviour == null)
        {
            Debug.LogWarning($"{name}: a arma '{data.name}' na montagem '{mount.name}' não tem comportamento.", this);
            return;
        }

        List<WeaponModifier> modifiers = new List<WeaponModifier>();

        if (_modifiers != null)
            modifiers.AddRange(_modifiers);

        modifiers.AddRange(_mountUpgrades[index]);

        mount.Weapon = new Weapon(data, mount, this, modifiers);
    }

    private void RebuildGroups()
    {
        _groupOfMount = new int[_mounts.Length];
        List<WeaponData> groups = new List<WeaponData>();

        for (int i = 0; i < _mounts.Length; i++)
        {
            Weapon weapon = _mounts[i].Weapon;

            if (weapon == null)
            {
                _groupOfMount[i] = -1;
                continue;
            }

            int group = groups.IndexOf(weapon.Data);

            if (group < 0)
            {
                groups.Add(weapon.Data);
                group = groups.Count - 1;
            }

            _groupOfMount[i] = group;
        }

        _groupCount = groups.Count;
    }

    /// <summary>
    /// Liga ou desliga o gatilho de todas as armas de um grupo.
    /// </summary>
    public void SetGroupFiring(int group, bool held)
    {
        for (int i = 0; i < _mounts.Length; i++)
        {
            if (_groupOfMount[i] == group)
                _mounts[i].Weapon?.SetTrigger(held);
        }
    }

    /// <summary>
    /// Liga ou desliga o gatilho de todas as armas.
    /// </summary>
    public void SetFiring(bool held)
    {
        foreach (WeaponMount mount in _mounts)
            mount?.Weapon?.SetTrigger(held);
    }

    public void Reload()
    {
        foreach (WeaponMount mount in _mounts)
            mount?.Weapon?.Reload();
    }

    /// <summary>
    /// Limita a velocidade e a viragem da nave (usado pelo laser enquanto carrega e dispara).
    /// </summary>
    public void SetMovementLimit(float speedFraction, float turnScale)
    {
        if (_ship == null)
            return;

        if (speedFraction >= 0.999f && turnScale >= 0.999f)
            _ship.ClearMovementLimit();
        else
            _ship.SetMovementLimit(speedFraction, turnScale);
    }
}
