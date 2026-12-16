using UnityEngine;

public class HangarWeaponDisplay : MonoBehaviour
{
    [Tooltip("Armas equipadas.")]
    [SerializeField] private WeaponLoadout _loadout;

    [Tooltip("Ponto onde o modelo de cada slot aparece, pela ordem dos slots (0 = esquerdo, 1 = direito).")]
    [SerializeField] private Transform[] _slotAnchors;

    [Tooltip("Mantém o tamanho do modelo igual ao do prefab, mesmo que o ponto de montagem esteja dentro de objetos com escala.")]
    [SerializeField] private bool _compensateParentScale = true;

    [Tooltip("Multiplica o tamanho do modelo. 1 = tamanho do prefab.")]
    [SerializeField, Min(0.01f)] private float _scaleMultiplier = 1f;

    private void OnEnable()
    {
        _loadout.OnEquipped += Show;
    }

    private void OnDisable()
    {
        _loadout.OnEquipped -= Show;
    }

    private void Start()
    {
        // Mostra o que já está equipado (o loadout só existe completo depois do Awake).
        for (int slot = 0; slot < _slotAnchors.Length; slot++)
            Show(slot, _loadout.GetEquipped(slot));
    }

    private void Show(int slot, WeaponData weapon)
    {
        if (slot < 0 || slot >= _slotAnchors.Length || _slotAnchors[slot] == null)
            return;

        Transform anchor = _slotAnchors[slot];

        // Remove qualquer modelo anterior (incluindo o que a nave traz por defeito).
        foreach (WeaponVisual old in anchor.GetComponentsInChildren<WeaponVisual>(true))
            Destroy(old.gameObject);

        if (weapon == null || weapon.Visual == null)
            return;

        WeaponVisual model = Instantiate(weapon.Visual, anchor);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        if (_compensateParentScale)
        {
            // Anula a escala acumulada dos pais para o modelo ficar com o tamanho do prefab.
            Vector3 world = anchor.lossyScale;
            Vector3 own = weapon.Visual.transform.localScale * _scaleMultiplier;
            model.transform.localScale = new Vector3(
                own.x / SafeScale(world.x),
                own.y / SafeScale(world.y),
                own.z / SafeScale(world.z));
        }
        else
        {
            model.transform.localScale *= _scaleMultiplier;
        }
    }

    private static float SafeScale(float value)
    {
        return Mathf.Abs(value) < 0.0001f ? 1f : value;
    }
}