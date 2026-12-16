using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New Weapon Data", menuName = "Game/Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Weapon Information")]
    [Tooltip("Nome da arma mostrado na interface.")]
    [FormerlySerializedAs("weaponName")]
    [SerializeField] private string _weaponName;

    [Tooltip("Descrição da arma mostrada na interface.")]
    [SerializeField, TextArea(2, 4)] private string _description;

    [Tooltip("Ícone da arma mostrado na interface.")]
    [FormerlySerializedAs("weaponIcon")]
    [SerializeField] private Sprite _weaponIcon;

    [Header("Visual")]
    [Tooltip("Prefab do modelo da arma (com WeaponVisual na raiz). Aparece na posição do WeaponMount.")]
    [SerializeField] private WeaponVisual _visual;

    [Header("Behaviour")]
    [Tooltip("Como a arma dispara (projétil, laser...).")]
    [FormerlySerializedAs("weaponBehaviour")]
    [SerializeField] private WeaponBehaviour _weaponBehaviour;

    [Header("Limiter")]
    [Tooltip("O que limita o disparo (calor ou munição). Vazio = sem limite.")]
    [SerializeField] private WeaponLimiter _limiter;

    /// <summary>
    /// Nome da arma mostrado na interface.
    /// </summary>
    public string WeaponName => _weaponName;

    /// <summary>
    /// Descrição da arma mostrada na interface.
    /// </summary>
    public string Description => _description;

    /// <summary>
    /// Ícone da arma mostrado na interface.
    /// </summary>
    public Sprite WeaponIcon => _weaponIcon;

    /// <summary>
    /// Prefab do modelo da arma, ou null se a arma não tiver modelo.
    /// </summary>
    public WeaponVisual Visual => _visual;

    /// <summary>
    /// Comportamento de disparo usado por esta arma.
    /// </summary>
    public WeaponBehaviour WeaponBehaviour => _weaponBehaviour;

    /// <summary>
    /// Limitador de disparo, ou null se a arma não tiver limite.
    /// </summary>
    public WeaponLimiter Limiter => _limiter;
}