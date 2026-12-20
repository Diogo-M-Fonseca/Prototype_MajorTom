using System;
using UnityEngine;

[Serializable]
public class SavedPlacement
{
    [SerializeField] private string _upgradeId;
    [SerializeField] private int _x;
    [SerializeField] private int _y;
    [SerializeField] private int _rotation;

    public SavedPlacement(string upgradeId, Vector2Int origin, int rotation)
    {
        _upgradeId = upgradeId;
        _x = origin.x;
        _y = origin.y;
        _rotation = rotation;
    }

    public string UpgradeId => _upgradeId;
    public Vector2Int Origin => new Vector2Int(_x, _y);
    public int Rotation => _rotation;
}