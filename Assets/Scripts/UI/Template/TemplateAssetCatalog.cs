using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Loads reusable template sprites and applies the purchased visual language
/// to runtime-generated UI without importing the older scene setup.
/// </summary>
public static class TemplateAssetCatalog
{
    public static readonly Color PrimaryTint = new(0.56f, 0.39f, 0.64f, 0.96f);
    public static readonly Color AccentTint = new(0.88f, 0.55f, 0.41f, 0.98f);
    public static readonly Color SoftPanelTint = new(1f, 1f, 1f, 0.95f);
    public static readonly Color SoftText = new(0.23f, 0.18f, 0.28f, 1f);

    public static Sprite LoadSprite(string relativePath)
    {
        return Resources.Load<Sprite>($"TemplateUI/{relativePath}");
    }

    public static Sprite GetFurnitureThumbnail(FurnitureData furniture)
    {
        if (furniture == null)
        {
            return LoadSprite("ModelImages/Sofa3Seater");
        }

        string modelName = furniture.modelName?.ToLowerInvariant() ?? string.Empty;
        string category = furniture.category?.ToLowerInvariant() ?? string.Empty;

        if (modelName.Contains("chair") || category.Contains("chair"))
        {
            return LoadSprite("ModelImages/Chair");
        }

        if (modelName.Contains("sofa") || category.Contains("sofa"))
        {
            return LoadSprite("ModelImages/Sofa3Seater");
        }

        if (modelName.Contains("table") || category.Contains("table"))
        {
            return LoadSprite("ModelImages/WoodenTable");
        }

        if (modelName.Contains("lamp") || category.Contains("light"))
        {
            return LoadSprite("ModelImages/TeapoyTable");
        }

        if (modelName.Contains("book") || category.Contains("storage"))
        {
            return LoadSprite("ModelImages/WoodenTable");
        }

        return LoadSprite("ModelImages/Sofa2Seater") ?? LoadSprite("ModelImages/Sofa3Seater");
    }

    public static void StyleButton(Button button, Color? tint = null)
    {
        if (button == null)
        {
            return;
        }

        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = LoadSprite("Texture/UI/InputBox");
            image.type = Image.Type.Sliced;
            image.color = tint ?? PrimaryTint;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.95f);
        colors.pressedColor = new Color(0.92f, 0.92f, 0.92f, 0.95f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
        }
    }

    public static void StyleInput(TMP_InputField inputField)
    {
        if (inputField == null)
        {
            return;
        }

        Image image = inputField.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = LoadSprite("Texture/UI/InputBox");
            image.type = Image.Type.Sliced;
            image.color = SoftPanelTint;
        }

        TMP_Text text = inputField.textComponent;
        if (text != null)
        {
            text.color = SoftText;
            text.fontStyle = FontStyles.Bold;
        }

        Graphic placeholder = inputField.placeholder;
        if (placeholder is TMP_Text placeholderText)
        {
            placeholderText.color = new Color(SoftText.r, SoftText.g, SoftText.b, 0.48f);
        }
    }

    public static void StyleCard(Image image, Color? tint = null)
    {
        if (image == null)
        {
            return;
        }

        image.sprite = LoadSprite("Texture/UI/MenuBG");
        image.type = Image.Type.Sliced;
        image.color = tint ?? SoftPanelTint;
    }

    public static Image EnsureFullscreenImage(Transform parent, string childName, Sprite sprite, Color color)
    {
        Transform existing = parent.Find(childName);
        GameObject gameObject;
        if (existing == null)
        {
            gameObject = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.SetAsFirstSibling();
        }
        else
        {
            gameObject = existing.gameObject;
        }

        Image image = gameObject.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
