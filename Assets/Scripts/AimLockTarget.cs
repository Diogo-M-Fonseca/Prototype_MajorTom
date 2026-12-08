using UnityEngine;

public class AimLockTarget : MonoBehaviour, IAimLockable
{
    [Tooltip("Ponto onde o lock mira. Se estiver vazio, usa o próprio transform.")]
    [SerializeField] private Transform _lockPoint;

    [Tooltip("Se ligado, mostra a caixa de lead (útil para alvos em movimento).")]
    [SerializeField] private bool _showLead;

    public Transform LockPoint => _lockPoint != null ? _lockPoint : transform;

    public bool IsLockable => isActiveAndEnabled;

    public bool ShowLead => _showLead;

    private void OnEnable() => AimLockRegistry.Register(this);

    private void OnDisable() => AimLockRegistry.Unregister(this);
}