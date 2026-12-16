using System;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Collider))]
public class HangarClickZone : MonoBehaviour
{
    [Tooltip("O que esta zona abre: o menu de upgrades ou a parede das armas.")]
    [SerializeField] private HangarZoneType _type;

    [Tooltip("Só para armas: slot onde a arma nova será equipada (0 = esquerdo, 1 = direito).")]
    [SerializeField, Min(0)] private int _weaponSlot;

    public HangarZoneType Type => _type;
    public int WeaponSlot => _weaponSlot;

    /// <summary>
    /// true quando o rato entra na zona, false quando sai. Liga um realce visual aqui.
    /// </summary>
    public event Action<bool> OnHoverChanged;

    public void SetHover(bool hovered)
    {
        OnHoverChanged?.Invoke(hovered);
    }
}