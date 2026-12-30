using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ShipEngineAudioSource : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody _shipRigidbody;
    [SerializeField] private AudioSource _engineAudioSource;

    [Header("Speed")]
    [SerializeField] private float _maxSpeed = 100f;

    [Header("Pitch")]
    [SerializeField] private float _minPitch = 0.7f;
    [SerializeField] private float _maxPitch = 1.4f;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float _minVolume = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _maxVolume = 0.8f;

    [Header("Smoothing")]
    [SerializeField] private float _smoothSpeed = 2f;

    private void Awake()
    {
        if (_engineAudioSource == null)
        {
            _engineAudioSource = GetComponent<AudioSource>();
        }

        // O motor sai pelo canal de efeitos.
        if (_engineAudioSource != null && _engineAudioSource.outputAudioMixerGroup == null)
            _engineAudioSource.outputAudioMixerGroup = GameAudio.SfxGroup;
    }

    private void Update()
    {
        if (_shipRigidbody == null || _engineAudioSource == null)
        {
            return;
        }

        float speed = _shipRigidbody.linearVelocity.magnitude;
        float speedRatio = Mathf.Clamp01(speed / _maxSpeed);

        float targetPitch = Mathf.Lerp(_minPitch, _maxPitch, speedRatio);

        float targetVolume = Mathf.Lerp(_minVolume, _maxVolume, speedRatio);

        _engineAudioSource.pitch = Mathf.Lerp(_engineAudioSource.pitch, targetPitch, _smoothSpeed * Time.deltaTime);

        _engineAudioSource.volume = Mathf.Lerp(_engineAudioSource.volume, targetVolume, _smoothSpeed * Time.deltaTime);
    }
}