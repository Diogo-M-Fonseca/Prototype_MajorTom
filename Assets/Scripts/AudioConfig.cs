using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(fileName = "AudioConfig", menuName = "Game/Audio/Config")]
public class AudioConfig : ScriptableObject
{
    [Tooltip("Mixer do jogo, com os volumes MasterVolume, MusicVolume e SfxVolume expostos.")]
    [SerializeField] private AudioMixer _mixer;

    [Tooltip("Canal da música.")]
    [SerializeField] private AudioMixerGroup _musicGroup;

    [Tooltip("Canal dos efeitos.")]
    [SerializeField] private AudioMixerGroup _sfxGroup;

    public AudioMixer Mixer => _mixer;
    public AudioMixerGroup MusicGroup => _musicGroup;
    public AudioMixerGroup SfxGroup => _sfxGroup;
}
