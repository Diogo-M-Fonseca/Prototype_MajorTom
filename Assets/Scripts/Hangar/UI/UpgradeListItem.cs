using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class UpgradeListItem : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Action _onClick;
    private Action _onBeginDrag;
    private Action _onEndDrag;
    private bool _dragging;

    public void Setup(Action onClick, Action onBeginDrag, Action onEndDrag)
    {
        _onClick = onClick;
        _onBeginDrag = onBeginDrag;
        _onEndDrag = onEndDrag;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left)
            _onClick?.Invoke();
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || _onBeginDrag == null)
            return;

        _dragging = true;
        _onBeginDrag();
    }

    public void OnDrag(PointerEventData e) { }

    public void OnEndDrag(PointerEventData e)
    {
        if (!_dragging)
            return;

        _dragging = false;
        _onEndDrag?.Invoke();
    }
}
