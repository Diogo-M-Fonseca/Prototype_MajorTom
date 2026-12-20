using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private PlayerHealth _playerHealth;

    [Header("Objectives")]
    [Tooltip("O nível é ganho quando todas as fases de objetivos estiverem concluídas.")]
    [SerializeField] private LevelObjectiveManager _objectiveManager;

    [Header("Victory")]
    [SerializeField] private GameObject _victoryPanel;
    [SerializeField] private Behaviour[] _gameplayBehaviourToDisableOnVictory;

    [Header("Defeat")]
    [SerializeField] private GameObject _defeatPanel;
    [SerializeField] private Behaviour[] _gameplayBehaviourToDisableOnDefeat;
    [SerializeField] private GameObject _playerShipToDisableOnDefeat;

    [Header("Transition")]
    [SerializeField] private float _slowDownDuration = 1.5f;
    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    private bool _gameEnded;
    public static LevelManager Instance { get; private set; }
    public bool HasEnded => _gameEnded;

    /// <summary>
    /// Verdadeiro enquanto o jogo está em pausa (menu de definições aberto).
    /// </summary>
    public bool IsPaused { get; private set; }

    /// <summary>
    /// Disparado uma vez quando o nível é ganho (outros sistemas, como recompensas, escutam isto).
    /// </summary>
    public event System.Action OnLevelCompleted;

    /// <summary>
    /// Disparado uma vez quando o jogador perde.
    /// </summary>
    public event System.Action OnLevelFailed;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (_objectiveManager != null)
            _objectiveManager.OnAllObjectivesCompleted += CompleteLevel;

        BindPlayer();
    }

    private void OnDisable()
    {
        if (_objectiveManager != null)
            _objectiveManager.OnAllObjectivesCompleted -= CompleteLevel;

        if (_playerHealth != null)
            _playerHealth.OnDied -= HandlePlayerDied;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (_playerHealth == null)
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
            BindPlayer();
        }

        if (_objectiveManager == null)
        {
            Debug.LogError("LevelManager: falta atribuir o LevelObjectiveManager.", this);
            return;
        }

        if (_objectiveManager.IsComplete)
            CompleteLevel();
    }

    private void BindPlayer()
    {
        if (_playerHealth == null)
            return;

        _playerHealth.OnDied -= HandlePlayerDied;
        _playerHealth.OnDied += HandlePlayerDied;
    }

    private void CompleteLevel()
    {
        if (_gameEnded)
            return;

        _gameEnded = true;
        OnLevelCompleted?.Invoke();
        EndGame(_victoryPanel, _gameplayBehaviourToDisableOnVictory, null);
    }

    private void HandlePlayerDied()
    {
        if (_gameEnded)
            return;

        _gameEnded = true;
        OnLevelFailed?.Invoke();
        EndGame(_defeatPanel, _gameplayBehaviourToDisableOnDefeat, _playerShipToDisableOnDefeat);
    }

    private void EndGame(GameObject panel, Behaviour[] behavioursToDisable, GameObject shipToDisable)
    {
        IsPaused = false;

        if (panel != null)
            panel.SetActive(true);

        if (behavioursToDisable != null)
        {
            foreach (Behaviour behaviour in behavioursToDisable)
            {
                if (behaviour != null)
                    behaviour.enabled = false;
            }
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        StartCoroutine(EndSequence(panel, shipToDisable));
    }

    private IEnumerator EndSequence(GameObject panel, GameObject shipToDisable)
    {
        float elapsedTime = 0f;
        float initialTimeScale = Time.timeScale;

        while (elapsedTime < _slowDownDuration)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            elapsedTime += Time.unscaledDeltaTime;
            float progress = elapsedTime / _slowDownDuration;
            Time.timeScale = Mathf.Lerp(initialTimeScale, 0f, progress);
            yield return null;
        }

        Time.timeScale = 0f;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (panel != null)
            panel.SetActive(true);

        if (shipToDisable != null)
            shipToDisable.SetActive(false);
    }

    /// <summary>
    /// Pausa o jogo (timeScale = 0). Ignorado se o nível já terminou ou já está em pausa.
    /// </summary>
    public void Pause()
    {
        if (_gameEnded || IsPaused)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
    }

    /// <summary>
    /// Retoma o jogo (timeScale = 1). Nunca interfere com a sequência de fim de nível.
    /// </summary>
    public void Resume()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        if (!_gameEnded)
            Time.timeScale = 1f;
    }

    /// <summary>
    /// Recarrega a cena atual.
    /// </summary>
    public void RestartLevel()
    {
        StopAllCoroutines();
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Volta ao menu principal.
    /// </summary>
    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(_mainMenuSceneName);
    }

    public void DebugCompleteLevel()
    {
        CompleteLevel();
    }
}