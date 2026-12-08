using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New Weapon Data", menuName = "Game/Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Weapon Information")]
    [Tooltip("Nome da arma mostrado na interface.")]
    [FormerlySerializedAs("weaponName")]
    [SerializeField] private string _weaponName;

    [Tooltip("Ícone da arma mostrado na interface.")]
    [FormerlySerializedAs("weaponIcon")]
    [SerializeField] private Sprite _weaponIcon;

    [Header("Behavior")]
    [Tooltip("Comportamento de disparo da arma (projétil, laser, etc.).")]
    [FormerlySerializedAs("weaponBehaviour")]
    [SerializeField] private WeaponBehaviour _weaponBehaviour;

    [Header("Overheat Settings")]
    [Tooltip("Quanto de calor (0 a 1) a arma ganha por segundo de disparo.")]
    [FormerlySerializedAs("heatPerSecond")]
    [SerializeField, Min(0.1f)] private float _heatPerSecond = 0.25f;

    [Tooltip("Quanto de calor (0 a 1) a arma perde por segundo quando não está disparando.")]
    [FormerlySerializedAs("coolingPerSecond")]
    [SerializeField, Min(0.1f)] private float _coolingPerSecond = 0.15f;

    [Tooltip("Nível de calor abaixo do qual a arma volta a poder disparar depois de superaquecer.")]
    [FormerlySerializedAs("resumeHeatThreshold")]
    [SerializeField, Range(0f, 1f)] private float _resumeHeatThreshold = 0.3f;

    /// <summary>
    /// Nome da arma mostrado na interface.
    /// </summary>
    public string WeaponName => _weaponName;

    /// <summary>
    /// Ícone da arma mostrado na interface.
    /// </summary>
    public Sprite WeaponIcon => _weaponIcon;

    /// <summary>
    /// Comportamento de disparo usado por esta arma.
    /// </summary>
    public WeaponBehaviour WeaponBehaviour => _weaponBehaviour;

    /// <summary>
    /// Calor ganho por segundo de disparo.
    /// </summary>
    public float HeatPerSecond => _heatPerSecond;

    /// <summary>
    /// Calor perdido por segundo quando a arma não dispara.
    /// </summary>
    public float CoolingPerSecond => _coolingPerSecond;

    /// <summary>
    /// Nível de calor em que a arma pode voltar a disparar após superaquecer.
    /// </summary>
    public float ResumeHeatThreshold => _resumeHeatThreshold;
}