using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MissionMapController : MonoBehaviour
{
    private const string PointActionName = "UI/Point";
    private const string ClickActionName = "UI/Click";

    [Tooltip("Janela de confirmação.")]
    [SerializeField] private MissionConfirmPanel _confirmPanel;

    [Tooltip("Câmara que vê o mapa. Se vazia, usa a câmara principal.")]
    [SerializeField] private Camera _camera;

    [Tooltip("Nome da cena do hangar.")]
    [SerializeField] private string _hangarSceneName = "Ship_Upgrades";

    [Tooltip("Distância máxima do raio.")]
    [SerializeField, Min(1f)] private float _maxDistance = 200f;

    private InputAction _point;
    private InputAction _click;
    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private MissionZone _hovered;
    private MissionZone _pending;

    private void Awake()
    {
        _point = InputSystem.actions.FindAction(PointActionName);
        _click = InputSystem.actions.FindAction(ClickActionName);

        if (_camera == null)
            _camera = Camera.main;
    }

    private void OnEnable()
    {
        _confirmPanel.OnConfirmed += HandleConfirmed;
        _confirmPanel.OnCancelled += HandleCancelled;
    }

    private void OnDisable()
    {
        _confirmPanel.OnConfirmed -= HandleConfirmed;
        _confirmPanel.OnCancelled -= HandleCancelled;
        SetHovered(null);
    }

    private void Update()
    {
        // Com a janela aberta não se escolhe outra secção.
        if (_pending != null || _point == null || _click == null)
            return;

        MissionZone zone = IsPointerOverUi() ? null : Pick();
        SetHovered(zone);

        // Secções bloqueadas ou sem missão fazem realce vermelho mas não se podem clicar.
        if (zone != null && zone.IsAvailable && _click.WasPressedThisFrame())
            Select(zone);
    }

    private MissionZone Pick()
    {
        Ray ray = _camera.ScreenPointToRay(_point.ReadValue<Vector2>());
        int count = Physics.RaycastNonAlloc(ray, _hits, _maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        // Escolhe a secção mais próxima; outros colliders (mesa, decoração) não bloqueiam o clique.
        MissionZone nearest = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (_hits[i].distance >= nearestDistance)
                continue;

            MissionZone zone = _hits[i].collider.GetComponentInParent<MissionZone>();
            if (zone != null)
            {
                nearest = zone;
                nearestDistance = _hits[i].distance;
            }
        }

        return nearest;
    }

    private void Select(MissionZone zone)
    {
        SetHovered(null);
        _pending = zone;
        zone.SetSelected(true);
        _confirmPanel.Show(zone.Mission);
    }

    private void HandleConfirmed()
    {
        if (_pending == null)
            return;

        MissionSelection.Select(_pending.Mission);
        SceneManager.LoadScene(_hangarSceneName);
    }

    private void HandleCancelled()
    {
        if (_pending == null)
            return;

        _pending.SetSelected(false);
        _pending = null;
    }

    private void SetHovered(MissionZone zone)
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