using UnityEngine;

public class GameAudioRunner : MonoBehaviour
{
    private AudioSource _source;
    private AudioClip _next;
    private float _fadeSeconds = 1f;

    /// <summary>
    /// Cria a fonte da música.
    /// </summary>
    private void Awake()
    {
        _source = gameObject.AddComponent<AudioSource>();
        _source.loop = true;
        _source.playOnAwake = false;
        _source.ignoreListenerPause = true;
        _source.volume = 0f;
        _source.outputAudioMixerGroup = GameAudio.MusicGroup;
    }

    /// <summary>
    /// O mixer só aceita volumes a partir do Start.
    /// </summary>
    private void Start()
    {
        GameAudio.ApplyVolumes();
    }

    /// <summary>
    /// Pede outra música.
    /// </summary>
    public void PlayMusic(AudioClip clip, float fadeSeconds)
    {
        _next = clip;
        _fadeSeconds = Mathf.Max(0.01f, fadeSeconds);
    }

    /// <summary>
    /// Baixa a música antiga, troca e sobe a nova. Funciona mesmo em pausa.
    /// </summary>
    private void Update()
    {
        float step = Time.unscaledDeltaTime / _fadeSeconds;

        if (_source.clip != _next)
        {
            _source.volume = Mathf.MoveTowards(_source.volume, 0f, step);

            if (_source.volume > 0f)
                return;

            _source.clip = _next;

            if (_next != null)
                _source.Play();

            return;
        }

        if (_source.clip != null)
            _source.volume = Mathf.MoveTowards(_source.volume, 1f, step);
    }
}
