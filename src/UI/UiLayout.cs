using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedStashSorting.UI;

public static class UiLayout
{
    public static void SetDefaultFont(TextMeshProUGUI text)
    {
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
    }

    public static RectTransform CreateStroke(Transform parent, Color color)
    {
        GameObject stroke = new GameObject("Stroke", Il2CppType.Of<RectTransform>(), Il2CppType.Of<Image>());
        Image image = stroke.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    public static void SetStroke(RectTransform rect, Vector2 start, Vector2 end, float thickness)
    {
        Vector2 direction = end - start;
        rect.anchoredPosition = (start + end) * 0.5f;
        rect.sizeDelta = new Vector2(direction.magnitude, thickness);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    public static RectTransform CreateHorizontalContent(
        RectTransform parent,
        float leftPadding,
        float rightPadding,
        float spacing,
        bool forceExpandHeight,
        TextAnchor alignment)
    {
        GameObject contentObject = new GameObject("Content", Il2CppType.Of<RectTransform>(), Il2CppType.Of<HorizontalLayoutGroup>());
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.SetParent(parent, false);
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = new Vector2(leftPadding, 0f);
        contentRect.offsetMax = new Vector2(-rightPadding, 0f);

        HorizontalLayoutGroup layout = contentObject.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset();
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = forceExpandHeight;
        layout.childAlignment = alignment;
        return contentRect;
    }
}
