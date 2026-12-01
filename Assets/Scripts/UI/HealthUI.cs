using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private Image _healthBar;

    private void Update()
    {
        _healthBar.fillAmount = _playerHealth.CurrentHealth / _playerHealth.MaxHealth;
    }
}

