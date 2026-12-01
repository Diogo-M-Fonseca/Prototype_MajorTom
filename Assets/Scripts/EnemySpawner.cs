using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelObjectiveManager _objectives;

    [Tooltip("GameObject que contém o Flock e os inimigos filhos. " +
             "Deve estar desactivado na cena e é activado quando o objectivo for KillEnemies.")]
    [SerializeField] private GameObject _flockGroup;

    [Header("Trigger")]
    [Tooltip("Só activa o flock se o jogador estiver dentro da área e o objectivo actual for KillEnemies.")]
    [SerializeField] private string _playerTag = "Player";

    private EnemyHealth[] _enemies;
    private bool _playerInside;
    private bool _spawned;

    public int AliveCount { get; private set; }

    public event Action<int, int> OnProgressChanged;
    public event Action OnAllDefeated;

    private void Awake()
    {
        if (_flockGroup == gameObject)
        {
            Debug.LogError(
                $"{name}: o EnemySpawner e o Flock Group não podem ser o mesmo GameObject " +
                $"(activá-lo desactivaria o próprio spawner).",
                this);
        }

        if (_flockGroup != null)
            _enemies = _flockGroup.GetComponentsInChildren<EnemyHealth>(true);
    }

    private void OnEnable()
    {
        if (_objectives != null)
            _objectives.OnObjectiveChanged += HandleObjectiveChanged;
    }

    private void OnDisable()
    {
        if (_objectives != null)
            _objectives.OnObjectiveChanged -= HandleObjectiveChanged;

        if (_enemies != null)
        {
            for (int i = 0; i < _enemies.Length; i++)
            {
                if (_enemies[i] != null)
                    _enemies[i].OnDied -= HandleEnemyDied;
            }
        }
    }

    private void HandleObjectiveChanged(ObjectiveData objective)
    {
        TrySpawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        _playerInside = true;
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
        if (other.CompareTag(_playerTag))
            return true;

        Transform root = other.attachedRigidbody != null
            ? other.attachedRigidbody.transform
            : other.transform;

        return root.GetComponentInParent<SpaceshipController>() != null;
    }

    private void TrySpawn()
    {
        if (_spawned || !_playerInside)
            return;

        if (_objectives == null)
        {
            Debug.LogWarning($"{name}: EnemySpawner sem LevelObjectiveManager — não vai activar o flock.", this);
            return;
        }

        if (!_objectives.HasActiveObjective)
            return;

        if (_objectives.Current.Type != LevelObjectiveType.KillEnemies)
            return;

        if (_flockGroup == null)
        {
            Debug.LogError($"{name}: falta o Flock Group.", this);
            return;
        }

        _spawned = true;

        // Activa o grupo ANTES de subscrever, para que os inimigos fiquem
        // activeInHierarchy=true e possamos filtrar os que contam.
        _flockGroup.SetActive(true);

        if (_enemies == null)
            _enemies = _flockGroup.GetComponentsInChildren<EnemyHealth>(true);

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

        if (count == 0)
        {
            Debug.LogWarning($"{name}: o Flock Group não tem inimigos activos.", this);
            OnAllDefeated?.Invoke();
            return;
        }

        OnProgressChanged?.Invoke(0, AliveCount);
    }

    private void HandleEnemyDied()
    {
        AliveCount = Mathf.Max(0, AliveCount - 1);
        OnProgressChanged?.Invoke(AliveCount > 0 ? CountTotal() - AliveCount : 0, CountTotal());

        if (_objectives != null)
            _objectives.ReportEnemyKilled();

        if (AliveCount <= 0)
            OnAllDefeated?.Invoke();
    }

    private int CountTotal()
    {
        if (_enemies == null)
            return 0;

        int total = 0;

        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i] != null)
                total++;
        }

        return total;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, 40f);
    }
}