using System;
using UnityEngine;
using UnityEngine.InputSystem;
 
public class WeaponWall : MonoBehaviour
{
    private const string ScrollActionName = "WeaponWallScroll";

    [Tooltip("Armas pela ordem da coluna.")]
    [SerializeField] private WeaponCatalog _catalog;

    [Tooltip("Estado do hangar (para saber o slot e se a parede está aberta).")]
    [SerializeField] private HangarController _hangar;

    [Tooltip("Compra de armas.")]
    [SerializeField] private WeaponShop _shop;

    [Tooltip("Armas desbloqueadas.")]
    [SerializeField] private WeaponStorage _storage;

    [Tooltip("Armas equipadas.")]
    [SerializeField] private WeaponLoadout _loadout;

    [Tooltip("Segundos mínimos entre dois passos do scroll.")]
    [SerializeField, Min(0f)] private float _scrollCooldown = 0.15f;

    [Tooltip("Se verdadeiro, depois da última arma volta à primeira.")]
    [SerializeField] private bool _wrap;

    private InputAction _scroll;
    private float _nextScrollTime;
    private int _index;

    public int Index => _index;
    public WeaponData Active => _catalog.Weapons.Length > 0 ? _catalog.Weapons[_index] : null;

    /// <summary>
    /// Índice ativo mudou: a coluna 3D faz a animação de subir/descer.
    /// </summary>
    public event Action<int> OnIndexChanged;

    private void Awake()
    {
        _scroll = InputSystem.actions.FindAction(ScrollActionName);
    }

    private void Update()
    {
        if (_scroll == null || _hangar.State != HangarState.Weapons || Time.unscaledTime < _nextScrollTime)
            return;

        float value = _scroll.ReadValue<float>();
        if (Mathf.Abs(value) < 0.1f)
            return;

        Step(value > 0f ? -1 : 1);
        _nextScrollTime = Time.unscaledTime + _scrollCooldown;
    }

    /// <summary>
    /// +1 desce a coluna (próxima arma), -1 sobe. Usado também pelos botões da UI.
    /// </summary>
    public void Step(int direction)
    {
        int count = _catalog.Weapons.Length;
        if (count == 0)
            return;

        int next = _index + direction;
        next = _wrap ? (next % count + count) % count : Mathf.Clamp(next, 0, count - 1);
        if (next == _index)
            return;

        _index = next;
        OnIndexChanged?.Invoke(_index);
    }

    public bool IsOwned => _storage.IsOwned(Active);
    public bool IsEquippedInSelectedSlot => _loadout.GetEquipped(_hangar.SelectedSlot) == Active;
    public UpgradeCost ActiveCost => _shop.GetCost(Active);

    public bool CanBuy => _shop.CanBuy(Active);
    public bool CanEquip => _loadout.CanEquip(_hangar.SelectedSlot, Active);

    public bool TryBuyActive()
    {
        return _shop.TryBuy(Active);
    }

    public bool TryEquipActive()
    {
        return _loadout.TryEquip(_hangar.SelectedSlot, Active);
    }
}
