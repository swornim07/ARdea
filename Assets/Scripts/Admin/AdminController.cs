using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles admin-only catalog CRUD.
/// </summary>
public class AdminController : MonoBehaviour
{
    [Header("Form")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField descriptionInput;
    [SerializeField] private TMP_InputField priceInput;
    [SerializeField] private TMP_InputField sellerUrlInput;
    [SerializeField] private TMP_InputField widthInput;
    [SerializeField] private TMP_InputField heightInput;
    [SerializeField] private TMP_InputField depthInput;
    [SerializeField] private TMP_Dropdown categoryDropdown;
    [SerializeField] private TMP_Dropdown modelDropdown;

    [Header("Scene UI")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Transform catalogListRoot;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button clearButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button seedButton;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject loadingPanel;

    private readonly List<FurnitureData> catalogItems = new();
    private FurnitureData selectedFurniture;

    private async void Start()
    {
        WireButtons();
        ConfigureDropdowns();
        ClearForm();
        await InitializeAsync();
    }

    private void WireButtons()
    {
        saveButton.onClick.AddListener(() => _ = SaveAsync());
        clearButton.onClick.AddListener(ClearForm);
        deleteButton.onClick.AddListener(() => _ = DeleteAsync());
        refreshButton.onClick.AddListener(() => _ = LoadCatalogAsync());
        seedButton.onClick.AddListener(() => _ = SeedCatalogAsync());
        backButton.onClick.AddListener(() => SceneLoader.Instance.LoadLandingScene());
    }

    private void ConfigureDropdowns()
    {
        categoryDropdown.ClearOptions();
        categoryDropdown.AddOptions(new List<string>(Constants.FurnitureCategories));

        modelDropdown.ClearOptions();
        modelDropdown.AddOptions(new List<string>(FurnitureAssetLibrary.GetModelNames()));
    }

    private async Task InitializeAsync()
    {
        ShowLoading(true);
        if (!await AuthManager.Instance.EnsureInitializedAsync() || !AuthManager.Instance.IsAdmin())
        {
            SceneLoader.Instance.LoadLandingScene();
            return;
        }

        await LoadCatalogAsync();
    }

    private async Task LoadCatalogAsync()
    {
        ShowLoading(true);
        statusText.text = "Loading admin catalog...";
        catalogItems.Clear();
        catalogItems.AddRange(await FirestoreManager.Instance.GetAdminFurnitureCatalog());
        RenderCatalog();
        statusText.text = $"Loaded {catalogItems.Count} catalog item(s).";
        ShowLoading(false);
    }

    private async Task SaveAsync()
    {
        FurnitureData furniture = BuildFurnitureFromForm();
        if (furniture == null)
        {
            return;
        }

        ShowLoading(true);
        bool success = await FirestoreManager.Instance.UpsertFurnitureMetadata(furniture);
        statusText.text = success ? "Catalog item saved." : "Failed to save catalog item.";
        if (success)
        {
            selectedFurniture = null;
            ClearForm();
            await LoadCatalogAsync();
        }
        ShowLoading(false);
    }

    private async Task DeleteAsync()
    {
        if (selectedFurniture == null)
        {
            statusText.text = "Select an item before deleting it.";
            return;
        }

        ShowLoading(true);
        bool success = await FirestoreManager.Instance.DeleteFurnitureMetadata(selectedFurniture.furnitureId);
        statusText.text = success ? "Catalog item archived." : "Failed to archive catalog item.";
        if (success)
        {
            selectedFurniture = null;
            ClearForm();
            await LoadCatalogAsync();
        }
        ShowLoading(false);
    }

    private async Task SeedCatalogAsync()
    {
        ShowLoading(true);
        statusText.text = "Seeding starter catalog...";
        await FirestoreManager.Instance.SeedStarterCatalogIfEmpty();
        await LoadCatalogAsync();
    }

    private void RenderCatalog()
    {
        RuntimeUIFactory.ClearChildren(catalogListRoot);
        foreach (FurnitureData furniture in catalogItems)
        {
            Color cardColor = furniture.isActive ? Constants.PanelColor : new Color(0.85f, 0.85f, 0.85f, 0.85f);
            Image card = RuntimeUIFactory.CreateCard($"{furniture.name}AdminCard", catalogListRoot, cardColor);
            RuntimeUIFactory.CreateSpriteImage("Thumbnail", card.transform, TemplateAssetCatalog.GetFurnitureThumbnail(furniture), 180f);
            RuntimeUIFactory.CreateText("Title", card.transform, furniture.name, 28, FontStyles.Bold);
            RuntimeUIFactory.CreateText("Meta", card.transform, $"{furniture.category} | {furniture.modelName} | {(furniture.isActive ? "Active" : "Archived")}", 22, FontStyles.Italic);
            RuntimeUIFactory.CreateText("Price", card.transform, $"Price: {furniture.GetPriceLabel()} | Seller: {furniture.sellerURL}", 20);
            RuntimeUIFactory.CreateText("Description", card.transform, furniture.description, 22);

            RectTransform buttonRow = RuntimeUIFactory.CreateContainer("Actions", card.transform, true, 12);
            RuntimeUIFactory.CreateButton("EditButton", buttonRow, "Edit", () => PopulateForm(furniture));
            RuntimeUIFactory.CreateButton("OpenLinkButton", buttonRow, "Open Link", () => Application.OpenURL(furniture.sellerURL), Constants.AccentColor);
        }
    }

    private FurnitureData BuildFurnitureFromForm()
    {
        if (string.IsNullOrWhiteSpace(nameInput.text))
        {
            statusText.text = "Furniture name is required.";
            return null;
        }

        if (!double.TryParse(priceInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out double price))
        {
            statusText.text = "Enter a valid price.";
            return null;
        }

        if (!float.TryParse(widthInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float width) ||
            !float.TryParse(heightInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float height) ||
            !float.TryParse(depthInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float depth))
        {
            statusText.text = "Enter valid dimensions.";
            return null;
        }

        string selectedModel = modelDropdown.options[modelDropdown.value].text;
        string selectedCategory = categoryDropdown.options[categoryDropdown.value].text;

        return new FurnitureData
        {
            furnitureId = selectedFurniture?.furnitureId,
            name = nameInput.text.Trim(),
            description = descriptionInput.text.Trim(),
            price = price,
            sellerURL = sellerUrlInput.text.Trim(),
            modelName = selectedModel,
            category = selectedCategory,
            favouriteCount = selectedFurniture?.favouriteCount ?? 0,
            dimensions = new FurnitureDimensions
            {
                width = width,
                height = height,
                depth = depth
            },
            isActive = true
        };
    }

    private void PopulateForm(FurnitureData furniture)
    {
        selectedFurniture = furniture;
        nameInput.text = furniture.name;
        descriptionInput.text = furniture.description;
        priceInput.text = furniture.price.ToString("0.00", CultureInfo.InvariantCulture);
        sellerUrlInput.text = furniture.sellerURL;
        widthInput.text = furniture.dimensions?.width.ToString(CultureInfo.InvariantCulture) ?? "1";
        heightInput.text = furniture.dimensions?.height.ToString(CultureInfo.InvariantCulture) ?? "1";
        depthInput.text = furniture.dimensions?.depth.ToString(CultureInfo.InvariantCulture) ?? "1";
        SetDropdownValue(categoryDropdown, furniture.category);
        SetDropdownValue(modelDropdown, furniture.modelName);
        statusText.text = $"Editing {furniture.name}";
    }

    private void ClearForm()
    {
        selectedFurniture = null;
        nameInput.text = string.Empty;
        descriptionInput.text = string.Empty;
        priceInput.text = "199.99";
        sellerUrlInput.text = "https://example.com";

        FurnitureAssetOption option = FurnitureAssetLibrary.GetOptions()[0];
        widthInput.text = option.SuggestedSize.x.ToString(CultureInfo.InvariantCulture);
        heightInput.text = option.SuggestedSize.y.ToString(CultureInfo.InvariantCulture);
        depthInput.text = option.SuggestedSize.z.ToString(CultureInfo.InvariantCulture);
        SetDropdownValue(categoryDropdown, option.SuggestedCategory);
        SetDropdownValue(modelDropdown, option.ModelName);
    }

    private static void SetDropdownValue(TMP_Dropdown dropdown, string value)
    {
        for (int index = 0; index < dropdown.options.Count; index++)
        {
            if (dropdown.options[index].text == value)
            {
                dropdown.value = index;
                dropdown.RefreshShownValue();
                return;
            }
        }

        dropdown.value = 0;
        dropdown.RefreshShownValue();
    }

    private void ShowLoading(bool show)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(show);
        }
    }
}
