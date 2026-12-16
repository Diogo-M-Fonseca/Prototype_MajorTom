using System;
using UnityEngine;

[Serializable]
public class UpgradeCost
{
    [Tooltip("Dinheiro necessário.")]
    [SerializeField, Min(0)] private int _money;

    [Tooltip("Recursos necessários.")]
    [SerializeField, Min(0)] private int _resources;

    public int Money => _money;
    public int Resources => _resources;
    public bool IsFree => _money == 0 && _resources == 0;
}
