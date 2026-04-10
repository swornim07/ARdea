using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles the landing scene catalog and main navigation.
/// The scene is styled as the new storefront home page while
/// keeping the main project's Firebase-driven functionality.
/// </summary>
public class LandingController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI welcomeText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Transform catalogContentRoot;
    [SerializeField] private Button openARButton;
    [SerializeField] private Button openAdminButton;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button seedCatalogButton;
    [SerializeField] private Button logoutButton;
    [SerializeField] private GameObject loadingPanel;

    private readonly List<FurnitureData> catalog = new();
    private readonly HashSet<string> favouriteIds = new();
    private string selectedCategory = "All";
    private string preferredFurnitureId;

    private async void Start()
    {
        WireButtons();
        await InitializeAsync();
    }

    private void WireButtons()
    {
        openARButton.onClick.AddListener(OpenPreferredInAr);
        openAdminButton.onClick.AddListener(() => SceneLoader.Instance.LoadAdminScene());
        refreshButton.onClick.AddListener(() => _ = RefreshHomeAsync());
        seedCatalogButton.onClick.AddListener(() => _ = SeedCatalogAsync());
        logoutButton.onClick.AddListener(HandleLogout);
    }

    private async Task InitializeAsync()
    {
        ShowLoading(true);

        if (!await AuthManager.Instance.EnsureInitializedAsync() || !AuthManager.Instance.IsAuthenticated())
        {
            SceneLoader.Instance.LoadLoginScene();
            return;
        }

        string displayName = AuthManager.Instance.GetCurrentUser()?.DisplayName;
        welcomeText.text = $"Welcome back, {(string.IsNullOrWhiteSpace(displayName) ? "Designer" : displayName)}";
        openAdminButton.gameObject.SetActive(AuthManager.Instance.IsAdmin());
        seedCatalogButton.gameObject.SetActive(AuthManager.Instance.IsAdmin());

        await RefreshHomeAsync();
    }

    private async Task RefreshHomeAsync()
    {
        ShowLoading(true);
        statusText.text = "Refreshing the storefront...";

        catalog.Clear();
        catalog.AddRange(await FirestoreManager.Instance.GetFurnitureCatalog());
        await LoadFavouritesAsync();

        if (catalog.Count > 0 && string.IsNullOrWhiteSpace(preferredFurnitureId))
        {
            preferredFurnitureId = catalog[0].furnitureId;
        }

        RenderCatalog();
        statusText.text = catalog.Count == 0
            ? "No catalog items yet. Add products from the admin panel."
            : $"{catalog.Count} product(s) available in your showroom.";
        ShowLoading(false);
    }

    private async Task LoadFavouritesAsync()
    {
        favouriteIds.Clear();

        string userId = AuthManager.Instance.GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        List<string> ids = await FirestoreManager.Instance.GetUserFavourites(userId);
        foreach (string id in ids)
        {
            favouriteIds.Add(id);
        }
    }

    private async Task SeedCatalogAsync()
    {
        ShowLoading(true);
        statusText.text = "Seeding starter catalog...";
        await FirestoreManager.Instance.SeedStarterCatalogIfEmpty();
        await RefreshHomeAsync();
    }

    private void RenderCatalog()
    {
        RuntimeUIFactory.ClearChildren(catalogContentRoot);

        CreateHeroCard();
        CreateProfileCard();
        CreateCategoryCard();

        List<FurnitureData> filtered = GetFilteredCatalog();
        RenderSection("Popular Picks", filtered.OrderByDescending(item => item.favouriteCount).ThenBy(item => item.name), 4);
        RenderSection("Fresh Home Ideas", filtered.OrderBy(item => item.category).ThenBy(item => item.name), 6);

        List<FurnitureData> favourites = catalog.Where(item => favouriteIds.Contains(item.furnitureId)).ToList();
        if (favourites.Count > 0)
        {
            RenderSection("Saved Favourites", favourites, favourites.Count);
        }
    }

    private void CreateHeroCard()
    {
        Image heroCard = RuntimeUIFactory.CreateCard("HeroCard", catalogContentRoot, new Color(1f, 1f, 1f, 0.96f));
        RuntimeUIFactory.CreateSpriteImage("HeroImage", heroCard.transform, TemplateAssetCatalog.LoadSprite("Texture/UI/HomeTopImage"), 240f);
        RuntimeUIFactory.CreateText("HeroTitle", heroCard.transform, "ARdea Home Studio", 34, FontStyles.Bold);
        RuntimeUIFactory.CreateText("HeroSubtitle", heroCard.transform, "Browse the catalog, favourite pieces you like, and open any item directly in AR for placement.", 22, FontStyles.Normal);

        RectTransform actionRow = RuntimeUIFactory.CreateContainer("HeroActions", heroCard.transform, true, 12);
        RuntimeUIFactory.CreateButton("OpenArHeroButton", actionRow, "Open AR", OpenPreferredInAr, TemplateAssetCatalog.PrimaryTint);
        if (AuthManager.Instance.IsAdmin())
        {
            RuntimeUIFactory.CreateButton("AdminHeroButton", actionRow, "Admin Panel", () => SceneLoader.Instance.LoadAdminScene(), TemplateAssetCatalog.AccentTint);
        }
    }

    private void CreateProfileCard()
    {
        string email = AuthManager.Instance.GetCurrentUser()?.Email ?? "Unknown";
        Image profileCard = RuntimeUIFactory.CreateCard("ProfileSummary", catalogContentRoot, new Color(1f, 1f, 1f, 0.92f));
        RuntimeUIFactory.CreateText("ProfileTitle", profileCard.transform, "Account Snapshot", 28, FontStyles.Bold);
        RuntimeUIFactory.CreateText("ProfileEmail", profileCard.transform, email, 22, FontStyles.Italic);
        RuntimeUIFactory.CreateText("ProfileStats", profileCard.transform, $"Favourites: {favouriteIds.Count} | Current filter: {selectedCategory}", 21);

        RectTransform row = RuntimeUIFactory.CreateContainer("ProfileActions", profileCard.transform, true, 12);
        RuntimeUIFactory.CreateButton("RefreshHomeButton", row, "Refresh", () => _ = RefreshHomeAsync(), TemplateAssetCatalog.PrimaryTint);
        RuntimeUIFactory.CreateButton("LogoutHomeButton", row, "Logout", HandleLogout, TemplateAssetCatalog.AccentTint);
    }

    private void CreateCategoryCard()
    {
        Image card = RuntimeUIFactory.CreateCard("CategoryCard", catalogContentRoot, new Color(1f, 1f, 1f, 0.92f));
        RuntimeUIFactory.CreateText("CategoryTitle", card.transform, "Browse by Category", 28, FontStyles.Bold);
        RectTransform chips = RuntimeUIFactory.CreateContainer("CategoryChips", card.transform, true, 10, TextAnchor.MiddleLeft);
        RuntimeUIFactory.CreateChipButton("AllChip", chips, "All", () => SetCategory("All"), selectedCategory == "All");

        foreach (string category in catalog.Select(item => item.category).Where(category => !string.IsNullOrWhiteSpace(category)).Distinct().OrderBy(category => category))
        {
            string categoryCopy = category;
            RuntimeUIFactory.CreateChipButton($"{categoryCopy}Chip", chips, categoryCopy, () => SetCategory(categoryCopy), selectedCategory == categoryCopy);
        }
    }

    private void SetCategory(string category)
    {
        selectedCategory = category;
        RenderCatalog();
    }

    private List<FurnitureData> GetFilteredCatalog()
    {
        return selectedCategory == "All"
            ? catalog.ToList()
            : catalog.Where(item => item.category == selectedCategory).ToList();
    }

    private void RenderSection(string title, IEnumerable<FurnitureData> items, int maxItems)
    {
        List<FurnitureData> sectionItems = items.Take(maxItems).ToList();
        if (sectionItems.Count == 0)
        {
            return;
        }

        Image sectionCard = RuntimeUIFactory.CreateCard($"{title}Section", catalogContentRoot, new Color(1f, 1f, 1f, 0.92f));
        RuntimeUIFactory.CreateText("SectionTitle", sectionCard.transform, title, 30, FontStyles.Bold);

        foreach (FurnitureData furniture in sectionItems)
        {
            CreateFurnitureCard(sectionCard.transform, furniture);
            RuntimeUIFactory.CreateSpacer("CardSpacer", sectionCard.transform, 6f);
        }
    }

    private void CreateFurnitureCard(Transform parent, FurnitureData furniture)
    {
        Image card = RuntimeUIFactory.CreateCard($"{furniture.name}Card", parent, new Color(0.99f, 0.98f, 0.99f, 0.98f));
        RuntimeUIFactory.CreateSpriteImage("Thumbnail", card.transform, TemplateAssetCatalog.GetFurnitureThumbnail(furniture), 210f);
        RuntimeUIFactory.CreateText("Title", card.transform, furniture.name, 28, FontStyles.Bold);
        RuntimeUIFactory.CreateText("Meta", card.transform, $"{furniture.category} | {furniture.GetPriceLabel()} | Model: {furniture.modelName}", 21, FontStyles.Italic);

        string description = string.IsNullOrWhiteSpace(furniture.description)
            ? "No description provided yet."
            : furniture.description;
        RuntimeUIFactory.CreateText("Description", card.transform, description, 21);

        RectTransform buttonRow = RuntimeUIFactory.CreateContainer("Actions", card.transform, true, 10);
        RuntimeUIFactory.CreateButton("PreviewArButton", buttonRow, "Open In AR", () => OpenFurnitureInAr(furniture), TemplateAssetCatalog.PrimaryTint);
        RuntimeUIFactory.CreateButton("FavouriteButton", buttonRow, favouriteIds.Contains(furniture.furnitureId) ? "Unfavourite" : "Favourite", () => _ = ToggleFavouriteAsync(furniture), TemplateAssetCatalog.AccentTint);
        RuntimeUIFactory.CreateButton("BuyButton", buttonRow, "Open Seller", () => Application.OpenURL(furniture.sellerURL), Constants.AccentColor);
    }

    private async Task ToggleFavouriteAsync(FurnitureData furniture)
    {
        string userId = AuthManager.Instance.GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(furniture?.furnitureId))
        {
            return;
        }

        ShowLoading(true);
        bool currentlyFavourite = favouriteIds.Contains(furniture.furnitureId);
        bool success = currentlyFavourite
            ? await FirestoreManager.Instance.RemoveFromFavourites(userId, furniture.furnitureId)
            : await FirestoreManager.Instance.AddToFavourites(userId, furniture.furnitureId);

        if (success)
        {
            if (currentlyFavourite)
            {
                favouriteIds.Remove(furniture.furnitureId);
            }
            else
            {
                favouriteIds.Add(furniture.furnitureId);
            }

            RenderCatalog();
            statusText.text = currentlyFavourite
                ? $"{furniture.name} removed from favourites."
                : $"{furniture.name} added to favourites.";
        }
        else
        {
            statusText.text = "Could not update favourites right now.";
        }

        ShowLoading(false);
    }

    private void OpenPreferredInAr()
    {
        FurnitureData preferred = catalog.FirstOrDefault(item => item.furnitureId == preferredFurnitureId) ?? catalog.FirstOrDefault();
        if (preferred == null)
        {
            statusText.text = "Add products first, then open AR.";
            return;
        }

        OpenFurnitureInAr(preferred);
    }

    private void OpenFurnitureInAr(FurnitureData furniture)
    {
        preferredFurnitureId = furniture.furnitureId;
        PlayerPrefs.SetString(Constants.SelectedFurniturePlayerPrefsKey, furniture.furnitureId);
        SceneLoader.Instance.LoadARScene();
    }

    private void HandleLogout()
    {
        AuthManager.Instance.SignOut();
        PlayerPrefs.DeleteKey(Constants.SelectedFurniturePlayerPrefsKey);
        SceneLoader.Instance.LoadLoginScene();
    }

    private void ShowLoading(bool show)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(show);
        }
    }
}
