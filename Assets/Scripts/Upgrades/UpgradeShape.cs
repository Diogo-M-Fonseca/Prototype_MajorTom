using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeShape", menuName = "Game/Upgrades/Shape")]
public class UpgradeShape : ScriptableObject
{
    [Tooltip("Células ocupadas, relativas à origem. X para a direita, Y para baixo. Ex.: um 'T' = (0,0) (1,0) (2,0) (1,1).")]
    [SerializeField] private Vector2Int[] _cells = { Vector2Int.zero };

    [Tooltip("Se falso, a forma não pode ser rodada no hangar.")]
    [SerializeField] private bool _canRotate = true;

    public bool CanRotate => _canRotate;

    /// <summary>
    /// Devolve as células já rodadas (rotation = nº de rotações de 90° no sentido horário)
    /// e normalizadas para que o canto superior esquerdo seja (0,0).
    /// </summary>
    public Vector2Int[] GetCells(int rotation)
    {
        int turns = _canRotate ? ((rotation % 4) + 4) % 4 : 0;
        int count = _cells == null ? 0 : _cells.Length;
        Vector2Int[] result = new Vector2Int[count];
        int minX = int.MaxValue;
        int minY = int.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Vector2Int c = _cells[i];
            for (int t = 0; t < turns; t++)
                c = new Vector2Int(-c.y, c.x);
            result[i] = c;
            if (c.x < minX) minX = c.x;
            if (c.y < minY) minY = c.y;
        }

        for (int i = 0; i < count; i++)
            result[i] -= new Vector2Int(minX, minY);

        return result;
    }

    /// <summary>
    /// Largura e altura da caixa que envolve a forma rodada.
    /// </summary>
    public Vector2Int GetSize(int rotation)
    {
        Vector2Int[] cells = GetCells(rotation);
        int w = 0;
        int h = 0;
        foreach (Vector2Int c in cells)
        {
            if (c.x + 1 > w) w = c.x + 1;
            if (c.y + 1 > h) h = c.y + 1;
        }
        return new Vector2Int(w, h);
    }
}