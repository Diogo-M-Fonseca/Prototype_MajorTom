using UnityEngine;

public class KillEnemiesObjective : Objective
{
    [SerializeField] private KillCountMode _mode = KillCountMode.FixedCount;

    [Tooltip("Só usado em FixedCount. Tem de ser menor ou igual ao número de inimigos do spawner.")]
    [SerializeField, Min(1)] private int _count = 30;

    [SerializeField] private EnemySpawner _spawner;

    [Tooltip("Satélite marcado no radar como objetivo até os inimigos aparecerem (opcional).")]
    [SerializeField] private Transform _satellite;

    private bool _spawned;

    public override Transform RadarTarget => IsActive && !_spawned ? _satellite : null;

    protected override string TargetText =>
        _mode == KillCountMode.AllSpawned && !_spawned ? "?" : base.TargetText;

    protected override void OnActivated()
    {
        if (_spawner == null)
        {
            Debug.LogError($"{name}: falta o EnemySpawner.", this);
            return;
        }

        _spawner.OnSpawned += HandleSpawned;
        _spawner.OnEnemyDied += HandleEnemyDied;
        _spawner.OnAllDefeated += HandleAllDefeated;

        if (_mode == KillCountMode.FixedCount)
            SetTarget(_count);

        _spawner.Arm();
    }

    protected override void OnDeactivated()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (_spawner == null)
            return;

        _spawner.OnSpawned -= HandleSpawned;
        _spawner.OnEnemyDied -= HandleEnemyDied;
        _spawner.OnAllDefeated -= HandleAllDefeated;
    }

    private void HandleSpawned(int total)
    {
        _spawned = true;

        if (_mode == KillCountMode.AllSpawned)
        {
            if (total <= 0)
                Complete();
            else
                SetTarget(total);

            return;
        }

        if (total < _count)
        {
            Debug.LogWarning(
                $"{name}: o objetivo pede {_count} inimigos mas o spawner só tem {total}; o nível não pode ser ganho.",
                this);
        }
    }

    private void HandleEnemyDied()
    {
        AddProgress(1);
    }

    private void HandleAllDefeated()
    {
        if (!IsComplete && _mode == KillCountMode.FixedCount)
            Debug.LogWarning($"{name}: acabaram os inimigos do spawner antes de chegar a {_count} mortes.", this);
    }
}