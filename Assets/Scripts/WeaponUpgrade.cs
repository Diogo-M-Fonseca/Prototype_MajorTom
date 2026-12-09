using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewWeaponUpgrade", menuName = "Game/Weapons/Weapon Upgrade")]
public class WeaponUpgrade : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField] private Sprite _icon;
    [SerializeField] private WeaponModifier[] _modifiers;

    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public IReadOnlyList<WeaponModifier> Modifiers => _modifiers ?? System.Array.Empty<WeaponModifier>();
}
