using System;
using System.Collections.Generic;
using UnityEngine;

public class MissionZone : MonoBehaviour
{
    [Tooltip("Missão desta secção. Sem missão, bloqueada, ou sem cena, a secção não é clicável e fica a vermelho.")]
    [SerializeField] private MissionData _mission;

    [Header("Realce")]
    [Tooltip("Renderers da secção que mudam de cor no realce. Vazio = só o objeto de realce.")]
    [SerializeField] private Renderer[] _tintRenderers;

    [Tooltip("Objeto opcional que também aparece no realce.")]
    [SerializeField] private GameObject _highlightObject;

    [Tooltip("Propriedade de cor do material (URP Lit = _BaseColor, Standard = _Color).")]
    [SerializeField] private string _colorProperty = "_BaseColor";

    [Tooltip("Cor com o rato por cima.")]
    [SerializeField] private Color _hoverColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Tooltip("Cor quando a secção está escolhida e à espera de confirmação.")]
    [SerializeField] private Color _selectedColor = new Color(0.3f, 0.9f, 1f, 1f);

    [Tooltip("Cor quando a secção está bloqueada ou sem missão.")]
    [SerializeField] private Color _blockedColor = new Color(1f, 0.15f, 0.15f, 1f);

    [Tooltip("Quanto a cor de realce se mistura com a cor original.")]
    [SerializeField, Range(0f, 1f)] private float _tintStrength = 0.6f;

    private Color[] _originalColors;
    private MaterialPropertyBlock _block;
    private bool _hovered;
    private bool _selected;

    public MissionData Mission => _mission;

    /// <summary>
    /// Verdadeiro se tem missão, não está bloqueada e a missão tem cena para abrir.
    /// </summary>
    public bool IsAvailable => _mission != null && _mission.IsAvailable;

    /// <summary>
    /// true quando o rato entra na secção, false quando sai.
    /// </summary>
    public event Action<bool> OnHoverChanged;

    /// <summary>
    /// true quando a secção fica escolhida, false quando a escolha é cancelada.
    /// </summary>
    public event Action<bool> OnSelectedChanged;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _originalColors = new Color[_tintRenderers != null ? _tintRenderers.Length : 0];

        for (int i = 0; i < _originalColors.Length; i++)
        {
            Renderer r = _tintRenderers[i];
            _originalColors[i] = r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty(_colorProperty)
                ? r.sharedMaterial.GetColor(_colorProperty)
                : Color.white;
        }

        Refresh();
    }

    public void SetHover(bool hovered)
    {
        if (_hovered == hovered)
            return;

        _hovered = hovered;
        Refresh();
        OnHoverChanged?.Invoke(hovered);
    }

    public void SetSelected(bool selected)
    {
        if (_selected == selected)
            return;

        _selected = selected;
        Refresh();
        OnSelectedChanged?.Invoke(selected);
    }

    private void Refresh()
    {
        bool active = _hovered || _selected;

        if (_highlightObject != null)
            _highlightObject.SetActive(active);

        if (_tintRenderers == null)
            return;

        Color target = !IsAvailable ? _blockedColor : _selected ? _selectedColor : _hoverColor;

        for (int i = 0; i < _tintRenderers.Length; i++)
        {
            Renderer r = _tintRenderers[i];
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(_colorProperty))
                continue;

            if (!active)
            {
                r.SetPropertyBlock(null);
                continue;
            }

            r.GetPropertyBlock(_block);
            _block.SetColor(_colorProperty, Color.Lerp(_originalColors[i], target, _tintStrength));
            r.SetPropertyBlock(_block);
        }
    }
}