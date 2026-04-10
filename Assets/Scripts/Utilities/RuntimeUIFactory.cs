using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Small helper methods for building simple runtime UI lists.
/// </summary>
public static class RuntimeUIFactory
{
    public static void ClearChildren(Transform root)
    {
        for (int index = root.childCount - 1; index >= 0; index--)
        {
            Object.Destroy(root.GetChild(index).gameObject);
        }
    }

    public static RectTransform CreateContainer(string name, Transform parent, bool horizontal, int spacing = 10, TextAnchor childAlignment = TextAnchor.UpperLeft)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);

        if (horizontal)
        {
            HorizontalLayoutGroup layoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
            layoutGroup.childAlignment = childAlignment;
            layoutGroup.spacing = spacing;
            layoutGroup.childControlHeight = true;
            layoutGroup.childControlWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childForceExpandWidth = true;
        }
        else
        {
            VerticalLayoutGroup layoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
            layoutGroup.childAlignment = childAlignment;
            layoutGroup.spacing = spacing;
            layoutGroup.childControlHeight = true;
            layoutGroup.childControlWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childForceExpandWidth = true;
        }

        ContentSizeFitter fitter = gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        return rectTransform;
    }

    public static Image CreateCard(string name, Transform parent, Color? backgroundColor = null)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);

        Image image = gameObject.GetComponent<Image>();
        image.color = backgroundColor ?? Constants.PanelColor;
        if (TemplateAssetCatalog.LoadSprite("Texture/UI/MenuBG") != null)
        {
            image.sprite = TemplateAssetCatalog.LoadSprite("Texture/UI/MenuBG");
            image.type = Image.Type.Sliced;
        }

        LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
        layoutElement.minHeight = 120f;
        layoutElement.preferredHeight = -1f;

        VerticalLayoutGroup layoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
        layoutGroup.padding = new RectOffset(18, 18, 18, 18);
        layoutGroup.spacing = 10;
        layoutGroup.childAlignment = TextAnchor.UpperLeft;
        layoutGroup.childControlHeight = true;
        layoutGroup.childControlWidth = true;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.childForceExpandWidth = true;

        ContentSizeFitter fitter = gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return image;
    }

    public static Image CreateSpriteImage(string name, Transform parent, Sprite sprite, float preferredHeight, bool preserveAspect = true, Color? color = null)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);

        Image image = gameObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = preserveAspect;
        image.color = color ?? Color.white;

        LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
        layoutElement.preferredHeight = preferredHeight;
        layoutElement.minHeight = preferredHeight;
        return image;
    }

    public static RectTransform CreateSpacer(string name, Transform parent, float height)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(LayoutElement));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);

        LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
        layoutElement.preferredHeight = height;
        layoutElement.minHeight = height;
        return rectTransform;
    }

    public static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string text,
        int fontSize = 30,
        FontStyles fontStyle = FontStyles.Normal,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left,
        Color? color = null)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);

        TextMeshProUGUI textComponent = gameObject.GetComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = fontStyle;
        textComponent.alignment = alignment;
        textComponent.color = color ?? new Color(0.14f, 0.16f, 0.16f, 1f);
        textComponent.textWrappingMode = TextWrappingModes.Normal;

        gameObject.GetComponent<LayoutElement>().preferredHeight = -1f;
        return textComponent;
    }

    public static Button CreateButton(string name, Transform parent, string label, UnityAction onClick, Color? backgroundColor = null)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.sizeDelta = new Vector2(0f, 52f);

        Image image = gameObject.GetComponent<Image>();
        image.color = backgroundColor ?? Constants.PrimaryColor;

        Button button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
        layoutElement.minHeight = 52f;

        TextMeshProUGUI labelText = CreateText("Label", rectTransform, label, 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        RectTransform labelRect = labelText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return button;
    }

    public static Button CreateChipButton(string name, Transform parent, string label, UnityAction onClick, bool isActive)
    {
        Color backgroundColor = isActive ? TemplateAssetCatalog.PrimaryTint : new Color(1f, 1f, 1f, 0.92f);
        Color textColor = isActive ? Color.white : TemplateAssetCatalog.SoftText;
        Button button = CreateButton(name, parent, label, onClick, backgroundColor);
        TextMeshProUGUI labelText = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (labelText != null)
        {
            labelText.color = textColor;
        }

        LayoutElement layoutElement = button.GetComponent<LayoutElement>();
        if (layoutElement != null)
        {
            layoutElement.preferredWidth = 180f;
        }

        return button;
    }
}
