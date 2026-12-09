using System;
using UnityEngine;

[Serializable]
public struct WeaponModifier
{
    [SerializeField] private WeaponStatKey _stat;
    [SerializeField] private ModifierOperation _operation;
    [SerializeField] private float _value;

    public WeaponStatKey Stat => _stat;
    public ModifierOperation Operation => _operation;
    public float Value => _value;

    public WeaponModifier(WeaponStatKey stat, ModifierOperation operation, float value)
    {
        _stat = stat;
        _operation = operation;
        _value = value;
    }
}
