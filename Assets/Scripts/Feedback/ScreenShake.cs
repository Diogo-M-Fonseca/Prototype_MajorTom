using UnityEngine;

public class ScreenShake : MonoBehaviour
{
    [Tooltip("Deslocamento máximo da câmara, em metros, com trauma = 1.")]
    [SerializeField, Min(0f)] private float _maxOffset = 0.6f;

    [Tooltip("Rotação máxima da câmara, em graus, com trauma = 1.")]
    [SerializeField, Min(0f)] private float _maxAngle = 2.5f;

    [Tooltip("Velocidade do tremor.")]
    [SerializeField, Min(0.1f)] private float _frequency = 28f;

    [Tooltip("Quanto trauma se perde por segundo.")]
    [SerializeField, Min(0.1f)] private float _decayPerSecond = 1.6f;

    [Tooltip("Expoente da curva: maior = impactos pequenos quase não se sentem.")]
    [SerializeField, Range(1f, 3f)] private float _exponent = 2f;

    private float _trauma;
    private Vector3 _lastOffset;
    private Quaternion _lastRotation = Quaternion.identity;
    private float _seed;

    private void Awake()
    {
        _seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        ShakeEvents.OnShake += HandleShake;
    }

    private void OnDisable()
    {
        ShakeEvents.OnShake -= HandleShake;
    }

    private void HandleShake(float amount)
    {
        _trauma = Mathf.Clamp01(_trauma + amount);
    }

    // Desfaz o abanão do frame anterior ANTES de o CameraFollow mexer na câmara.
    private void Update()
    {
        transform.position -= _lastOffset;
        transform.rotation = transform.rotation * Quaternion.Inverse(_lastRotation);
        _lastOffset = Vector3.zero;
        _lastRotation = Quaternion.identity;
    }

    // Aplica o abanão DEPOIS do CameraFollow (ordem de execução 100).
    private void LateUpdate()
    {
        if (_trauma <= 0f)
            return;

        float shake = Mathf.Pow(_trauma, _exponent);
        float time = Time.time * _frequency;

        float x = Noise(0f, time);
        float y = Noise(10f, time);
        float roll = Noise(20f, time);

        _lastOffset = (transform.right * x + transform.up * y) * (_maxOffset * shake);
        _lastRotation = Quaternion.Euler(0f, 0f, roll * _maxAngle * shake);

        transform.position += _lastOffset;
        transform.rotation = transform.rotation * _lastRotation;

        _trauma = Mathf.Max(0f, _trauma - _decayPerSecond * Time.deltaTime);
    }

    private float Noise(float channel, float time)
    {
        return Mathf.PerlinNoise(_seed + channel, time) * 2f - 1f;
    }
}