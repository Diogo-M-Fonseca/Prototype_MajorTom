using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("GameObject que contém o parent e os inimigos filhos. " +
                 "Deve estar desactivado na cena e é activado quando o KillEnemiesObjective começar e o jogador entrar no trigger.")]
    [SerializeField] private GameObject _enemyGroup;

    [Header("Spawn")]
    [Tooltip("Raio à volta do jogador onde os inimigos aparecem.")]
    [SerializeField, Min(1f)] private float _spawnRadius = 60f;

    [Tooltip("Se ligado, cada inimigo fica virado para o jogador quando spawna.")]
    [SerializeField] private bool _facePlayer = true;

    private EnemyHealth[] _enemies;
    private Transform _playerTransform;
    private bool _playerInside;
    private bool _spawned;
    private bool _armed;

    /// <summary>
    /// Inimigos ainda vivos desde que o flock foi ativado.
    /// </summary>
    public int AliveCount { get; private set; }

    /// <summary>
    /// Total de inimigos ativados no spawn. Fixo: não diminui quando os inimigos morrem.
    /// </summary>
    public int TotalCount { get; private set; }

    public event Action<int, int> OnProgressChanged;
    public event Action OnAllDefeated;

    /// <summary>
    /// Os inimigos foram ativados; o argumento é o total.
    /// </summary>
    public event Action<int> OnSpawned;

    /// <summary>
    /// Um inimigo morreu.
    /// </summary>
    public event Action OnEnemyDied;

    private void Awake()
    {
        if (_enemyGroup == gameObject)
        {
            Debug.LogError(
                $"{name}: o EnemySpawner e o Flock Group não podem ser o mesmo GameObject " +
                $"(activá-lo desactivaria o próprio spawner).",
                this);
        }

        if (_enemyGroup != null)
            _enemies = _enemyGroup.GetComponentsInChildren<EnemyHealth>(true);
    }

    private void OnDisable()
    {
        if (_enemies != null)
        {
            for (int i = 0; i < _enemies.Length; i++)
            {
                if (_enemies[i] != null)
                    _enemies[i].OnDied -= HandleEnemyDied;
            }
        }
    }

    /// <summary>
    /// Chamado por um KillEnemiesObjective quando começa. O spawn só acontece depois disto.
    /// </summary>
    public void Arm()
    {
        _armed = true;
        TrySpawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        _playerInside = true;
        _playerTransform = other.attachedRigidbody != null
            ? other.attachedRigidbody.transform
            : other.transform;

        TrySpawn();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;

        _playerInside = false;
    }

    private bool IsPlayer(Collider other)
    {
        Transform root = other.attachedRigidbody != null
            ? other.attachedRigidbody.transform
            : other.transform;

        return root.GetComponentInParent<PlayerHealth>() != null;
    }

    private Transform GetPlayer()
    {
        if (_playerTransform != null)
            return _playerTransform;

        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        _playerTransform = player != null ? player.transform : null;
        return _playerTransform;
    }

    private void TrySpawn()
    {
        if (_spawned || !_armed || !_playerInside)
            return;

        if (_enemyGroup == null)
        {
            Debug.LogError($"{name}: falta o Flock Group.", this);
            return;
        }

        _spawned = true;

        Transform player = GetPlayer();
        if (player != null)
            PositionFlockAroundPlayer(player);

        _enemyGroup.SetActive(true);

        if (_enemies == null)
            _enemies = _enemyGroup.GetComponentsInChildren<EnemyHealth>(true);

        int count = 0;

        for (int i = 0; i < _enemies.Length; i++)
        {
            EnemyHealth enemy = _enemies[i];

            if (enemy == null)
                continue;

            if (!enemy.isActiveAndEnabled)
                continue;

            enemy.OnDied += HandleEnemyDied;
            count++;
        }

        AliveCount = count;
        TotalCount = count;

        if (count == 0)
        {
            Debug.LogWarning($"{name}: o Flock Group não tem inimigos activos.", this);
            OnSpawned?.Invoke(0);
            OnAllDefeated?.Invoke();
            return;
        }

        OnProgressChanged?.Invoke(0, AliveCount);
        OnSpawned?.Invoke(TotalCount);
    }

    private void PositionFlockAroundPlayer(Transform player)
    {
        if (player == null || _enemies == null)
            return;

        Flock flock = _enemyGroup.GetComponent<Flock>();
        if (flock == null)
            flock = _enemyGroup.GetComponentInChildren<Flock>();

        if (flock != null)
        {
            flock.SetTarget(player);
            Debug.Log("[EnemySpawner] Flock.Target = player", this);
        }
        else
        {
            Debug.LogWarning("[EnemySpawner] _flockGroup não tem componente Flock. O alvo não vai ser definido globalmente.", this);
        }

        int placed = 0;

        for (int i = 0; i < _enemies.Length; i++)
        {
            EnemyHealth enemy = _enemies[i];

            if (enemy == null)
                continue;

            Vector3 direction = UnityEngine.Random.onUnitSphere;
            if (direction.sqrMagnitude < 0.01f)
                direction = Vector3.forward;

            Vector3 spawnPosition = player.position + direction.normalized * _spawnRadius;
            enemy.transform.position = spawnPosition;

            if (_facePlayer)
            {
                Vector3 toPlayer = player.position - spawnPosition;
                if (toPlayer.sqrMagnitude > 0.01f)
                    enemy.transform.rotation = Quaternion.LookRotation(toPlayer);
            }

            SteeringAgent agent = enemy.GetComponentInChildren<SteeringAgent>();
            if (agent != null)
            {
                agent.SetTarget(player);

                if (flock != null)
                    agent.JoinFlock(flock);
            }

            placed++;
        }

        Debug.Log($"[EnemySpawner] {placed} inimigos posicionados à volta do jogador (raio {_spawnRadius}) com alvo definido.", this);
    }

    private void HandleEnemyDied()
    {
        AliveCount = Mathf.Max(0, AliveCount - 1);
        OnProgressChanged?.Invoke(TotalCount - AliveCount, TotalCount);

        OnEnemyDied?.Invoke();

        if (AliveCount <= 0)
            OnAllDefeated?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.35f);

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            if (col is BoxCollider box)
                Gizmos.DrawWireCube(box.center, box.size);
            else if (col is SphereCollider sphere)
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }

        if (Application.isPlaying && _spawned && _playerTransform != null)
        {
            Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(_playerTransform.position, _spawnRadius);
        }
    }
}