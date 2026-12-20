using System;
using UnityEngine;

public class ShipLoadout : MonoBehaviour, ISaveParticipant
{
    [Tooltip("Layout da grelha desta nave.")]
    [SerializeField] private UpgradeGridData _gridLayout;

    [Tooltip("Armazém de onde os upgrades são instalados.")]
    [SerializeField] private UpgradeStorage _storage;

    [Tooltip("Catálogo para converter ids do save em upgrades.")]
    [SerializeField] private UpgradeCatalog _catalog;

    [Tooltip("Objeto da nave a que os efeitos são aplicados. Se vazio, usa este objeto.")]
    [SerializeField] private GameObject _ship;

    private UpgradeGrid _grid;

    public UpgradeGrid Grid => _grid;

    public event Action<PlacedUpgrade> OnInstalled;
    public event Action<PlacedUpgrade> OnUninstalled;
    public event Action OnChanged;

    private GameObject Ship => _ship != null ? _ship : gameObject;

    private void Awake()
    {
        _grid = new UpgradeGrid(_gridLayout);
    }

    /// <summary>
    /// Usado pela UI durante o arrastar para mostrar verde/vermelho.
    /// </summary>
    public bool CanInstall(UpgradeData data, Vector2Int origin, int rotation)
    {
        return _storage.Contains(data) && _grid.CanPlace(data, origin, rotation);
    }

    public bool TryInstall(UpgradeData data, Vector2Int origin, int rotation)
    {
        if (!_storage.Contains(data) || !_grid.TryPlace(data, origin, rotation, out PlacedUpgrade placed))
            return false;

        _storage.Remove(data);
        ApplyEffects(data);
        OnInstalled?.Invoke(placed);
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Remove da nave e devolve ao armazém (botão direito).
    /// </summary>
    public bool Uninstall(PlacedUpgrade placed)
    {
        if (!_grid.Remove(placed))
            return false;

        RemoveEffects(placed.Data);
        _storage.Add(placed.Data);
        OnUninstalled?.Invoke(placed);
        OnChanged?.Invoke();
        return true;
    }

    public void Capture(SaveData data)
    {
        data.Placements.Clear();
        foreach (PlacedUpgrade p in _grid.Placed)
            data.Placements.Add(new SavedPlacement(p.Data.Id, p.Origin, p.Rotation));
    }

    public void Restore(SaveData data)
    {
        // Remove o que estiver instalado sem mexer no armazém.
        for (int i = _grid.Placed.Count - 1; i >= 0; i--)
        {
            PlacedUpgrade old = _grid.Placed[i];
            _grid.Remove(old);
            RemoveEffects(old.Data);
            OnUninstalled?.Invoke(old);
        }

        foreach (SavedPlacement saved in data.Placements)
        {
            UpgradeData upgrade = _catalog != null ? _catalog.Find(saved.UpgradeId) : null;
            if (upgrade == null)
            {
                Debug.LogWarning("[ShipLoadout] Upgrade '" + saved.UpgradeId + "' do save não está no catálogo.");
                continue;
            }

            if (_grid.TryPlace(upgrade, saved.Origin, saved.Rotation, out PlacedUpgrade placed))
            {
                ApplyEffects(upgrade);
                OnInstalled?.Invoke(placed);
            }
            else
            {
                Debug.LogWarning("[ShipLoadout] '" + saved.UpgradeId + "' já não cabe na grelha; devolvido ao armazém.");
                _storage.Add(upgrade);
            }
        }
        OnChanged?.Invoke();
    }

    private void ApplyEffects(UpgradeData data)
    {
        if (data.Effects == null)
            return;

        foreach (UpgradeEffect effect in data.Effects)
        {
            if (effect != null)
                effect.Apply(Ship);
        }
    }

    private void RemoveEffects(UpgradeData data)
    {
        if (data.Effects == null)
            return;

        foreach (UpgradeEffect effect in data.Effects)
        {
            if (effect != null)
                effect.Remove(Ship);
        }
    }
}
