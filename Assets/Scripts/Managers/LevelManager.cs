using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private LevelConfig _levelConfig;
    [SerializeField] private ScoreManager _scoreManager;
    [SerializeField] private PlayerHealth _playerHealth;

    [Header("Objectives")]
    [Tooltip("Se definido, o nível usa objectivos em vez de score. " +"O LevelConfig/ScoreManager ficam ignorados na condição de vitória.")]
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
        else if (_scoreManager != null)
            _scoreManager.OnScoreChanged += CheckLevelCompletion;

        BindPlayer();
    }

    private void OnDisable()
    {
        if (_objectiveManager != null)
            _objectiveManager.OnAllObjectivesCompleted -= CompleteLevel;
        else if (_scoreManager != null)
            _scoreManager.OnScoreChanged -= CheckLevelCompletion;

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

        if (_objectiveManager != null)
        {
            if (_objectiveManager.IsComplete)
                CompleteLevel();

            return;
        }

        if (_levelConfig == null || _scoreManager == null)
        {
            Debug.LogError("LevelManager: falta atribuir LevelConfig ou ScoreManager.", this);
            return;
        }

        CheckLevelCompletion(_scoreManager.CurrentScore);
    }

    private void BindPlayer()
    {
        if (_playerHealth == null)
            return;

        // Remove antes de adicionar para nunca ficar subscrito duas vezes.
        _playerHealth.OnDied -= HandlePlayerDied;
        _playerHealth.OnDied += HandlePlayerDied;
    }

    private void CheckLevelCompletion(int currentScore)
    {
        if (_gameEnded || _levelConfig == null)
            return;

        // Se há objectivos, o score não decide a vitória.
        if (_objectiveManager != null)
            return;

        if (currentScore >= _levelConfig.LevelScore)
            CompleteLevel();
    }

    private void CompleteLevel()
    {
        if (_gameEnded)
            return;

        _gameEnded = true;
        EndGame(_victoryPanel, _gameplayBehaviourToDisableOnVictory, null);
    }

    private void HandlePlayerDied()
    {
        if (_gameEnded)
            return;

        _gameEnded = true;
        EndGame(_defeatPanel, _gameplayBehaviourToDisableOnDefeat, _playerShipToDisableOnDefeat);
    }

    private void EndGame(GameObject panel, Behaviour[] behavioursToDisable, GameObject shipToDisable)
    {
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

    public void RestartLevel()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        SceneManager.LoadScene(_mainMenuSceneName);
    }

    public void DebugCompleteLevel()
    {
        CompleteLevel();
    }
}