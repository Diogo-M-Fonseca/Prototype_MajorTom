using UnityEngine;

public class WeaponRack : MonoBehaviour
{
    [Tooltip("Parede das armas (diz qual é a arma ativa).")]
    [SerializeField] private WeaponWall _wall;

    [Tooltip("Armas pela ordem da coluna.")]
    [SerializeField] private WeaponCatalog _catalog;

    [Tooltip("Distância entre modelos, para baixo (eixo Y local do Rack).")]
    [SerializeField, Min(0.05f)] private float _spacing = 0.5f;

    [Tooltip("Velocidade do deslize da coluna.")]
    [SerializeField, Min(0.1f)] private float _moveSpeed = 8f;

    [Tooltip("Apaga os filhos que já existem no Rack ao arrancar (os Blasters postos à mão).")]
    [SerializeField] private bool _clearExistingChildren = true;

    private Vector3 _basePosition;
    private Vector3 _target;

    private void Awake()
    {
        _basePosition = transform.localPosition;
        _target = _basePosition;

        if (_clearExistingChildren)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        WeaponData[] weapons = _catalog.Weapons;
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] == null || weapons[i].Visual == null)
                continue;

            WeaponVisual model = Instantiate(weapons[i].Visual, transform);
            model.name = weapons[i].name;
            model.transform.localPosition = Vector3.down * (_spacing * i);
            model.transform.localRotation = Quaternion.identity;
        }
    }

    private void OnEnable()
    {
        _wall.OnIndexChanged += HandleIndexChanged;
        HandleIndexChanged(_wall.Index);
    }

    private void OnDisable()
    {
        _wall.OnIndexChanged -= HandleIndexChanged;
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-_moveSpeed * Time.unscaledDeltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, _target, t);
    }

    private void HandleIndexChanged(int index)
    {
        // A coluna cresce para baixo; para a arma 'index' chegar ao centro, sobe-se a coluna.
        _target = _basePosition + Vector3.up * (_spacing * index);
    }
}