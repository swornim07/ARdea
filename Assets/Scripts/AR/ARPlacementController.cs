using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Handles AR furniture placement, manipulation, and saved layouts.
/// </summary>
public class ARPlacementController : MonoBehaviour
{
    private static readonly List<ARRaycastHit> arHits = new();

    [Header("AR References")]
    [SerializeField] private Camera arCamera;
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private ARCameraManager cameraManager;
    [SerializeField] private Light sceneLight;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI selectedFurnitureText;
    [SerializeField] private TMP_InputField designNameInput;
    [SerializeField] private Transform catalogContentRoot;
    [SerializeField] private Transform savedDesignsContentRoot;
    [SerializeField] private Button backButton;
    [SerializeField] private Button refreshCatalogButton;
    [SerializeField] private Button refreshDesignsButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button saveAsNewButton;
    [SerializeField] private Button clearButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button rotateLeftButton;
    [SerializeField] private Button rotateRightButton;
    [SerializeField] private Button scaleUpButton;
    [SerializeField] private Button scaleDownButton;
    [SerializeField] private Button openBuyButton;
    [SerializeField] private GameObject loadingPanel;

    private readonly List<FurnitureData> catalog = new();
    private readonly List<SavedDesign> savedDesigns = new();
    private readonly List<PlacedFurnitureObject> placedFurniture = new();

    private FurnitureData selectedCatalogItem;
    private PlacedFurnitureObject selectedPlacedFurniture;
    private SavedDesign currentEditingDesign;
    private SavedDesign pendingDesignToLoad;
    private Pose currentDesignOriginPose;
    private bool hasDesignOrigin;
    private bool isDraggingSelectedObject;

    private async void Start()
    {
        WireButtons();
        if (cameraManager != null)
        {
            cameraManager.frameReceived += HandleFrameReceived;
        }

        await InitializeAsync();
    }

    private void Update()
    {
        HandleTouchInput();
        UpdateSelectionUi();
    }

    private void WireButtons()
    {
        backButton.onClick.AddListener(() => SceneLoader.Instance.LoadLandingScene());
        refreshCatalogButton.onClick.AddListener(() => _ = LoadCatalogAsync());
        refreshDesignsButton.onClick.AddListener(() => _ = LoadDesignsAsync());
        saveButton.onClick.AddListener(() => _ = SaveDesignAsync(true));
        saveAsNewButton.onClick.AddListener(() => _ = SaveDesignAsync(false));
        clearButton.onClick.AddListener(ClearCurrentDesign);
        deleteButton.onClick.AddListener(DeleteSelectedPlacedFurniture);
        rotateLeftButton.onClick.AddListener(() => RotateSelectedFurniture(-15f));
        rotateRightButton.onClick.AddListener(() => RotateSelectedFurniture(15f));
        scaleUpButton.onClick.AddListener(() => ScaleSelectedFurniture(1.08f));
        scaleDownButton.onClick.AddListener(() => ScaleSelectedFurniture(0.92f));
        openBuyButton.onClick.AddListener(OpenSelectedSellerLink);
    }

    private async Task InitializeAsync()
    {
        ShowLoading(true);

        if (!await AuthManager.Instance.EnsureInitializedAsync() || !AuthManager.Instance.IsAuthenticated())
        {
            SceneLoader.Instance.LoadLoginScene();
            return;
        }

        await LoadCatalogAsync();
        await LoadDesignsAsync();

        FurnitureData preferred = GetPreferredCatalogItem();
        if (preferred != null)
        {
            SelectCatalogItem(preferred);
        }
        else if (catalog.Count > 0)
        {
            SelectCatalogItem(catalog[0]);
        }
        else
        {
            statusText.text = "No furniture in the catalog yet. Add products from the admin panel.";
        }

        ShowLoading(false);
    }

