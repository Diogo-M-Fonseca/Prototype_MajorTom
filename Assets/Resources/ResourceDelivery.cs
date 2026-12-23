using UnityEngine;
using UnityEngine.InputSystem;

public class ResourceDelivery : MonoBehaviour
{
    [SerializeField] private ResourceCollector _collector;
    [SerializeField] private InputActionReference _deliverAction;
    [SerializeField] private AudioClip _deliverClip;

    [Header("Entrega")]
    [Tooltip("Ligado: entrega com a tecla perto de um planeta. Desligado: só entregam as estações.")]
    [SerializeField] private bool _manualDelivery = true;

    [Header("Voo ate ao planeta")]
    [SerializeField, Min(1f)] private float _flySpeed = 60f;
    [SerializeField, Min(1f)] private float _flyAcceleration = 120f;
    [SerializeField, Min(0f)] private float _launchInterval = 0.12f;

    private readonly System.Collections.Generic.List<ResourcePickup> _launching = new();

    public ResourcePlanet NearbyPlanet { get; private set; }
    public string KeyLabel
    {
        get
        {
            if (_deliverAction == null) return "?";

            var bindings = _deliverAction.action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].path.Contains("<Keyboard>"))
                {
                    return bindings[i].ToDisplayString();
                }
            }

            return _deliverAction.action.GetBindingDisplayString();
        }
    }

    public event System.Action<ResourcePlanet, int> OnDelivered;
    public event System.Action<ResourcePlanet> OnRejected;

    private void Awake()
    {
        if (_collector == null)
            _collector = GetComponent<ResourceCollector>();
    }

    private void OnEnable()
    {
        if (_deliverAction != null)
            _deliverAction.action.Enable();
    }

    private void Update()
    {
        NearbyPlanet = _manualDelivery ? FindNearestPlanet() : null;

        if (NearbyPlanet != null && _collector != null && _collector.Count > 0)
        {
            if (WasPressed())
            {
                Deliver(NearbyPlanet);
            }
        }
    }

    private bool WasPressed()
    {
        return _deliverAction != null && _deliverAction.action.WasPressedThisFrame();
    }

    private ResourcePlanet FindNearestPlanet()
    {
        ResourcePlanet best = null;
        float bestDist = float.MaxValue;
        Vector3 position = transform.position;

        foreach (ResourcePlanet planet in ResourcePlanet.All)
        {
            if (planet == null) continue;

            float distanceToCenter = Vector3.Distance(planet.transform.position, position);
            float distanceToSurface = distanceToCenter - planet.SurfaceRadius;

            if (distanceToSurface > planet.DeliveryRadius || distanceToCenter >= bestDist)
                continue;

            best = planet;
            bestDist = distanceToCenter;
        }

        return best;
    }

    private void Deliver(ResourcePlanet planet)
    {
        if (_collector.Count == 0) return;
        if (planet.Remaining <= 0) { OnRejected?.Invoke(planet); return; }

        int accepted = planet.Reserve(_collector.Count);
        _launching.Clear();
        int released = _collector.DetachCarried(accepted, _launching);

        for (int i = _launching.Count; i < accepted; i++)
            planet.CancelReservation();

        if (released <= 0) return;

        for (int i = 0; i < _launching.Count; i++)
            _launching[i].DeliverTo(planet, _flySpeed, _flyAcceleration, i * _launchInterval);

        _launching.Clear();

        if (_deliverClip != null)
            AudioSource.PlayClipAtPoint(_deliverClip, planet.transform.position);

        OnDelivered?.Invoke(planet, released);
    }

    /// <summary>
    /// Usado pelo SpaceStationResourceRelay avisa que recursos foram entregues (planeta pode ser null).
    /// </summary>
    public void NotifyDelivered(ResourcePlanet planet, int count)
    {
        OnDelivered?.Invoke(planet, count);
    }

    /// <summary>
    /// Usado pelo SpaceStationResourceRelay avisa que a entrega foi recusada.
    /// </summary>
    public void NotifyRejected(ResourcePlanet planet)
    {
        OnRejected?.Invoke(planet);
    }
}