using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class SettingsUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject _settingsPanel;
    [SerializeField] private Slider _volumeSlider;
    [Tooltip("Volume da música.")]
    [SerializeField] private Slider _musicSlider;
    [Tooltip("Volume dos efeitos.")]
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Slider _sensitivitySlider;

    [Header("Buttons")]
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _mainMenuButton;

    [Header("Configurações do Menu")]
    [Tooltip("Se for verdade, o jogo pausa quando as settings abrem. Desligar no Main Menu.")]
    [SerializeField] private bool _isPauseMenu = true;

    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    private bool _isOpen;
    private bool _wasCursorLocked;

    public static SettingsUI Instance { get; private set; }
    public bool IsOpen => _isOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private InputAction _cancel;

    private void OnEnable()
    {
        Instance = this;
        _cancel = ProjectInput.Get("UI/Cancel", this);
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (_volumeSlider != null)
        {
            _volumeSlider.value = GameSettings.Volume;
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (_musicSlider != null)
        {
            _musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            _musicSlider.onValueChanged.AddListener(value => GameSettings.MusicVolume = value);
        }

        if (_sfxSlider != null)
        {
            _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            _sfxSlider.onValueChanged.AddListener(value => GameSettings.SfxVolume = value);
        }

        if (_sensitivitySlider != null)
        {
            _sensitivitySlider.value = GameSettings.MouseSensitivity;
            _sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }

        if (_closeButton != null)
            _closeButton.onClick.AddListener(Close);

        if (_mainMenuButton != null)
            _mainMenuButton.onClick.AddListener(GoToMainMenu);

        if (_settingsPanel != null)
            _settingsPanel.SetActive(false);
    }

    private void Update()
    {
        if (_cancel == null || !_cancel.WasPressedThisFrame())
            return;

        if (!_isOpen && IsGameEnded())
            return;

        if (_isOpen)
            Close();
        else
            Open();
    }

    public void Open()
    {
        if (_isOpen) return;

        if (IsGameEnded()) return;

        _isOpen = true;

        if (_settingsPanel != null)
            _settingsPanel.SetActive(true);

        if (_isPauseMenu)
        {
            if (LevelManager.Instance != null)
                LevelManager.Instance.Pause();

            _wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;

        if (_settingsPanel != null)
            _settingsPanel.SetActive(false);

        if (_isPauseMenu)
        {
            if (LevelManager.Instance != null)
                LevelManager.Instance.Resume();

            if (_wasCursorLocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    private bool IsGameEnded()
    {

        return LevelManager.Instance != null && LevelManager.Instance.HasEnded;
    }

    private void GoToMainMenu()
    {
        if (LevelManager.Instance != null)
            LevelManager.Instance.ReturnToMainMenu();
        else
            SceneManager.LoadScene(_mainMenuSceneName);
    }

    private void OnVolumeChanged(float value)
    {
        GameSettings.Volume = value;
    }

    private void OnSensitivityChanged(float value)
    {
        GameSettings.MouseSensitivity = value;

        SpaceshipController ship = FindFirstObjectByType<SpaceshipController>();
        if (ship != null)
            ship.SetMouseSensitivity(value);
    }
}