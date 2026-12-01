using UnityEngine;

[CreateAssetMenu(fileName = "New Weapon Data", menuName = "Game/Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Weapon Information")]
    [SerializeField] private string _weaponName;
    [SerializeField] private Sprite _weaponIcon;

    [Header("Behavior")]
    [SerializeField] private WeaponBehaviour _weaponBehaviour;

    [Header("Overheat Settings")]
    [SerializeField, Min(0.1f)] private float _heatPerSecond = 0.25f;
    [SerializeField, Min(0.1f)] private float _coolingPerSecond = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _resumeHeatThreshold = 0.3f;

    public string WeaponName => _weaponName;
    public Sprite WeaponIcon => _weaponIcon;
    public WeaponBehaviour WeaponBehaviour => _weaponBehaviour;
    public float HeatPerSecond => _heatPerSecond;
    public float CoolingPerSecond => _coolingPerSecond;
    public float ResumeHeatThreshold => _resumeHeatThreshold;
}

