using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class DialogueManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueView _view;
    [SerializeField] private AudioSource _voiceSource;

    [Header("Biblioteca (opcional, para chamar por id)")]
    [SerializeField] private DialogueData[] _library;

    [Header("Input")]
    [Tooltip("Opcional. Se vazio usa Espaço / Enter / Clique esquerdo.")]
    [SerializeField] private InputActionReference _advance;

    [Header("Typewriter")]
    [SerializeField, Min(1f)] private float _charsPerSecond = 40f;

    public static DialogueManager Instance { get; private set; }

    public static bool IsPlaying => Instance != null && Instance._current != null;

    public event Action<DialogueData> OnDialogueStarted;
    public event Action<DialogueData, DialogueLine, int> OnLineShown; // data, linha, índice
    public event Action<DialogueData> OnDialogueEnded;

    private struct Request
    {
        public DialogueData data;
        public Action onFinished;
    }

    private readonly Queue<Request> _queue = new();
    private Action _currentCallback;
    private readonly HashSet<string> _played = new();
    private DialogueData _current;
    private Coroutine _routine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable() { if (_advance != null) _advance.action.Enable(); }
    private void OnDisable() { if (_advance != null) _advance.action.Disable(); }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public bool HasPlayed(DialogueData data) => data != null && _played.Contains(data.Id);

    /// <summary>Toca um diálogo por id (tem de estar na Library). Devolve false se ignorado.</summary>
    public bool Play(string id, Action onFinished = null)
    {
        foreach (var d in _library)
            if (d != null && d.Id == id) return Play(d, onFinished);
        Debug.LogWarning($"DialogueManager: id '{id}' não encontrado na Library.");
        return false;
    }

    /// <summary>Toca (ou põe em fila) um diálogo. Devolve false se ignorado.
    /// onFinished é chamado quando o diálogo acaba (ou é interrompido).</summary>
    public bool Play(DialogueData data, Action onFinished = null)
    {
        if (data == null || data.Lines == null || data.Lines.Length == 0) return false;
        if (data.PlayOnce && _played.Contains(data.Id)) return false;

        if (_current == null) { Begin(data, onFinished); return true; }

        if (data.Priority > _current.Priority)
        {
            _queue.Clear();
            StopCoroutine(_routine);
            Finish(startNext: false);
            Begin(data, onFinished);
        }
        else if (_current != data)
        {
            _queue.Enqueue(new Request { data = data, onFinished = onFinished });
        }
        return true;
    }

    /// <summary>Termina o diálogo atual e limpa a fila.</summary>
    public void Stop()
    {
        if (_current == null) return;
        _queue.Clear();
        StopCoroutine(_routine);
        Finish();
    }

    public void ResetPlayedHistory() => _played.Clear();

    private void Begin(DialogueData data, Action onFinished)
    {
        _current = data;
        _currentCallback = onFinished;
        _played.Add(data.Id);
        _view.SetVisible(true);
        OnDialogueStarted?.Invoke(data);
        _routine = StartCoroutine(Run(data));
    }

    private IEnumerator Run(DialogueData data)
    {
        yield return null; // evita que o input que iniciou o diálogo salte a 1ª linha

        var lines = data.Lines;
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            _view.ShowLine(line.speaker, line.text);
            OnLineShown?.Invoke(data, line, i);

            if (_voiceSource != null && line.voice != null)
            {
                _voiceSource.Stop();
                _voiceSource.PlayOneShot(line.voice);
            }

            // Typewriter (primeiro input completa o texto)
            int total = _view.CharCount();
            float shown = 0f;
            while (shown < total)
            {
                shown += _charsPerSecond * Time.unscaledDeltaTime;
                _view.SetVisibleChars(Mathf.Min(total, Mathf.FloorToInt(shown)));
                if (AdvancePressed()) break;
                yield return null;
            }
            _view.SetVisibleChars(total);
            _view.SetContinueIcon(line.autoAdvanceDelay <= 0f);

            // Espera para avançar
            if (line.autoAdvanceDelay > 0f)
            {
                float t = 0f;
                while (t < line.autoAdvanceDelay && !AdvancePressed())
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            else
            {
                yield return null;
                while (!AdvancePressed()) yield return null;
            }
        }

        Finish();
    }

    private void Finish(bool startNext = true)
    {
        var ended = _current;
        var callback = _currentCallback;
        _currentCallback = null;
        _current = null;
        _routine = null;
        _view.SetVisible(false);
        if (_voiceSource != null) _voiceSource.Stop();
        OnDialogueEnded?.Invoke(ended);
        callback?.Invoke();

        if (startNext && _current == null && _queue.Count > 0)
        {
            var next = _queue.Dequeue();
            Begin(next.data, next.onFinished);
        }
    }

    private bool AdvancePressed()
    {
        if (_advance != null) return _advance.action.WasPressedThisFrame();
        return (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
    }

    public DialogueData Current => _current;
}
