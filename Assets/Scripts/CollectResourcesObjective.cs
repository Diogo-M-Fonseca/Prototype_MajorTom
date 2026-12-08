using UnityEngine;

public class CollectResourcesObjective : Objective
{
    [Tooltip("Quantos recursos é preciso entregar.")]
    [SerializeField, Min(1)] private int _count = 10;

    [SerializeField] private ResourceDelivery _delivery;

    protected override void OnActivated()
    {
        SetTarget(_count);

        if (_delivery == null)
        {
            Debug.LogError($"{name}: falta o ResourceDelivery.", this);
            return;
        }

        _delivery.OnDelivered += HandleDelivered;
    }

    protected override void OnDeactivated()
    {
        if (_delivery != null)
            _delivery.OnDelivered -= HandleDelivered;
    }

    private void OnDestroy()
    {
        if (_delivery != null)
            _delivery.OnDelivered -= HandleDelivered;
    }

    private void HandleDelivered(ResourcePlanet planet, int count)
    {
        AddProgress(count);
    }
}