using UnityEngine;

[RequireComponent(typeof(ResourcePlanet))]
public class ResourcePlanetPrompt : MonoBehaviour
{
    [SerializeField] private string _format = "[{0}] Entregar recursos  ({1}/{2})";

    [SerializeField] private Vector2 _screenOffset = new Vector2(0f, 40f);

    [SerializeField] private Color _color = new Color(0.4f, 1f, 0.6f, 1f);

    [Header("Info com o planeta focado (lock)")]
    [SerializeField] private bool _showInfoWhenLocked = true;

    [SerializeField] private Vector2 _infoOffset = new Vector2(0f, -90f);

    [SerializeField] private Color _infoColor = new Color(0.7f, 0.9f, 1f, 1f);

    private static TargetLockSystem s_lockSystem;
    private static ResourceDelivery s_delivery;
    private static float s_nextDeliverySearch;
    private static float s_nextLockSearch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        s_lockSystem = null;
        s_delivery = null;
        s_nextDeliverySearch = 0f;
        s_nextLockSearch = 0f;
    }

    private static ResourceDelivery FindDelivery()
    {
        if (s_delivery == null && Time.unscaledTime >= s_nextDeliverySearch)
        {
            s_nextDeliverySearch = Time.unscaledTime + 0.5f;
            s_delivery = FindFirstObjectByType<ResourceDelivery>();
        }
        return s_delivery;
    }

    private ResourcePlanet _planet;
    private ResourceDelivery _delivery;
    private ResourceCollector _collector;
    private Camera _camera;

    private void Awake()
    {
        _planet = GetComponent<ResourcePlanet>();

        if (_planet == null)
        {
            Debug.LogError($"{name}: o ResourcePlanetPrompt precisa de um ResourcePlanet no mesmo objeto.", this);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        PlanetPromptView view = PlanetPromptView.Instance;

        if (view == null)
            return;

        view.HidePrompt(this);
        view.HideInfo(this);
    }

    private void LateUpdate()
    {
        PlanetPromptView view = PlanetPromptView.Instance;

        if (view == null)
            return;

        UpdateInfo(view);

        if (_delivery == null)
        {
            _delivery = FindDelivery();
            _collector = _delivery != null ? _delivery.GetComponent<ResourceCollector>() : null;
        }

        if (_camera == null)
            _camera = Camera.main;

        bool show = _delivery != null && _collector != null && _camera != null
            && _delivery.NearbyPlanet == _planet
            && _planet.Remaining > 0
            && _collector.Count > 0;

        if (!show)
        {
            view.HidePrompt(this);
            return;
        }

        Vector3 center = _planet.transform.position;
        Vector3 toShip = _delivery.transform.position - center;
        Vector3 anchor = toShip.sqrMagnitude > 0.0001f
            ? center + toShip.normalized * _planet.SurfaceRadius
            : center;

        Vector3 screen = _camera.WorldToScreenPoint(anchor);

        if (screen.z <= 0f)
        {
            view.HidePrompt(this);
            return;
        }

        string text = string.Format(_format, _delivery.KeyLabel, _collector.Count, _planet.Remaining);
        view.ShowPrompt(this, text, _color, new Vector2(screen.x + _screenOffset.x, screen.y + _screenOffset.y));
    }

    private void UpdateInfo(PlanetPromptView view)
    {
        if (s_lockSystem == null && Time.unscaledTime >= s_nextLockSearch)
        {
            s_nextLockSearch = Time.unscaledTime + 0.5f;
            s_lockSystem = FindFirstObjectByType<TargetLockSystem>();
        }

        IAimLockable locked = _showInfoWhenLocked && s_lockSystem != null ? s_lockSystem.CurrentTarget : null;

        bool focused = locked != null
            && locked.LockPoint != null
            && locked.LockPoint.GetComponentInParent<ResourcePlanet>() == _planet;

        if (_camera == null)
            _camera = Camera.main;

        Vector3 screen = focused && _camera != null
            ? _camera.WorldToScreenPoint(_planet.transform.position)
            : Vector3.zero;

        if (!focused || screen.z <= 0f)
        {
            view.HideInfo(this);
            return;
        }

        string text = _planet.IsFull
            ? "Planeta completo"
            : $"Faltam {_planet.Remaining} recursos\n({_planet.Delivered}/{_planet.Capacity} entregues)";

        view.ShowInfo(this, text, _infoColor, new Vector2(screen.x + _infoOffset.x, screen.y + _infoOffset.y));
    }
}