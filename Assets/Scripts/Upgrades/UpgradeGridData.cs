using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeGrid", menuName = "Game/Upgrades/Grid Layout")]
public class UpgradeGridData : ScriptableObject
{
    [Tooltip("Número de colunas.")]
    [SerializeField, Min(1)] private int _width = 8;

    [Tooltip("Número de linhas.")]
    [SerializeField, Min(1)] private int _height = 5;

    [Tooltip("Células bloqueadas (não aceitam upgrades).")]
    [SerializeField] private Vector2Int[] _blockedCells;

    public int Width => _width;
    public int Height => _height;

    public bool IsBlocked(Vector2Int cell)
    {
        if (_blockedCells == null)
            return false;

        for (int i = 0; i < _blockedCells.Length; i++)
        {
            if (_blockedCells[i] == cell)
                return true;
        }
        return false;
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < _width && cell.y < _height;
    }
}