using UnityEngine;

public class PlacedUpgrade
{
    private readonly UpgradeData _data;
    private readonly Vector2Int _origin;
    private readonly int _rotation;
    private readonly Vector2Int[] _cells;

    public PlacedUpgrade(UpgradeData data, Vector2Int origin, int rotation)
    {
        _data = data;
        _origin = origin;
        _rotation = rotation;

        Vector2Int[] local = data.Shape.GetCells(rotation);
        _cells = new Vector2Int[local.Length];
        for (int i = 0; i < local.Length; i++)
            _cells[i] = origin + local[i];
    }

    public UpgradeData Data => _data;
    public Vector2Int Origin => _origin;
    public int Rotation => _rotation;

    /// <summary>
    /// Células absolutas ocupadas na grelha.
    /// </summary>
    public Vector2Int[] Cells => _cells;
}