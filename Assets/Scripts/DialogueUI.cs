using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [Tooltip("Caixa do diálogo. Tem de ser um filho, não este objeto.")]
    [SerializeField] private GameObject _panel;

    [Tooltip("Nome de quem fala.")]
    [SerializeField] private TMP_Text _speakerLabel;

    [Tooltip("Texto da fala.")]
    [SerializeField] private TMP_Text _textLabel;

    [Tooltip("Retrato (opcional).")]
    [SerializeField] private Image _portrait;

    [Tooltip("Aviso para avançar, só visível quando o diálogo prende o player (opcional).")]
    [SerializeField] private GameObject _advanceHint;

    [Header("Aspeto")]
    [Tooltip("Imagens da caixa (fundo e molduras).")]
    [SerializeField] private DialogueStyle _style;

    [Tooltip("Imagem do fundo.")]
    [SerializeField] private Image _background;

    [Tooltip("Imagem da moldura, por cima do fundo e do retrato.")]
    [SerializeField] private Image _frame;

    [Header("Ritmo")]
    [Tooltip("Letras por segundo a aparecer no texto.")]
    [SerializeField, Min(1f)] private float _charactersPerSecond = 40f;

    [Tooltip("Segundos de intervalo entre um diálogo desaparecer e o seguinte aparecer.")]
    [SerializeField, Min(0f)] private float _cooldown = 1f;

    [Header("Avanço automático")]
    [Tooltip("Segundos mínimos de cada fala quando o diálogo não prende o player.")]
    [SerializeField, Min(0f)] private float _baseDuration = 2f;

    [Tooltip("Segundos extra por cada letra.")]
    [SerializeField, Min(0f)] private float _secondsPerCharacter = 0.05f;

    // Evita que o clique que estava a ser dado salte a primeira fala.
    private const float InputDelay = 0.3f;

    private readonly Queue<DialogueData> _queue = new Queue<DialogueData>();
    private DialogueData _current;
    private InputAction _click;
    private InputAction _submit;
    private int _lineIndex;
    private float _timeLeft;
    private float _inputAllowedAt;
    private float _cooldownLeft;
    private float _revealed;
    private int _totalCharacters;

    private bool IsTyping => _revealed < _totalCharacters;

    /// <summary>
    /// Esconde a caixa.
    /// </summary>
    private void Awake()
    {
        if (_panel == null || _textLabel == null)
        {
            Debug.LogError($"{name}: faltam referências da UI de diálogo.", this);
            enabled = false;
            return;
        }

        _panel.SetActive(false);
    }

    /// <summary>
    /// Obtém as ações de input.
    /// </summary>
    private void OnEnable()
    {
        _click = ProjectInput.Get("UI/Click", this);
        _submit = ProjectInput.Get("UI/Submit", this);
    }

    /// <summary>
    /// Mostra um diálogo, ou põe-no em fila se já houver um a decorrer.
    /// </summary>
    public void Play(DialogueData dialogue)
    {
        if (!enabled || dialogue == null || dialogue.Lines == null || dialogue.Lines.Length == 0)
            return;

        if (LevelManager.Instance != null && LevelManager.Instance.HasEnded)
            return;

        if (_current != null || _cooldownLeft > 0f || _queue.Count > 0)
        {
            _queue.Enqueue(dialogue);
            return;
        }

        Begin(dialogue);
    }

    /// <summary>
    /// Escreve o texto, avança as falas e trata o intervalo entre diálogos.
    /// </summary>
    private void Update()
    {
        LevelManager level = LevelManager.Instance;

        // O nível acabou: o ecrã final manda no tempo, o diálogo só desaparece.
        if (level != null && level.HasEnded)
        {
            _queue.Clear();
            _current = null;
            _panel.SetActive(false);
            return;
        }

        if (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen)
        {
            _inputAllowedAt = Time.unscaledTime + InputDelay;
            return;
        }

        if (_current == null)
        {
            WaitForNext();
            return;
        }

        // Fechar o menu de pausa retoma o jogo, por isso volta a parar.
        if (_current.BlocksPlayer && level != null && !level.IsPaused)
            level.Pause();

        bool pressed = Time.unscaledTime >= _inputAllowedAt
            && ((_click != null && _click.WasPressedThisFrame())
                || (_submit != null && _submit.WasPressedThisFrame()));

        if (IsTyping)
        {
            // Um clique mostra o resto do texto de uma vez.
            Reveal(pressed ? _totalCharacters : _revealed + _charactersPerSecond * Time.unscaledDeltaTime);
            return;
        }

        if (_current.BlocksPlayer)
        {
            if (pressed)
                NextLine();
        }
        else
        {
            _timeLeft -= Time.deltaTime;

            if (_timeLeft <= 0f)
                NextLine();
        }
    }

    /// <summary>
    /// Conta o intervalo e começa o diálogo que estiver em fila.
    /// </summary>
    private void WaitForNext()
    {
        if (_cooldownLeft > 0f)
        {
            _cooldownLeft -= Time.deltaTime;
            return;
        }

        if (_queue.Count > 0)
            Begin(_queue.Dequeue());
    }

    /// <summary>
    /// Mostra as primeiras letras do texto.
    /// </summary>
    private void Reveal(float characters)
    {
        _revealed = Mathf.Min(characters, _totalCharacters);
        _textLabel.maxVisibleCharacters = (int)_revealed;

        // O aviso para continuar só aparece com o texto completo.
        if (_advanceHint != null)
            _advanceHint.SetActive(_current.BlocksPlayer && !IsTyping);
    }

    /// <summary>
    /// Começa um diálogo.
    /// </summary>
    private void Begin(DialogueData dialogue)
    {
        _current = dialogue;
        _lineIndex = 0;
        _inputAllowedAt = Time.unscaledTime + InputDelay;
        _panel.SetActive(true);

        if (dialogue.BlocksPlayer && LevelManager.Instance != null)
            LevelManager.Instance.Pause();

        ShowLine();
    }

    /// <summary>
    /// Passa à fala seguinte ou termina.
    /// </summary>
    private void NextLine()
    {
        _lineIndex++;

        if (_lineIndex < _current.Lines.Length)
        {
            ShowLine();
            return;
        }

        bool wasBlocking = _current.BlocksPlayer;
        _current = null;
        _panel.SetActive(false);

        if (wasBlocking && LevelManager.Instance != null)
            LevelManager.Instance.Resume();

        _cooldownLeft = _cooldown;
    }

    /// <summary>
    /// Escreve a fala atual na caixa.
    /// </summary>
    private void ShowLine()
    {
        DialogueLine line = _current.Lines[_lineIndex];

        _textLabel.text = line.Text;

        if (_style != null)
        {
            if (_background != null)
                _background.sprite = _style.Background;

            if (_frame != null)
                _frame.sprite = _style.FrameFor(line.Side);
        }

        if (_speakerLabel != null)
            _speakerLabel.text = line.Speaker;

        if (_portrait != null)
        {
            _portrait.sprite = line.Portrait;
            _portrait.enabled = line.Portrait != null;
        }

        // Conta as letras visíveis antes de começar a escrever.
        _textLabel.maxVisibleCharacters = int.MaxValue;
        _textLabel.ForceMeshUpdate();
        _totalCharacters = _textLabel.textInfo.characterCount;
        Reveal(0f);

        _timeLeft = _baseDuration + _secondsPerCharacter * (line.Text != null ? line.Text.Length : 0);
    }
}