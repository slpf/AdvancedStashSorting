using System;
using EFT.UI;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedStashSorting.UI;

public class CycleSelector(System.IntPtr pointer) : MonoBehaviour(pointer)
{
    private TextMeshProUGUI _label;

    public static CycleSelector Create(Transform parent, string value, Action onPrevious, Action onNext,
        PhysicalPixelGrid pixelGrid)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));

        GameObject rowObject = new GameObject("CycleSelector", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(),
            Il2CppType.Of<LayoutElement>());
        rowObject.transform.SetParent(parent, false);
        RectTransform rowRect = rowObject.GetComponent<RectTransform>();

        Image background = rowObject.GetComponent<Image>();
        background.color = SortTheme.CategoryRowBg;
        background.raycastTarget = true;

        LayoutElement rowLayoutElement = rowObject.GetComponent<LayoutElement>();
        rowLayoutElement.preferredHeight = pixelGrid.Snap(SortTheme.CategoryRowHeight);

        RectTransform rowContent = UiLayout.CreateHorizontalContent(
            rowRect,
            0f,
            0f,
            pixelGrid.Snap(SortTheme.Spacing),
            true,
            TextAnchor.MiddleCenter);

        CreateArrow(rowContent, true, onPrevious, pixelGrid);

        GameObject labelObject = new GameObject("Value", Il2CppType.Of<RectTransform>(), Il2CppType.Of<LayoutElement>());
        labelObject.transform.SetParent(rowContent, false);
        LayoutElement labelLayoutElement = labelObject.GetComponent<LayoutElement>();
        labelLayoutElement.flexibleWidth = 1f;

        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        UiLayout.SetDefaultFont(label);
        label.text = value;
        label.fontSize = SortTheme.CategoryFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        label.color = SortTheme.CategoryText;

        CreateArrow(rowContent, false, onNext, pixelGrid);

        CycleSelector selector = rowObject.AddComponent<CycleSelector>();
        selector._label = label;

        return selector;
    }

    public void SetValue(string value)
    {
        if (_label != null) _label.text = value;
    }

    private static void CreateArrow(Transform parent, bool left, Action onClick, PhysicalPixelGrid pixelGrid)
    {
        float width = pixelGrid.Snap(18f);
        GameObject arrowObject = new GameObject(left ? "Previous" : "Next", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>(),
            Il2CppType.Of<Button>(), Il2CppType.Of<LayoutElement>());
        arrowObject.transform.SetParent(parent, false);

        Image hitArea = arrowObject.GetComponent<Image>();
        hitArea.color = SortTheme.Transparent;
        hitArea.raycastTarget = true;

        LayoutElement layoutElement = arrowObject.GetComponent<LayoutElement>();
        layoutElement.preferredWidth = width;
        layoutElement.minWidth = width;

        Button button = arrowObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        if (onClick != null)
            button.onClick.AddListener(() =>
            {
                UiSound.Play(EUISoundType.ButtonClick);
                onClick();
            });

        ChevronGraphic.CreateFixed(arrowObject.transform, width, pixelGrid.Snap(SortTheme.ToggleCheckThickness), left);
    }
}
