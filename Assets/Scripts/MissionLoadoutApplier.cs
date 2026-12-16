using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class MissionLoadoutApplier : MonoBehaviour
{
    [Tooltip("Catálogo de armas (para converter os ids do save).")]
    [SerializeField] private WeaponCatalog _weaponCatalog;

    [Tooltip("Catálogo de upgrades (para converter os ids do save).")]
    [SerializeField] private UpgradeCatalog _upgradeCatalog;

    [Tooltip("Os WeaponMounts da nave do jogador, pela ordem dos slots do hangar (0 = esquerdo, 1 = direito).")]
    [SerializeField] private WeaponMount[] _slotMounts;

    [Tooltip("Objeto da nave a que os efeitos dos upgrades são aplicados.")]
    [SerializeField] private GameObject _ship;

    private SaveData _data;

    private void Awake()
    {
        if (!SaveStore.TryLoad(out _data))
            return;

        // Armas primeiro e já no Awake, antes de o WeaponSystem montar as armas.
        // Um slot sem arma gravada fica VAZIO (não usa a arma por defeito do prefab).
        for (int slot = 0; slot < _slotMounts.Length; slot++)
        {
            if (_slotMounts[slot] == null)
                continue;

            WeaponData weapon = null;
            foreach (SavedSlot saved in _data.EquippedWeapons)
            {
                if (saved.Slot != slot)
                    continue;

                weapon = _weaponCatalog.Find(saved.WeaponId);
                if (weapon == null)
                    Debug.LogWarning("[MissionLoadoutApplier] Arma '" + saved.WeaponId + "' do save não está no catálogo.");
                break;
            }

            _slotMounts[slot].SetDefaultWeapon(weapon);
        }
    }

    private void Start()
    {
        if (_data == null)
            return;

        // Upgrades no Start: os componentes da nave já estão inicializados.
        foreach (SavedPlacement placed in _data.Placements)
        {
            UpgradeData upgrade = _upgradeCatalog.Find(placed.UpgradeId);
            if (upgrade == null)
            {
                Debug.LogWarning("[MissionLoadoutApplier] Upgrade '" + placed.UpgradeId + "' do save não está no catálogo.");
                continue;
            }

            if (upgrade.Effects == null)
                continue;

            foreach (UpgradeEffect effect in upgrade.Effects)
            {
                if (effect != null)
                    effect.Apply(_ship);
            }
        }
    }
}