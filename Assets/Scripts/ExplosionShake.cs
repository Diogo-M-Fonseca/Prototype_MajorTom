using UnityEngine;

public class ExplosionShake : MonoBehaviour
{
    [Tooltip("Jogador (a distância mede-se até ele). Vazio = procura-o sozinho.")]
    [SerializeField] private Transform _player;

    [Tooltip("Distância a partir da qual a explosão já não se sente.")]
    [SerializeField, Min(1f)] private float _maxDistance = 150f;

    [Tooltip("Trauma de uma explosão de força 1 colada ao jogador (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float _maxTrauma = 0.9f;

    [Tooltip("Curva da queda com a distância: 1 = linear, maior = só perto se sente muito.")]
    [SerializeField, Range(1f, 4f)] private float _falloff = 2f;

    private void OnEnable()
    {
        ExplosionEvents.OnExplosion += HandleExplosion;
    }

    private void OnDisable()
    {
        ExplosionEvents.OnExplosion -= HandleExplosion;
    }

    private void HandleExplosion(Vector3 position, float power)
    {
        if (_player == null)
        {
            PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
            if (health == null)
                return;

            _player = health.transform;
        }

        float distance = Vector3.Distance(_player.position, position);
        if (distance >= _maxDistance)
            return;

        float closeness = Mathf.Pow(1f - distance / _maxDistance, _falloff);
        ShakeEvents.Raise(_maxTrauma * power * closeness);
    }
}
