using UnityEngine;

namespace AdvancedStashSorting.UI;

public sealed class SortMenuCanvasMonitor(System.IntPtr pointer) : MonoBehaviour(pointer)
{
    private Canvas _canvas;
    private RectTransform _canvasRect;
    private float _scale;
    private Vector2 _size;

    private void LateUpdate()
    {
        if (_canvas == null)
        {
            SortOrderMenu.InvalidateCanvas(gameObject);
            return;
        }

        float scale = SortTheme.NormalizeScale(_canvas.rootCanvas.scaleFactor);
        Vector2 size = _canvasRect != null ? _canvasRect.rect.size : Vector2.zero;

        if (Mathf.Approximately(_scale, scale) && (_size - size).sqrMagnitude <= 0.01f) return;

        SortOrderMenu.InvalidateCanvas(gameObject);
    }

    public void Initialize(Canvas canvas)
    {
        _canvas = canvas;
        CaptureGeometry();
    }

    private void CaptureGeometry()
    {
        _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;
        _scale = _canvas != null ? SortTheme.NormalizeScale(_canvas.rootCanvas.scaleFactor) : 1f;
        _size = _canvasRect != null ? _canvasRect.rect.size : Vector2.zero;
    }
}
