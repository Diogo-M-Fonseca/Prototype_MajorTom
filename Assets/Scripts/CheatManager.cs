using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CheatManager : MonoBehaviour
{
    [Header("References (auto-preenchidas se vazias)")]
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private ResourceCollector _collector;
    [SerializeField] private LevelManager _levelManager;
    [SerializeField] private LevelObjectiveManager _objectives;

    [Header("Settings")]
    [SerializeField] private bool _enabled = true;
    [SerializeField] private int _resourceCheatAmount = 10;

    [Header("Feedback")]
    [SerializeField] private bool _logToConsole = true;

    private bool _invincible;

    private void Awake()
    {
        if (_playerHealth == null) _playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (_collector == null) _collector = FindFirstObjectByType<ResourceCollector>();
        if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();
        if (_objectives == null) _objectives = FindFirstObjectByType<LevelObjectiveManager>();
    }

    private void Update()
    {
        if (!_enabled) return;
        if (Time.timeScale <= 0f) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.jKey.wasPressedThisFrame) ToggleInvincible();
        if (kb.kKey.wasPressedThisFrame) GiveResources();
        if (kb.lKey.wasPressedThisFrame) KillAllEnemies();
        if (kb.semicolonKey.wasPressedThisFrame) RestartLevel();
        if (kb.periodKey.wasPressedThisFrame) WinLevel();
#endif
    }

    private void ToggleInvincible()
    {
        _invincible = !_invincible;

        if (_playerHealth != null)
            _playerHealth.SetInvincible(_invincible);

        Log($"Invincível: {(_invincible ? "ON" : "OFF")}");
    }

    private void GiveResources()
    {
        if (_collector == null)
        {
            Log("Sem ResourceCollector na cena.");
            return;
        }

        _collector.DebugAddResources(_resourceCheatAmount);
        Log($"+{_resourceCheatAmount} recursos. Total: {_collector.Count}");
    }

    private void KillAllEnemies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        int killed = 0;

        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy != null && enemy.isActiveAndEnabled)
            {
                enemy.TakeDamage(999999f);
                killed++;
            }
        }

        Log($"{killed} inimigos mortos.");
    }

    private void RestartLevel()
    {
        if (_levelManager != null)
        {
            _levelManager.RestartLevel();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void WinLevel()
    {
        if (_objectives != null)
        {
            _objectives.DebugCompleteAll();
            Log("Nível completo (via objetivos).");
            return;
        }

        if (_levelManager != null)
        {
            _levelManager.DebugCompleteLevel();
            Log("Nível completo (via LevelManager).");
            return;
        }

        Log("Sem LevelManager nem LevelObjectiveManager para completar.");
    }

    private void Log(string message)
    {
        if (_logToConsole)
            Debug.Log($"[Cheat] {message}");
    }
}