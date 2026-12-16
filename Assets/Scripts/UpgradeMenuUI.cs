using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UpgradeMenuUI : MonoBehaviour
{
    [Header("Sistema")]
    [SerializeField] private PlayerWallet _wallet;
    [SerializeField] private UpgradeShop _shop;
    [SerializeField] private UpgradeStorage _storage;
    [SerializeField] private ShipLoadout _loadout;

    [Header("UI")]
    [SerializeField] private Button _shopTab;
    [SerializeField] private Button _storageTab;
    [Tooltip("O Content do Scroll View.")]
    [SerializeField] private RectTransform _listContent;
    [Tooltip("O quadrado onde a grelha é desenhada.")]
    [SerializeField] private RectTransform _gridArea;

    [Header("Aspeto")]
    [SerializeField] private float _itemHeight = 90f;
    [SerializeField] private float _cellGap = 4f;
    [SerializeField] private Color _emptyColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color _blockedColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.3f, 0.65f);
    [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.65f);

    private const string PointActionName = "UI/Point";
    private const string RotateActionName = "RotateUpgrade";
    private const string UninstallActionName = "UninstallUpgrade";

    private InputAction _point;
    private InputAction _rotateAction;
    private InputAction _uninstallAction;

    private bool _showingShop = true;
    private RectTransform _container;
    private Image[,] _cellImages;
    private float _cellSize;
    private UpgradeData _dragged;
    private int _rotation;
    private readonly List<Image> _ghost = new List<Image>();

    private void Awake()
    {
        _point = InputSystem.actions.FindAction(PointActionName);
        _rotateAction = InputSystem.actions.FindAction(RotateActionName);
        _uninstallAction = InputSystem.actions.FindAction(UninstallActionName);
    }

    private void OnEnable()
    {
        _shopTab.onClick.AddListener(ShowShop);
        _storageTab.onClick.AddListener(ShowStorage);
        _wallet.OnChanged += RefreshList;
        _storage.OnChanged += RefreshList;
        _loadout.OnChanged += RefreshAll;
        RefreshAll();
    }

    private void OnDisable()
    {
        _shopTab.onClick.RemoveListener(ShowShop);
        _storageTab.onClick.RemoveListener(ShowStorage);
        _wallet.OnChanged -= RefreshList;
        _storage.OnChanged -= RefreshList;
        _loadout.OnChanged -= RefreshAll;
        CancelDrag();
    }

    private void Start()
    {
        RefreshAll();
    }

    private void ShowShop()
    {
        _showingShop = true;
        RefreshList();
    }

    private void ShowStorage()
    {
        _showingShop = false;
        RefreshList();
    }

    private void RefreshAll()
    {
        if (_loadout.Grid == null)
            return;

        if (_container == null)
            BuildGrid();

        RefreshGrid();
        RefreshList();
    }

    private void RefreshList()
    {
        for (int i = _listContent.childCount - 1; i >= 0; i--)
        {
            GameObject child = _listContent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        VerticalLayoutGroup layout = _listContent.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = _listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = _listContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        _shopTab.interactable = !_showingShop;
        _storageTab.interactable = _showingShop;

        if (_showingShop)
        {
            if (_shop.Catalog == null)
                return;

            foreach (UpgradeData data in _shop.Catalog)
            {
                if (data != null)
                    CreateItem(data, true);
            }
        }
        else
        {
            foreach (UpgradeData data in _storage.Items)
                CreateItem(data, false);
        }
    }

    private void CreateItem(UpgradeData data, bool isShop)
    {
        Image background = CreateImage("Item_" + data.Id, _listContent);
        bool enabledItem = !isShop || _shop.CanBuy(data);
        Color color = data.Color;
        color.a = enabledItem ? 0.55f : 0.2f;
        background.color = color;
        background.gameObject.AddComponent<LayoutElement>().preferredHeight = _itemHeight;

        GameObject label = new GameObject("Label", typeof(RectTransform));
        label.transform.SetParent(background.transform, false);
        RectTransform rect = (RectTransform)label.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(10f, 4f);
        rect.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
        text.fontSize = 26f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        text.text = data.DisplayName;
        if (isShop)
            text.text += "\n<size=70%>" + FormatCost(data.Cost) + "</size>";

        UpgradeListItem item = background.gameObject.AddComponent<UpgradeListItem>();
        if (isShop)
            item.Setup(() => _shop.TryBuy(data), null, null);
        else
            item.Setup(null, () => BeginDrag(data), EndDrag);
    }

    private static string FormatCost(UpgradeCost cost)
    {
        if (cost == null || cost.IsFree)
            return "Free";
        if (cost.Resources == 0)
            return cost.Money + "$";
        if (cost.Money == 0)
            return cost.Resources + " res";
        return cost.Money + "$ + " + cost.Resources + " res";
    }

    private void BuildGrid()
    {
        UpgradeGridData layout = _loadout.Grid.Layout;
        _cellSize = Mathf.Min(_gridArea.rect.width / layout.Width, _gridArea.rect.height / layout.Height);

        _container = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>();
        _container.SetParent(_gridArea, false);
        _container.anchorMin = _container.anchorMax = new Vector2(0.5f, 0.5f);
        _container.pivot = new Vector2(0f, 1f);
        _container.sizeDelta = new Vector2(layout.Width, layout.Height) * _cellSize;
        _container.anchoredPosition = new Vector2(-_container.sizeDelta.x, _container.sizeDelta.y) * 0.5f;

        _cellImages = new Image[layout.Width, layout.Height];
        for (int x = 0; x < layout.Width; x++)
        {
            for (int y = 0; y < layout.Height; y++)
            {
                Image cell = CreateImage("Cell_" + x + "_" + y, _container);
                cell.raycastTarget = false;
                Place(cell.rectTransform, new Vector2(x, y) * _cellSize);
                _cellImages[x, y] = cell;
            }
        }
    }

    private void RefreshGrid()
    {
        UpgradeGrid grid = _loadout.Grid;
        for (int x = 0; x < grid.Layout.Width; x++)
        {
            for (int y = 0; y < grid.Layout.Height; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                PlacedUpgrade placed = grid.GetAt(cell);
                if (placed != null)
                    _cellImages[x, y].color = placed.Data.Color;
                else
                    _cellImages[x, y].color = grid.Layout.IsBlocked(cell) ? _blockedColor : _emptyColor;
            }
        }
    }

    private void Update()
    {
        if (_container == null || _point == null)
            return;

        Vector2 local = MouseInGrid();
        Vector2Int cell = new Vector2Int(Mathf.FloorToInt(local.x / _cellSize), Mathf.FloorToInt(local.y / _cellSize));

        if (_dragged != null)
        {
            if (_rotateAction != null && _rotateAction.WasPressedThisFrame())
                _rotation = (_rotation + 1) % 4;

            DrawGhost(local, cell);
        }
        else if (_uninstallAction != null && _uninstallAction.WasPressedThisFrame())
        {
            PlacedUpgrade placed = _loadout.Grid.GetAt(cell);
            if (placed != null)
                _loadout.Uninstall(placed);
        }
    }

    /// Posição do rato relativa ao canto superior esquerdo da grelha, com Y para baixo.
    private Vector2 MouseInGrid()
    {
        Canvas canvas = _container.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _container, _point.ReadValue<Vector2>(), cam, out Vector2 local);
        return new Vector2(local.x, -local.y);
    }

    private void BeginDrag(UpgradeData data)
    {
        CancelDrag();
        _dragged = data;
        _rotation = 0;
    }

    private void EndDrag()
    {
        if (_dragged == null || _container == null)
            return;

        UpgradeData data = _dragged;
        int rotation = _rotation;
        CancelDrag();

        Vector2 local = MouseInGrid();
        Vector2Int cell = new Vector2Int(Mathf.FloorToInt(local.x / _cellSize), Mathf.FloorToInt(local.y / _cellSize));
        _loadout.TryInstall(data, cell, rotation);
    }

    private void CancelDrag()
    {
        _dragged = null;
        foreach (Image image in _ghost)
        {
            if (image != null)
                Destroy(image.gameObject);
        }
        _ghost.Clear();
    }

    private void DrawGhost(Vector2 local, Vector2Int cell)
    {
        if (_dragged.Shape == null)
            return;

        Vector2Int[] cells = _dragged.Shape.GetCells(_rotation);
        while (_ghost.Count < cells.Length)
        {
            Image image = CreateImage("Ghost", _container);
            image.raycastTarget = false;
            _ghost.Add(image);
        }

        bool inside = _loadout.Grid.Layout.IsInside(cell);
        Vector2 origin = inside ? (Vector2)cell * _cellSize : local;
        Color color = _dragged.Color;
        if (inside)
            color = _loadout.CanInstall(_dragged, cell, _rotation) ? _validColor : _invalidColor;

        for (int i = 0; i < _ghost.Count; i++)
        {
            bool used = i < cells.Length;
            _ghost[i].gameObject.SetActive(used);
            if (!used)
                continue;

            _ghost[i].color = color;
            Place(_ghost[i].rectTransform, origin + (Vector2)cells[i] * _cellSize);
        }
    }

    private void Place(RectTransform rect, Vector2 topLeft)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = Vector2.one * (_cellSize - _cellGap);
        rect.anchoredPosition = new Vector2(topLeft.x + _cellGap * 0.5f, -topLeft.y - _cellGap * 0.5f);
    }

    private static Image CreateImage(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        return go.GetComponent<Image>();
    }
}