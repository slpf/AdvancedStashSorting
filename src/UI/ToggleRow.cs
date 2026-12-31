using System;
using EFT.UI;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AdvancedStashSorting.UI;

public class ToggleRow(System.IntPtr pointer) : MonoBehaviour(pointer), IPointerClickHandler
{
    private CanvasGroup _canvasGroup;
    private GameObject _check;
    private bool _interactable = true;
    private Action<bool> _onChange;
    private bool _value;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_interactable || eventData.button != PointerEventData.InputButton.Left) return;

        UiSound.Play(EUISoundType.MenuCheckBox);

        _value = !_value;

        if (_check != null) _check.SetActive(_value);

        _onChange?.Invoke(_value);
    }

    public static ToggleRow Create(Transform parent, string label, bool initial, Action<bool> onChange,
        PhysicalPixelGrid pixelGrid, string tooltip = null, float? leftPadding = null)
    {
        GameObject go = new GameObject("ToggleRow", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(), Il2CppType.Of<LayoutElement>(),
            Il2CppType.Of<CanvasGroup>());
        go.transform.SetParent(parent, false);
        RectTransform rowRect = go.GetComponent<RectTransform>();
        Image rowBg = go.GetComponent<Image>();
        rowBg.color = SortTheme.Transparent;
        rowBg.raycastTarget = true;
        float rowHeight = pixelGrid.Snap(SortTheme.CategoryRowHeight);
        go.GetComponent<LayoutElement>().preferredHeight = rowHeight;

        RectTransform rowContent = UiLayout.CreateHorizontalContent(
            rowRect,
            pixelGrid.Snap(leftPadding ?? SortTheme.RowTextPadding),
            pixelGrid.Snap(6f),
            pixelGrid.Snap(8f),
            false,
            TextAnchor.MiddleLeft);

        GameObject textGo = new GameObject("T", Il2CppType.Of<RectTransform>());
        textGo.transform.SetParent(rowContent, false);
        TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
        UiLayout.SetDefaultFont(text);
        text.text = label;
        text.fontSize = SortTheme.CategoryFontSize;
        text.alignment = TextAlignmentOptions.Left;
        text.raycastTarget = false;
        text.color = SortTheme.CategoryText;
        LayoutElement textLe = textGo.AddComponent<LayoutElement>();
        textLe.flexibleWidth = 1f;
        textLe.preferredHeight = rowHeight;

        GameObject boxGo = new GameObject("Box", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(), Il2CppType.Of<LayoutElement>());
        boxGo.transform.SetParent(rowContent, false);
        Image boxImg = boxGo.GetComponent<Image>();
        boxImg.color = SortTheme.HandleColor;
        boxImg.raycastTarget = false;
        LayoutElement boxLe = boxGo.GetComponent<LayoutElement>();
        float boxSize = pixelGrid.Snap(SortTheme.ToggleBoxSize);
        boxLe.preferredWidth = boxSize;
        boxLe.minWidth = boxSize;
        boxLe.preferredHeight = boxSize;
        boxLe.minHeight = boxSize;
        boxLe.flexibleHeight = 0f;

        GameObject fillGo = new GameObject("Fill", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>());
        fillGo.transform.SetParent(boxGo.transform, false);
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        float borderThickness = pixelGrid.Snap(SortTheme.BorderThickness);
        fillRect.offsetMin = new Vector2(borderThickness, borderThickness);
        fillRect.offsetMax = new Vector2(-borderThickness, -borderThickness);
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.color = SortTheme.PanelFill;
        fillImg.raycastTarget = false;

        GameObject check = MakeCheckmark(
            boxGo.transform,
            pixelGrid.Snap(SortTheme.ToggleCheckThickness),
            boxSize - 2f * pixelGrid.Snap(2f),
            SortTheme.CategoryText);
        check.SetActive(initial);

        ToggleRow row = go.AddComponent<ToggleRow>();
        row._check = check;
        row._canvasGroup = go.GetComponent<CanvasGroup>();
        row._value = initial;
        row._onChange = onChange;

        if (!string.IsNullOrEmpty(tooltip))
        {
            HoverTooltipArea tooltipArea = go.AddComponent<HoverTooltipArea>();
            tooltipArea.SetMessageText(tooltip, true);
        }

        return row;
    }

    public void SetInteractable(bool interactable)
    {
        _interactable = interactable;

        if (_canvasGroup != null)
        {
            _canvasGroup.interactable = interactable;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.alpha = interactable ? 1f : SortTheme.DisabledAlpha;
        }
    }

    public void SetValue(bool value)
    {
        _value = value;

        if (_check != null) _check.SetActive(value);
    }

    private static GameObject MakeCheckmark(Transform parent, float thickness, float size, Color color)
    {
        GameObject go = new GameObject("Check", Il2CppType.Of<RectTransform>());
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(size, size);

        Vector2 start = new Vector2(-0.40f, 0.02f) * size;
        Vector2 middle = new Vector2(-0.12f, -0.26f) * size;
        Vector2 end = new Vector2(0.40f, 0.30f) * size;
        UiLayout.SetStroke(UiLayout.CreateStroke(rect, color), start, middle, thickness);
        UiLayout.SetStroke(UiLayout.CreateStroke(rect, color), middle, end, thickness);
        return go;
    }
}
