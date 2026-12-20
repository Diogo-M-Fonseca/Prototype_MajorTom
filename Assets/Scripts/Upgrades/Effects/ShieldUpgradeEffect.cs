using UnityEngine;

[CreateAssetMenu(fileName = "ShieldEffect", menuName = "Game/Upgrades/Effects/Shield")]
public class ShieldUpgradeEffect : UpgradeEffect
{
    [Tooltip("Pontos de escudo que este upgrade acrescenta.")]
    [SerializeField, Min(1f)] private float _capacity = 50f;

    [Tooltip("Pontos de escudo recuperados por segundo (depois do atraso).")]
    [SerializeField, Min(0f)] private float _regenPerSecond = 6f;

    [Tooltip("Segundos sem levar dano antes de o escudo começar a recarregar.")]
    [SerializeField, Min(0f)] private float _regenDelay = 3f;

    [Tooltip("Visual do escudo (opcional, por exemplo uma esfera translucida). É criado como filho do Player e liga/desliga com o escudo.")]
    [SerializeField] private GameObject _visualPrefab;

    public override void Apply(GameObject ship)
    {
        // A nave do hangar não tem PlayerHealth: nesse caso não faz nada (sem erros).
        PlayerHealth health = ship != null ? ship.GetComponentInChildren<PlayerHealth>(true) : null;
        if (health == null)
            return;

        PlayerShield shield = health.GetComponent<PlayerShield>();

        if (shield == null)
        {
            shield = health.gameObject.AddComponent<PlayerShield>();

            if (_visualPrefab != null)
                shield.SetVisual(Instantiate(_visualPrefab, health.transform));
        }

        shield.Add(_capacity, _regenPerSecond, _regenDelay);
    }

    public override void Remove(GameObject ship)
    {
        PlayerHealth health = ship != null ? ship.GetComponentInChildren<PlayerHealth>(true) : null;
        PlayerShield shield = health != null ? health.GetComponent<PlayerShield>() : null;
        if (shield == null)
            return;

        shield.Remove(_capacity, _regenPerSecond);

        if (shield.Max <= 0f)
            Destroy(shield);
    }
}