    private async Task LoadCatalogAsync()
    {
        catalog.Clear();
        catalog.AddRange(await FirestoreManager.Instance.GetFurnitureCatalog());
        RenderCatalog();
    }

    private async Task LoadDesignsAsync()
    {
        savedDesigns.Clear();
        savedDesigns.AddRange(await FirestoreManager.Instance.GetUserDesigns(AuthManager.Instance.GetCurrentUserId()));
        RenderSavedDesigns();
    }

    private void RenderCatalog()
    {
        RuntimeUIFactory.ClearChildren(catalogContentRoot);

        foreach (FurnitureData furniture in catalog)
        {
            Image card = RuntimeUIFactory.CreateCard($"{furniture.name}CatalogCard", catalogContentRoot);
            RuntimeUIFactory.CreateSpriteImage("Thumbnail", card.transform, TemplateAssetCatalog.GetFurnitureThumbnail(furniture), 180f);
            RuntimeUIFactory.CreateText("Title", card.transform, furniture.name, 26, FontStyles.Bold);
            RuntimeUIFactory.CreateText("Meta", card.transform, $"{furniture.category} | {furniture.GetPriceLabel()}", 22, FontStyles.Italic);
            RuntimeUIFactory.CreateText("Description", card.transform, furniture.description, 21);

            RectTransform buttonRow = RuntimeUIFactory.CreateContainer("Actions", card.transform, true, 12);
            RuntimeUIFactory.CreateButton("SelectButton", buttonRow, "Select", () => SelectCatalogItem(furniture));
            RuntimeUIFactory.CreateButton("LinkButton", buttonRow, "Seller", () => Application.OpenURL(furniture.sellerURL), Constants.AccentColor);
        }
    }

    private void RenderSavedDesigns()
    {
        RuntimeUIFactory.ClearChildren(savedDesignsContentRoot);

        foreach (SavedDesign design in savedDesigns)
        {
            Image card = RuntimeUIFactory.CreateCard($"{design.designName}DesignCard", savedDesignsContentRoot);
            RuntimeUIFactory.CreateText("Title", card.transform, design.designName, 26, FontStyles.Bold);
            RuntimeUIFactory.CreateText("Meta", card.transform, $"{design.furnitureItems.Count} item(s)", 22, FontStyles.Italic);
            if (design.furnitureItems.Count > 0)
            {
                FurnitureData previewFurniture = GetFurnitureForSavedItem(design.furnitureItems[0]);
                RuntimeUIFactory.CreateSpriteImage("Thumbnail", card.transform, TemplateAssetCatalog.GetFurnitureThumbnail(previewFurniture), 150f);
            }
            RuntimeUIFactory.CreateText("Hint", card.transform, "Tap Load, then tap a detected plane to place the saved layout.", 20);

            RectTransform buttonRow = RuntimeUIFactory.CreateContainer("Actions", card.transform, true, 12);
            RuntimeUIFactory.CreateButton("LoadButton", buttonRow, "Load", () => BeginDesignLoad(design));
            RuntimeUIFactory.CreateButton("DeleteButton", buttonRow, "Delete", () => _ = DeleteDesignAsync(design.designId), Constants.DangerColor);
        }
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount == 0)
        {
            return;
        }

        Touch touch = Input.GetTouch(0);
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
        {
            return;
        }

        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (TrySelectPlacedFurniture(touch.position))
                {
                    isDraggingSelectedObject = true;
                    return;
                }

                if (pendingDesignToLoad != null)
                {
                    TryPlacePendingDesign(touch.position);
                    return;
                }

