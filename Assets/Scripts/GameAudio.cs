using UnityEngine;
using UnityEngine.Audio;

public static class GameAudio
{
    private static AudioConfig _config;
    private static GameAudioRunner _runner;

    public static AudioMixerGroup SfxGroup => Config != null ? Config.SfxGroup : null;
    public static AudioMixerGroup MusicGroup => Config != null ? Config.MusicGroup : null;

    private static AudioConfig Config
    {
        get
        {
            if (_config == null)
                _config = Resources.Load<AudioConfig>("AudioConfig");

            return _config;
        }
    }

    /// <summary>
    /// Toca um efeito numa posição do mundo, no canal SFX.
    /// </summary>
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null)
            return;

        GameObject sound = new GameObject("Sfx");
        sound.transform.position = position;


        AudioSource source = sound.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.outputAudioMixerGroup = SfxGroup;
        source.Play();

        Object.Destroy(sound, clip.length * Mathf.Max(Time.timeScale, 0.01f));
    }

    /// <summary>
    /// Muda a música com transição. A mesma música continua; null faz silêncio.
    /// </summary>
    public static void PlayMusic(AudioClip clip, float fadeSeconds = 1f)
    {
        EnsureRunner();
        _runner.PlayMusic(clip, fadeSeconds);
    }

    /// <summary>
    /// Passa os volumes guardados para o mixer.
    /// </summary>
    public static void ApplyVolumes()
    {
        AudioMixer mixer = Config != null ? Config.Mixer : null;

        // Sem mixer configurado, o volume geral continua a funcionar.
        if (mixer == null)
        {
            AudioListener.volume = GameSettings.Volume;
            return;
        }

        AudioListener.volume = 1f;
        mixer.SetFloat("MasterVolume", ToDecibels(GameSettings.Volume));
        mixer.SetFloat("MusicVolume", ToDecibels(GameSettings.MusicVolume));
        mixer.SetFloat("SfxVolume", ToDecibels(GameSettings.SfxVolume));
    }

    /// <summary>
    /// Converte o valor do slider (0 a 1) nos decibéis que o mixer usa.
    /// </summary>
    private static float ToDecibels(float value)
    {
        return value <= 0.0001f ? -80f : 20f * Mathf.Log10(value);
    }

    /// <summary>
    /// Cria o objeto que sobrevive entre cenas, se ainda não existir.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRunner()
    {
        if (_runner != null)
            return;

        GameObject host = new GameObject("GameAudio");
        Object.DontDestroyOnLoad(host);
        _runner = host.AddComponent<GameAudioRunner>();
    }
}
