using System;
using UnityEngine;

[Serializable]
public class WeaponPrice
{
    [Tooltip("Arma à venda.")]
    [SerializeField] private WeaponData _weapon;

    [Tooltip("Preço em dinheiro e/ou recursos.")]
    [SerializeField] private UpgradeCost _cost;

    public WeaponData Weapon => _weapon;
    public UpgradeCost Cost => _cost;
}
