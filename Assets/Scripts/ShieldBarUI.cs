using UnityEngine;
using UnityEngine.UI;

public class ShieldBarUI : MonoBehaviour
{
    [Tooltip("Escudo do jogador. Vazio = procura-o sozinho na cena.")]
    [SerializeField] private PlayerShield _shield;

    [Tooltip("Objeto da barra inteira, que aparece e desaparece. Tem de ser filho, não este objeto.")]
    [SerializeField] private GameObject _root;

    [Tooltip("Imagem de preenchimento da barra.")]
    [SerializeField] private Image _fill;

    [Tooltip("Suaviza a barra em vez de saltar.")]
    [SerializeField, Min(0.1f)] private float _smoothSpeed = 10f;

    private PlayerShield _bound;
    private float _searchTimer;
    private float _target;

    private void OnEnable()
    {
        Bind(_shield);
        Refresh();
    }

    private void OnDisable()
    {
        Bind(null);
    }

    private void Update()
    {
        if (_bound == null)
        {
            _searchTimer -= Time.unscaledDeltaTime;
            if (_searchTimer <= 0f)
            {
                _searchTimer = 0.5f;
                Bind(FindFirstObjectByType<PlayerShield>());
                Refresh();
            }
        }

        if (_fill != null)
        {
            float t = 1f - Mathf.Exp(-_smoothSpeed * Time.unscaledDeltaTime);
            _fill.fillAmount = Mathf.Lerp(_fill.fillAmount, _target, t);
        }
    }

    private void Bind(PlayerShield shield)
    {
        if (_bound == shield)
            return;

        if (_bound != null)
            _bound.OnChanged -= HandleChanged;

        _bound = shield;

        if (_bound != null)
            _bound.OnChanged += HandleChanged;
    }

    private void HandleChanged(float current, float max)
    {
        Refresh();
    }

    private void Refresh()
    {
        float max = _bound != null ? _bound.Max : 0f;
        _target = max > 0.001f ? Mathf.Clamp01(_bound.Current / max) : 0f;

        if (_root != null)
            _root.SetActive(max > 0.001f);
    }
}