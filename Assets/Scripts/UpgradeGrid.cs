using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeGrid
{
    private readonly UpgradeGridData _layout;
    private readonly PlacedUpgrade[,] _map;
    private readonly List<PlacedUpgrade> _placed = new List<PlacedUpgrade>();

    public event Action<PlacedUpgrade> OnPlaced;
    public event Action<PlacedUpgrade> OnRemoved;

    public UpgradeGrid(UpgradeGridData layout)
    {
        _layout = layout;
        _map = new PlacedUpgrade[layout.Width, layout.Height];
    }

    public UpgradeGridData Layout => _layout;
    public IReadOnlyList<PlacedUpgrade> Placed => _placed;

    /// <summary>
    /// Células livres (não bloqueadas e não ocupadas).
    /// </summary>
    public int FreeCells
    {
        get
        {
            int free = 0;
            for (int x = 0; x < _layout.Width; x++)
            {
                for (int y = 0; y < _layout.Height; y++)
                {
                    if (!_layout.IsBlocked(new Vector2Int(x, y)) && _map[x, y] == null)
                        free++;
                }
            }
            return free;
        }
    }

    /// <summary>
    /// Quem ocupa a célula (null se livre ou fora da grelha).
    /// </summary>
    public PlacedUpgrade GetAt(Vector2Int cell)
    {
        return _layout.IsInside(cell) ? _map[cell.x, cell.y] : null;
    }

    /// <summary>
    /// Verifica se o upgrade cabe na posição e rotação indicadas.
    /// </summary>
    public bool CanPlace(UpgradeData data, Vector2Int origin, int rotation)
    {
        if (data == null || data.Shape == null)
            return false;

        foreach (Vector2Int local in data.Shape.GetCells(rotation))
        {
            Vector2Int cell = origin + local;
            if (!_layout.IsInside(cell) || _layout.IsBlocked(cell) || _map[cell.x, cell.y] != null)
                return false;
        }
        return true;
    }

    public bool TryPlace(UpgradeData data, Vector2Int origin, int rotation, out PlacedUpgrade placed)
    {
        placed = null;
        if (!CanPlace(data, origin, rotation))
            return false;

        placed = new PlacedUpgrade(data, origin, rotation);
        foreach (Vector2Int cell in placed.Cells)
            _map[cell.x, cell.y] = placed;

        _placed.Add(placed);
        OnPlaced?.Invoke(placed);
        return true;
    }

    public bool Remove(PlacedUpgrade placed)
    {
        if (placed == null || !_placed.Remove(placed))
            return false;

        foreach (Vector2Int cell in placed.Cells)
            _map[cell.x, cell.y] = null;

        OnRemoved?.Invoke(placed);
        return true;
    }
}