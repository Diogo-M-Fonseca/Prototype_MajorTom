using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class HangarClickPicker : MonoBehaviour
{
    private const string PointActionName = "UI/Point";
    private const string ClickActionName = "UI/Click";

    [Tooltip("Estado do hangar.")]
    [SerializeField] private HangarController _hangar;

    [Tooltip("Câmara que vê a nave. Se vazia, usa a câmara principal.")]
    [SerializeField] private Camera _camera;

    [Tooltip("Distância máxima do raio.")]
    [SerializeField, Min(1f)] private float _maxDistance = 100f;

    private InputAction _point;
    private InputAction _click;
    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private HangarClickZone _hovered;

    private void Awake()
    {
        _point = InputSystem.actions.FindAction(PointActionName);
        _click = InputSystem.actions.FindAction(ClickActionName);
        if (_camera == null)
            _camera = Camera.main;
    }

    private void OnEnable()
    {
        _hangar.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _hangar.OnStateChanged -= HandleStateChanged;
        SetHovered(null);
    }

    private void Update()
    {
        if (_hangar.State != HangarState.Hub || _point == null || _click == null)
            return;

        HangarClickZone zone = IsPointerOverUi() ? null : Pick();
        SetHovered(zone);

        if (zone != null && _click.WasPressedThisFrame())
            Activate(zone);
    }

    private HangarClickZone Pick()
    {
        Ray ray = _camera.ScreenPointToRay(_point.ReadValue<Vector2>());
        int count = Physics.RaycastNonAlloc(ray, _hits, _maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        // Escolhe a zona mais próxima; outros colliders não bloqueiam o clique.
        HangarClickZone nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (_hits[i].distance >= nearestDistance)
                continue;

            HangarClickZone zone = _hits[i].collider.GetComponentInParent<HangarClickZone>();
            if (zone != null)
            {
                nearest = zone;
                nearestDistance = _hits[i].distance;
            }
        }
        return nearest;
    }

    private void Activate(HangarClickZone zone)
    {
        SetHovered(null);

        if (zone.Type == HangarZoneType.Upgrades)
            _hangar.EnterUpgrades();
        else
            _hangar.EnterWeapons(zone.WeaponSlot);
    }

    private void HandleStateChanged(HangarState state)
    {
        // Ao sair do Hub apaga o realce; ao voltar, volta a ser calculado no Update.
        if (state != HangarState.Hub)
            SetHovered(null);
    }

    private void SetHovered(HangarClickZone zone)
    {
        if (zone == _hovered)
            return;

        if (_hovered != null)
            _hovered.SetHover(false);

        _hovered = zone;

        if (_hovered != null)
            _hovered.SetHover(true);
    }

    private static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}