                TryPlaceSelectedCatalogItem(touch.position);
                break;

            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                if (isDraggingSelectedObject && selectedPlacedFurniture != null)
                {
                    TryMoveSelectedFurniture(touch.position);
                }
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                isDraggingSelectedObject = false;
                break;
        }
    }

    private bool TrySelectPlacedFurniture(Vector2 screenPosition)
    {
        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return false;
        }

        PlacedFurnitureObject placedObject = hit.collider.GetComponentInParent<PlacedFurnitureObject>();
        if (placedObject == null)
        {
            return false;
        }

        SelectPlacedFurniture(placedObject);
        statusText.text = $"Selected {placedObject.Furniture.name}. Drag to move, or use the buttons to adjust it.";
        return true;
    }

    private void TryPlaceSelectedCatalogItem(Vector2 screenPosition)
    {
        if (selectedCatalogItem == null)
        {
            statusText.text = "Select a furniture item first.";
            return;
        }

        if (!raycastManager.Raycast(screenPosition, arHits, TrackableType.PlaneWithinPolygon))
        {
            statusText.text = "Move the phone until ARCore detects a plane, then tap to place.";
            return;
        }

        Pose hitPose = arHits[0].pose;
        Quaternion placementRotation = Quaternion.Euler(0f, arCamera.transform.eulerAngles.y, 0f);
        if (!hasDesignOrigin)
        {
            currentDesignOriginPose = new Pose(hitPose.position, placementRotation);
            hasDesignOrigin = true;
        }

        PlacedFurnitureObject placedObject = SpawnFurniture(selectedCatalogItem, hitPose.position, placementRotation, Vector3.one);
        SelectPlacedFurniture(placedObject);
        currentEditingDesign = null;

        if (string.IsNullOrWhiteSpace(designNameInput.text))
        {
            designNameInput.text = "My Design";
        }

        statusText.text = $"Placed {selectedCatalogItem.name}.";
    }

    private void TryMoveSelectedFurniture(Vector2 screenPosition)
    {
        if (!raycastManager.Raycast(screenPosition, arHits, TrackableType.PlaneWithinPolygon))
        {
            return;
        }

        Pose hitPose = arHits[0].pose;
        selectedPlacedFurniture.transform.position = hitPose.position;
    }

    private void TryPlacePendingDesign(Vector2 screenPosition)
    {
        if (!raycastManager.Raycast(screenPosition, arHits, TrackableType.PlaneWithinPolygon))
        {
            statusText.text = "Find a plane before loading the design.";
            return;
        }

        Pose placementPose = arHits[0].pose;
        LoadDesignIntoScene(pendingDesignToLoad, placementPose);
        pendingDesignToLoad = null;
    }

    private PlacedFurnitureObject SpawnFurniture(FurnitureData furniture, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        GameObject prefab = FurnitureAssetLibrary.LoadPrefab(furniture.modelName);
        if (prefab == null)
        {
            statusText.text = $"Missing prefab for {furniture.modelName}.";
            return null;
        }

        GameObject instance = Instantiate(prefab, position, rotation);
        instance.transform.localScale = scale;

        PlacedFurnitureObject placedObject = instance.GetComponent<PlacedFurnitureObject>();
        if (placedObject == null)
        {
            placedObject = instance.AddComponent<PlacedFurnitureObject>();
        }

        placedObject.Initialize(furniture);
        placedFurniture.Add(placedObject);
        return placedObject;
    }

    private void SelectCatalogItem(FurnitureData furniture)
    {
        selectedCatalogItem = furniture;
        if (!string.IsNullOrWhiteSpace(furniture?.furnitureId))
        {
            PlayerPrefs.SetString(Constants.SelectedFurniturePlayerPrefsKey, furniture.furnitureId);
        }
        selectedFurnitureText.text = $"Selected Catalog Item: {furniture.name}";
        statusText.text = $"Tap a detected plane to place {furniture.name}.";
    }

    private void SelectPlacedFurniture(PlacedFurnitureObject placedObject)
    {
        if (selectedPlacedFurniture != null)
        {
            selectedPlacedFurniture.SetSelected(false);
        }

        selectedPlacedFurniture = placedObject;

        if (selectedPlacedFurniture != null)
        {
            selectedPlacedFurniture.SetSelected(true);
            selectedFurnitureText.text = $"Selected Placed Item: {selectedPlacedFurniture.Furniture.name}";
        }
    }

    private async Task SaveDesignAsync(bool overwriteExisting)
    {
        if (placedFurniture.Count == 0)
        {
            statusText.text = "Place furniture before saving a design.";
            return;
        }

        if (!hasDesignOrigin)
        {
            currentDesignOriginPose = new Pose(placedFurniture[0].transform.position, Quaternion.identity);
            hasDesignOrigin = true;
        }

        ShowLoading(true);

        string designName = string.IsNullOrWhiteSpace(designNameInput.text)
            ? currentEditingDesign?.designName ?? "My Design"
            : designNameInput.text.Trim();

        SavedDesign design = new()
        {
            designId = overwriteExisting ? currentEditingDesign?.designId : null,
            userId = AuthManager.Instance.GetCurrentUserId(),
            designName = designName,
            furnitureItems = BuildRelativeFurnitureItems()
        };

        bool success = await FirestoreManager.Instance.SaveDesign(design, overwriteExisting);
        if (success)
        {
            currentEditingDesign = design;
            designNameInput.text = designName;
            statusText.text = overwriteExisting && !string.IsNullOrWhiteSpace(design.designId)
                ? "Design saved."
                : "Design saved as a new layout.";
            await LoadDesignsAsync();
        }
        else
        {
            statusText.text = "Failed to save design.";
        }

        ShowLoading(false);
    }

    private List<PlacedFurnitureItem> BuildRelativeFurnitureItems()
    {
        List<PlacedFurnitureItem> items = new();
        Quaternion inverseOriginRotation = Quaternion.Inverse(currentDesignOriginPose.rotation);

        foreach (PlacedFurnitureObject placedObject in placedFurniture)
        {
            Vector3 relativePosition = inverseOriginRotation * (placedObject.transform.position - currentDesignOriginPose.position);
            Quaternion relativeRotation = inverseOriginRotation * placedObject.transform.rotation;

            items.Add(new PlacedFurnitureItem
            {
                furnitureId = placedObject.Furniture.furnitureId,
                modelName = placedObject.Furniture.modelName,
                displayName = placedObject.Furniture.name,
                position = new SerializableVector3(relativePosition),
                rotation = new SerializableVector3(relativeRotation.eulerAngles),
                scale = new SerializableVector3(placedObject.transform.localScale)
            });
        }

        return items;
    }

    private void BeginDesignLoad(SavedDesign design)
    {
        pendingDesignToLoad = design;
        statusText.text = $"Tap a detected plane to load {design.designName}.";
    }

    private void LoadDesignIntoScene(SavedDesign design, Pose placementPose)
    {
        ClearCurrentDesign();
        currentEditingDesign = design;
        currentDesignOriginPose = placementPose;
        hasDesignOrigin = true;
        designNameInput.text = design.designName;

        foreach (PlacedFurnitureItem item in design.furnitureItems)
        {
            FurnitureData furniture = GetFurnitureForSavedItem(item);
            Quaternion worldRotation = placementPose.rotation * Quaternion.Euler(item.rotation.ToVector3());
            Vector3 worldPosition = placementPose.position + placementPose.rotation * item.position.ToVector3();
            SpawnFurniture(furniture, worldPosition, worldRotation, item.scale.ToVector3());
        }

        if (placedFurniture.Count > 0)
        {
            SelectPlacedFurniture(placedFurniture[0]);
        }

        statusText.text = $"Loaded {design.designName}. You can edit it and save over the original.";
    }

    private FurnitureData GetFurnitureForSavedItem(PlacedFurnitureItem item)
    {
        FurnitureData existing = catalog.Find(furniture => furniture.furnitureId == item.furnitureId);
        if (existing != null)
        {
            return existing;
        }

        return new FurnitureData
        {
            furnitureId = item.furnitureId,
            name = string.IsNullOrWhiteSpace(item.displayName) ? item.modelName : item.displayName,
            modelName = item.modelName,
            category = "Saved",
            price = 0,
            sellerURL = "https://example.com",
            description = "Recovered from a saved layout.",
            dimensions = FurnitureDimensions.Default(),
            isActive = true
        };
    }

    private async Task DeleteDesignAsync(string designId)
    {
        ShowLoading(true);
        bool success = await FirestoreManager.Instance.DeleteDesign(designId);
        statusText.text = success ? "Saved design deleted." : "Failed to delete design.";
        await LoadDesignsAsync();
        ShowLoading(false);
    }

    private void ClearCurrentDesign()
    {
        for (int index = placedFurniture.Count - 1; index >= 0; index--)
        {
            Destroy(placedFurniture[index].gameObject);
        }

        placedFurniture.Clear();
        SelectPlacedFurniture(null);
        currentEditingDesign = null;
        pendingDesignToLoad = null;
        hasDesignOrigin = false;
        statusText.text = "Design cleared. Select a catalog item and tap a plane to place furniture.";
    }

    private void DeleteSelectedPlacedFurniture()
    {
        if (selectedPlacedFurniture == null)
        {
            statusText.text = "Select a placed item to delete.";
            return;
        }

        placedFurniture.Remove(selectedPlacedFurniture);
        Destroy(selectedPlacedFurniture.gameObject);
        selectedPlacedFurniture = null;
        selectedFurnitureText.text = "No placed item selected";
        statusText.text = "Placed item removed.";
    }

    private void RotateSelectedFurniture(float degrees)
    {
        if (selectedPlacedFurniture == null)
        {
            return;
        }

        selectedPlacedFurniture.transform.Rotate(Vector3.up, degrees, Space.World);
    }

    private void ScaleSelectedFurniture(float multiplier)
    {
        if (selectedPlacedFurniture == null)
        {
            return;
        }

        Vector3 nextScale = selectedPlacedFurniture.transform.localScale * multiplier;
        float clampedX = Mathf.Clamp(nextScale.x, 0.4f, 2.5f);
        selectedPlacedFurniture.transform.localScale = new Vector3(clampedX, clampedX, clampedX);
    }

    private void OpenSelectedSellerLink()
    {
        if (selectedPlacedFurniture == null)
        {
            statusText.text = "Select a placed item to open its seller link.";
            return;
        }

        Application.OpenURL(selectedPlacedFurniture.Furniture.sellerURL);
    }

    private void UpdateSelectionUi()
    {
        bool hasSelection = selectedPlacedFurniture != null;
        deleteButton.interactable = hasSelection;
        rotateLeftButton.interactable = hasSelection;
        rotateRightButton.interactable = hasSelection;
        scaleUpButton.interactable = hasSelection;
        scaleDownButton.interactable = hasSelection;
        openBuyButton.interactable = hasSelection;
    }

    private void HandleFrameReceived(ARCameraFrameEventArgs args)
    {
        if (sceneLight == null)
        {
            return;
        }

        if (args.lightEstimation.averageBrightness.HasValue)
        {
            sceneLight.intensity = Mathf.Clamp(args.lightEstimation.averageBrightness.Value, 0.5f, 1.8f);
        }

        if (args.lightEstimation.colorCorrection.HasValue)
        {
            sceneLight.color = args.lightEstimation.colorCorrection.Value;
        }
    }

    private void ShowLoading(bool show)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(show);
        }
    }

    private FurnitureData GetPreferredCatalogItem()
    {
        string selectedId = PlayerPrefs.GetString(Constants.SelectedFurniturePlayerPrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(selectedId))
        {
            return null;
        }

        return catalog.Find(item => item.furnitureId == selectedId);
    }

    private void OnDestroy()
    {
        if (cameraManager != null)
        {
            cameraManager.frameReceived -= HandleFrameReceived;
        }
    }
}
