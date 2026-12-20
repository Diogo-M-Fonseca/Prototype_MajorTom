using UnityEngine;

public class PlayerHitShake : MonoBehaviour
{
    [Tooltip("Vida do jogador. Vazio = usa a do mesmo objeto.")]
    [SerializeField] private PlayerHealth _health;

    [Tooltip("Trauma mínimo de qualquer golpe (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float _minTrauma = 0.15f;

    [Tooltip("Trauma de um golpe com o dano de 'Damage For Max Shake' (0 a 1).")]
    [SerializeField, Range(0f, 1f)] private float _maxTrauma = 0.9f;

    [Tooltip("Dano a partir do qual o abanão é o máximo.")]
    [SerializeField, Min(1f)] private float _damageForMaxShake = 40f;

    [Tooltip("Dano mínimo para contar como golpe. Abaixo disto o abanão é só proporcional ao dano, para não ficar sempre a tremer.")]
    [SerializeField, Min(0f)] private float _minHitDamage = 2f;

    private void Awake()
    {
        if (_health == null)
            _health = GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        if (_health != null)
            _health.OnHit += HandleHit;
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.OnHit -= HandleHit;
    }

    private void HandleHit(float damage)
    {
        float t = Mathf.Clamp01(damage / _damageForMaxShake);

        if (damage < _minHitDamage)
            ShakeEvents.Raise(_maxTrauma * t);
        else
            ShakeEvents.Raise(Mathf.Lerp(_minTrauma, _maxTrauma, t));
    }
}
