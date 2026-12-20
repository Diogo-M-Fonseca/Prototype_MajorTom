using UnityEngine;

public abstract class UpgradeEffect : ScriptableObject
{
    /// <summary>
    /// Chamado quando o upgrade é instalado na nave.
    /// </summary>
    public abstract void Apply(GameObject ship);

    /// <summary>
    /// Chamado quando o upgrade é removido da nave. Deve desfazer o Apply.
    /// </summary>
    public abstract void Remove(GameObject ship);
}
