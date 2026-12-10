using UnityEngine;
public class WeaponVisual : MonoBehaviour
{
    [Tooltip("De onde sai o tiro neste modelo (a boca do cano).")]
    [SerializeField] private Transform _muzzle;

    /// <summary>
    /// Ponto de disparo do modelo, ou null se não estiver definido.
    /// </summary>
    public Transform Muzzle => _muzzle;
}
