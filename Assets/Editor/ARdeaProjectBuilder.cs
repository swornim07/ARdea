#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Generates the placeholder prefabs and scene scaffolding for the ARdea MVP.
/// </summary>
public static class ARdeaProjectBuilder
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string ResourcesFolder = "Assets/Resources/FurniturePrefabs";
    private const string MaterialsFolder = "Assets/Materials/Furniture";
    private const string LoginScenePath = "Assets/Scenes/LoginScene.unity";
    private const string LoginSceneBackupPath = "Assets/Scenes/LoginScene_LegacyBackup.unity";
    private const string LandingScenePath = "Assets/Scenes/LandingScene.unity";
    private const string AdminScenePath = "Assets/Scenes/AdminScene.unity";
    private const string ARScenePath = "Assets/Scenes/ARScene.unity";

    [InitializeOnLoadMethod]
    private static void AutoGenerateIfNeeded()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("ARdea.ScaffoldingChecked", false))
            {
                return;
            }

            SessionState.SetBool("ARdea.ScaffoldingChecked", true);

            bool hasGeneratedScenes = AssetDatabase.LoadAssetAtPath<SceneAsset>(LandingScenePath) != null &&
                                      AssetDatabase.LoadAssetAtPath<SceneAsset>(AdminScenePath) != null &&
                                      AssetDatabase.LoadAssetAtPath<SceneAsset>(ARScenePath) != null;
            bool hasGeneratedPrefabs = AssetDatabase.LoadAssetAtPath<GameObject>($"{ResourcesFolder}/ModernSofa.prefab") != null;

            if (!hasGeneratedScenes || !hasGeneratedPrefabs)
            {
                BuildAll();
            }
        };
    }

    [MenuItem("ARdea/Generate MVP Scaffolding")]
    public static void BuildAll()
    {
        EnsureFolders();
        BackupExistingLoginScene();
        CreatePlaceholderFurniturePrefabs();
        CreateLoginScene();
        CreateLandingScene();
        CreateAdminScene();
        CreateARScene();
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("ARdea scaffolding generated.");
    }

    public static void BuildAllFromBatchmode()
    {
        BuildAll();
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Editor"))
        {
            AssetDatabase.CreateFolder("Assets", "Editor");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        if (!AssetDatabase.IsValidFolder(ResourcesFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "FurniturePrefabs");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
        {
            AssetDatabase.CreateFolder("Assets/Materials", "Furniture");
        }

        if (!AssetDatabase.IsValidFolder(ScenesFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }
    }

    private static void BackupExistingLoginScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LoginScenePath) != null &&
            AssetDatabase.LoadAssetAtPath<SceneAsset>(LoginSceneBackupPath) == null)
        {
            AssetDatabase.CopyAsset(LoginScenePath, LoginSceneBackupPath);
        }
    }

    private static void CreatePlaceholderFurniturePrefabs()
    {
        foreach (FurnitureAssetOption option in FurnitureAssetLibrary.GetOptions())
        {
            GameObject root = option.ModelName switch
            {
                "ModernSofa" => BuildSofa(option.ModelName),
                "ArmChair" => BuildArmChair(option.ModelName),
                "CoffeeTable" => BuildCoffeeTable(option.ModelName),
                "FloorLamp" => BuildFloorLamp(option.ModelName),
                "Bookshelf" => BuildBookshelf(option.ModelName),
                _ => BuildCoffeeTable(option.ModelName)
            };

            string prefabPath = $"{ResourcesFolder}/{option.ModelName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject BuildSofa(string name)
    {
        GameObject root = CreateFurnitureRoot(name);
        Material fabric = GetOrCreateMaterial("SofaFabric", new Color(0.32f, 0.55f, 0.50f));
        Material wood = GetOrCreateMaterial("Walnut", new Color(0.39f, 0.25f, 0.17f));
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Seat", new Vector3(0f, 0.32f, 0f), new Vector3(2.1f, 0.42f, 0.9f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Back", new Vector3(0f, 0.78f, -0.32f), new Vector3(2.1f, 0.82f, 0.22f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "LeftArm", new Vector3(-1.02f, 0.58f, 0f), new Vector3(0.16f, 0.72f, 0.9f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "RightArm", new Vector3(1.02f, 0.58f, 0f), new Vector3(0.16f, 0.72f, 0.9f), fabric);
        CreateLegSet(root.transform, wood, 0.95f, 0.35f, 0.18f);
        return root;
    }

    private static GameObject BuildArmChair(string name)
    {
        GameObject root = CreateFurnitureRoot(name);
        Material fabric = GetOrCreateMaterial("ChairFabric", new Color(0.82f, 0.69f, 0.47f));
        Material wood = GetOrCreateMaterial("Oak", new Color(0.55f, 0.38f, 0.23f));
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Seat", new Vector3(0f, 0.3f, 0f), new Vector3(0.92f, 0.38f, 0.82f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Back", new Vector3(0f, 0.82f, -0.24f), new Vector3(0.92f, 0.86f, 0.16f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "LeftArm", new Vector3(-0.42f, 0.54f, 0f), new Vector3(0.12f, 0.52f, 0.8f), fabric);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "RightArm", new Vector3(0.42f, 0.54f, 0f), new Vector3(0.12f, 0.52f, 0.8f), fabric);
        CreateLegSet(root.transform, wood, 0.34f, 0.26f, 0.1f);
        return root;
    }

    private static GameObject BuildCoffeeTable(string name)
    {
        GameObject root = CreateFurnitureRoot(name);
        Material top = GetOrCreateMaterial("StoneTop", new Color(0.83f, 0.82f, 0.79f));
        Material leg = GetOrCreateMaterial("TableLeg", new Color(0.16f, 0.16f, 0.18f));
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Top", new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.1f, 0.7f), top);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Shelf", new Vector3(0f, 0.2f, 0f), new Vector3(1f, 0.07f, 0.55f), top);
        CreateLegSet(root.transform, leg, 0.48f, 0.28f, 0.08f);
        return root;
    }

    private static GameObject BuildFloorLamp(string name)
    {
        GameObject root = CreateFurnitureRoot(name);
        Material metal = GetOrCreateMaterial("LampMetal", new Color(0.23f, 0.25f, 0.27f));
        Material shade = GetOrCreateMaterial("LampShade", new Color(0.94f, 0.90f, 0.78f));
        CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.35f, 0.03f, 0.35f), metal);
        CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Pole", new Vector3(0f, 0.88f, 0f), new Vector3(0.05f, 0.82f, 0.05f), metal);
        CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Shade", new Vector3(0f, 1.55f, 0f), new Vector3(0.26f, 0.22f, 0.26f), shade);
        return root;
    }

    private static GameObject BuildBookshelf(string name)
    {
        GameObject root = CreateFurnitureRoot(name);
        Material wood = GetOrCreateMaterial("BookshelfWood", new Color(0.47f, 0.31f, 0.21f));
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Back", new Vector3(0f, 0.95f, -0.17f), new Vector3(1.05f, 1.82f, 0.04f), wood);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "LeftFrame", new Vector3(-0.5f, 0.95f, 0f), new Vector3(0.06f, 1.9f, 0.34f), wood);
        CreatePrimitivePart(root.transform, PrimitiveType.Cube, "RightFrame", new Vector3(0.5f, 0.95f, 0f), new Vector3(0.06f, 1.9f, 0.34f), wood);
        for (int shelf = 0; shelf < 4; shelf++)
        {
            CreatePrimitivePart(root.transform, PrimitiveType.Cube, $"Shelf{shelf}", new Vector3(0f, 0.35f + 0.42f * shelf, 0f), new Vector3(0.98f, 0.05f, 0.34f), wood);
        }
        return root;
    }

    private static GameObject CreateFurnitureRoot(string name)
    {
        GameObject root = new(name);
        root.AddComponent<PlacedFurnitureObject>();
        return root;
    }

    private static void CreateLegSet(Transform parent, Material material, float xOffset, float zOffset, float height)
    {
        CreatePrimitivePart(parent, PrimitiveType.Cube, "LegFL", new Vector3(-xOffset, height * 0.5f, zOffset), new Vector3(0.08f, height, 0.08f), material);
        CreatePrimitivePart(parent, PrimitiveType.Cube, "LegFR", new Vector3(xOffset, height * 0.5f, zOffset), new Vector3(0.08f, height, 0.08f), material);
        CreatePrimitivePart(parent, PrimitiveType.Cube, "LegBL", new Vector3(-xOffset, height * 0.5f, -zOffset), new Vector3(0.08f, height, 0.08f), material);
        CreatePrimitivePart(parent, PrimitiveType.Cube, "LegBR", new Vector3(xOffset, height * 0.5f, -zOffset), new Vector3(0.08f, height, 0.08f), material);
    }

    private static void CreatePrimitivePart(Transform parent, PrimitiveType primitiveType, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material GetOrCreateMaterial(string materialName, Color color)
    {
        string materialPath = $"{MaterialsFolder}/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            material.color = color;
        }

        AssetDatabase.CreateAsset(material, materialPath);
        return material;
    }

    private static void CreateLoginScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Canvas canvas = CreateCanvas("LoginCanvas");
        CreateBackground(canvas.transform, new Color(0.90f, 0.89f, 0.84f));

        GameObject card = CreatePanel("LoginCard", canvas.transform, Constants.PanelColor, new Vector2(0.5f, 0.5f), new Vector2(760f, 900f));
        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(36, 36, 36, 36);
        cardLayout.spacing = 18;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlHeight = true;
        cardLayout.childControlWidth = true;
        cardLayout.childForceExpandHeight = false;
        cardLayout.childForceExpandWidth = true;
        card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreateStaticLabel("Title", card.transform, "ARdea", 54, FontStyles.Bold, TextAlignmentOptions.Center);
        CreateStaticLabel("Subtitle", card.transform, "Visualize, arrange, and save furniture ideas in your own room.", 24, FontStyles.Normal, TextAlignmentOptions.Center);
        TextMeshProUGUI helperText = CreateStaticLabel("HelperText", card.transform, $"Admin login uses {Constants.DefaultAdminEmail}", 20, FontStyles.Italic, TextAlignmentOptions.Center);

        TMP_InputField displayNameInput = CreateInputField("DisplayNameInput", card.transform, "Display Name");
        TMP_InputField emailInput = CreateInputField("EmailInput", card.transform, "Email");
        TMP_InputField passwordInput = CreateInputField("PasswordInput", card.transform, "Password", true);

        GameObject buttonsRow = new("ButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        buttonsRow.transform.SetParent(card.transform, false);
        HorizontalLayoutGroup buttonLayout = buttonsRow.GetComponent<HorizontalLayoutGroup>();
        buttonLayout.spacing = 16;
        buttonLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonLayout.childControlHeight = true;
        buttonLayout.childControlWidth = true;
        buttonLayout.childForceExpandWidth = true;
        buttonsRow.AddComponent<LayoutElement>().minHeight = 72f;

        Button loginButton = CreateButton("LoginButton", buttonsRow.transform, "Login");
        Button registerButton = CreateButton("RegisterButton", buttonsRow.transform, "Register");
        registerButton.GetComponent<Image>().color = Constants.AccentColor;

        TextMeshProUGUI errorText = CreateStaticLabel("ErrorText", card.transform, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Center, Constants.DangerColor);
        GameObject loadingPanel = CreateLoadingPanel(canvas.transform);

        LoginController controller = card.AddComponent<LoginController>();
        AssignObjectReferences(controller, new Dictionary<string, Object>
        {
            { "displayNameInput", displayNameInput },
            { "emailInput", emailInput },
            { "passwordInput", passwordInput },
            { "loginButton", loginButton },
            { "registerButton", registerButton },
            { "helperText", helperText },
            { "errorText", errorText },
            { "loadingPanel", loadingPanel }
        });

        EditorSceneManager.SaveScene(scene, LoginScenePath);
    }

    private static void CreateLandingScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Canvas canvas = CreateCanvas("LandingCanvas");
        CreateBackground(canvas.transform, Constants.BackgroundColor);

        GameObject header = CreateAnchoredPanel("Header", canvas.transform, Constants.PanelColor, new Vector2(0.03f, 0.83f), new Vector2(0.97f, 0.97f));
        VerticalLayoutGroup headerLayout = header.AddComponent<VerticalLayoutGroup>();
        headerLayout.padding = new RectOffset(24, 24, 20, 20);
        headerLayout.spacing = 12;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandHeight = false;

        TextMeshProUGUI welcomeText = CreateStaticLabel("WelcomeText", header.transform, "Welcome", 40, FontStyles.Bold);
        TextMeshProUGUI statusText = CreateStaticLabel("StatusText", header.transform, "Loading catalog...", 22, FontStyles.Normal);

        GameObject buttonsRow = new("TopButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        buttonsRow.transform.SetParent(header.transform, false);
        HorizontalLayoutGroup buttonLayout = buttonsRow.GetComponent<HorizontalLayoutGroup>();
        buttonLayout.spacing = 12;
        buttonLayout.childForceExpandWidth = true;
        buttonLayout.childControlWidth = true;
        buttonLayout.childControlHeight = true;
        buttonsRow.AddComponent<LayoutElement>().minHeight = 60f;

        Button openARButton = CreateButton("OpenArButton", buttonsRow.transform, "Open AR");
        Button openAdminButton = CreateButton("OpenAdminButton", buttonsRow.transform, "Admin");
        Button refreshButton = CreateButton("RefreshButton", buttonsRow.transform, "Refresh");
        Button seedButton = CreateButton("SeedButton", buttonsRow.transform, "Seed Catalog");
        Button logoutButton = CreateButton("LogoutButton", buttonsRow.transform, "Logout");
        logoutButton.GetComponent<Image>().color = Constants.DangerColor;

        ScrollRect scrollRect = CreateScrollView("CatalogScroll", canvas.transform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.80f));
        PrepareScrollableContent(scrollRect.content);
        GameObject loadingPanel = CreateLoadingPanel(canvas.transform);

        LandingController controller = canvas.gameObject.AddComponent<LandingController>();
        AssignObjectReferences(controller, new Dictionary<string, Object>
        {
            { "welcomeText", welcomeText },
            { "statusText", statusText },
            { "catalogContentRoot", scrollRect.content },
            { "openARButton", openARButton },
            { "openAdminButton", openAdminButton },
            { "refreshButton", refreshButton },
            { "seedCatalogButton", seedButton },
            { "logoutButton", logoutButton },
            { "loadingPanel", loadingPanel }
        });

        EditorSceneManager.SaveScene(scene, LandingScenePath);
    }

    private static void CreateAdminScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Canvas canvas = CreateCanvas("AdminCanvas");
        CreateBackground(canvas.transform, Constants.BackgroundColor);

        GameObject header = CreateAnchoredPanel("Header", canvas.transform, Constants.PanelColor, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f));
        TextMeshProUGUI title = CreateStaticLabel("Title", header.transform, "Admin Catalog", 38, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(title.rectTransform, new Vector2(20f, 12f), new Vector2(-20f, -12f));

        Button backButton = CreateButton("BackButton", canvas.transform, "Back");
        PlaceAnchored(backButton.GetComponent<RectTransform>(), new Vector2(0.04f, 0.92f), new Vector2(180f, 64f), new Vector2(0f, 0f));

        GameObject leftPanel = CreateAnchoredPanel("FormPanel", canvas.transform, Constants.PanelColor, new Vector2(0.03f, 0.05f), new Vector2(0.44f, 0.88f));
        VerticalLayoutGroup leftLayout = leftPanel.AddComponent<VerticalLayoutGroup>();
        leftLayout.padding = new RectOffset(24, 24, 24, 24);
        leftLayout.spacing = 12;
        leftLayout.childControlHeight = true;
        leftLayout.childControlWidth = true;
        leftLayout.childForceExpandHeight = false;

        TextMeshProUGUI statusText = CreateStaticLabel("StatusText", leftPanel.transform, "Fill the form and save a catalog item.", 22, FontStyles.Normal);
        TMP_InputField nameInput = CreateInputField("NameInput", leftPanel.transform, "Furniture Name");
        TMP_InputField descriptionInput = CreateInputField("DescriptionInput", leftPanel.transform, "Description", false, true, 130f);
        TMP_InputField priceInput = CreateInputField("PriceInput", leftPanel.transform, "Price");
        priceInput.text = "199.99";
        TMP_InputField sellerUrlInput = CreateInputField("SellerUrlInput", leftPanel.transform, "Seller URL");
        sellerUrlInput.text = "https://example.com";
        TMP_Dropdown categoryDropdown = CreateDropdown("CategoryDropdown", leftPanel.transform);
        TMP_Dropdown modelDropdown = CreateDropdown("ModelDropdown", leftPanel.transform);

        GameObject dimensionsRow = new("DimensionsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        dimensionsRow.transform.SetParent(leftPanel.transform, false);
        HorizontalLayoutGroup dimensionsLayout = dimensionsRow.GetComponent<HorizontalLayoutGroup>();
        dimensionsLayout.spacing = 10;
        dimensionsLayout.childForceExpandWidth = true;
        TMP_InputField widthInput = CreateInputField("WidthInput", dimensionsRow.transform, "Width");
        TMP_InputField heightInput = CreateInputField("HeightInput", dimensionsRow.transform, "Height");
        TMP_InputField depthInput = CreateInputField("DepthInput", dimensionsRow.transform, "Depth");

        GameObject adminButtons = new("AdminButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        adminButtons.transform.SetParent(leftPanel.transform, false);
        HorizontalLayoutGroup adminButtonLayout = adminButtons.GetComponent<HorizontalLayoutGroup>();
        adminButtonLayout.spacing = 12;
        adminButtonLayout.childForceExpandWidth = true;
        Button saveButton = CreateButton("SaveButton", adminButtons.transform, "Save");
        Button clearButton = CreateButton("ClearButton", adminButtons.transform, "Clear");
        Button deleteButton = CreateButton("DeleteButton", adminButtons.transform, "Archive");
        deleteButton.GetComponent<Image>().color = Constants.DangerColor;
        Button refreshButton = CreateButton("RefreshButton", adminButtons.transform, "Refresh");
        Button seedButton = CreateButton("SeedButton", adminButtons.transform, "Seed");

        ScrollRect scrollRect = CreateScrollView("CatalogList", canvas.transform, new Vector2(0.48f, 0.05f), new Vector2(0.97f, 0.88f));
        PrepareScrollableContent(scrollRect.content);
        GameObject loadingPanel = CreateLoadingPanel(canvas.transform);

        AdminController controller = canvas.gameObject.AddComponent<AdminController>();
        AssignObjectReferences(controller, new Dictionary<string, Object>
        {
            { "nameInput", nameInput },
            { "descriptionInput", descriptionInput },
            { "priceInput", priceInput },
            { "sellerUrlInput", sellerUrlInput },
            { "widthInput", widthInput },
            { "heightInput", heightInput },
            { "depthInput", depthInput },
            { "categoryDropdown", categoryDropdown },
            { "modelDropdown", modelDropdown },
            { "statusText", statusText },
            { "catalogListRoot", scrollRect.content },
            { "saveButton", saveButton },
            { "clearButton", clearButton },
            { "deleteButton", deleteButton },
            { "refreshButton", refreshButton },
            { "seedButton", seedButton },
            { "backButton", backButton },
            { "loadingPanel", loadingPanel }
        });

        EditorSceneManager.SaveScene(scene, AdminScenePath);
    }

    private static void CreateARScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject arSession = new("AR Session", typeof(ARSession));
        SceneManager.MoveGameObjectToScene(arSession, scene);

        GameObject arInputManager = new("AR Input Manager", typeof(ARInputManager));
        SceneManager.MoveGameObjectToScene(arInputManager, scene);

        GameObject xrOriginObject = new("XR Origin", typeof(XROrigin), typeof(ARRaycastManager), typeof(ARPlaneManager));
        SceneManager.MoveGameObjectToScene(xrOriginObject, scene);
        XROrigin xrOrigin = xrOriginObject.GetComponent<XROrigin>();
        ARRaycastManager raycastManager = xrOriginObject.GetComponent<ARRaycastManager>();
        ARPlaneManager planeManager = xrOriginObject.GetComponent<ARPlaneManager>();
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;

        GameObject cameraOffset = new("Camera Offset");
        cameraOffset.transform.SetParent(xrOriginObject.transform, false);

        GameObject cameraObject = new("Main Camera", typeof(Camera), typeof(AudioListener), typeof(ARCameraManager), typeof(ARCameraBackground), typeof(TrackedPoseDriver));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(cameraOffset.transform, false);

        Camera arCamera = cameraObject.GetComponent<Camera>();
        arCamera.nearClipPlane = 0.1f;
        arCamera.farClipPlane = 20f;
        arCamera.clearFlags = CameraClearFlags.Color;
        arCamera.backgroundColor = Color.black;

        ARCameraManager cameraManager = cameraObject.GetComponent<ARCameraManager>();
        cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;

        TrackedPoseDriver trackedPoseDriver = cameraObject.GetComponent<TrackedPoseDriver>();
        InputAction positionAction = new("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
        positionAction.AddBinding("<HandheldARInputDevice>/devicePosition");
        InputAction rotationAction = new("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
        rotationAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
        trackedPoseDriver.positionInput = new InputActionProperty(positionAction);
        trackedPoseDriver.rotationInput = new InputActionProperty(rotationAction);

        xrOrigin.CameraFloorOffsetObject = cameraOffset;
        xrOrigin.Camera = arCamera;

        GameObject lightObject = new("Directional Light", typeof(Light));
        SceneManager.MoveGameObjectToScene(lightObject, scene);
        Light sceneLight = lightObject.GetComponent<Light>();
        sceneLight.type = LightType.Directional;
        sceneLight.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Canvas canvas = CreateCanvas("ARCanvas");
        CreateBackground(canvas.transform, new Color(0f, 0f, 0f, 0f), false);

        GameObject topPanel = CreateAnchoredPanel("TopPanel", canvas.transform, new Color(1f, 1f, 1f, 0.88f), new Vector2(0.03f, 0.80f), new Vector2(0.97f, 0.97f));
        VerticalLayoutGroup topLayout = topPanel.AddComponent<VerticalLayoutGroup>();
        topLayout.padding = new RectOffset(18, 18, 18, 18);
        topLayout.spacing = 10;
        topLayout.childControlHeight = true;
        topLayout.childControlWidth = true;
        topLayout.childForceExpandHeight = false;

        TextMeshProUGUI selectedText = CreateStaticLabel("SelectedText", topPanel.transform, "No item selected", 24, FontStyles.Bold);
        TextMeshProUGUI statusText = CreateStaticLabel("StatusText", topPanel.transform, "Scan the room, then tap a plane to place furniture.", 20, FontStyles.Normal);
        TMP_InputField designNameInput = CreateInputField("DesignNameInput", topPanel.transform, "Design Name");
        designNameInput.text = "My Design";

        GameObject topButtons = new("TopButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        topButtons.transform.SetParent(topPanel.transform, false);
        HorizontalLayoutGroup topButtonLayout = topButtons.GetComponent<HorizontalLayoutGroup>();
        topButtonLayout.spacing = 10;
        topButtonLayout.childForceExpandWidth = true;
        Button backButton = CreateButton("BackButton", topButtons.transform, "Back");
        Button saveButton = CreateButton("SaveButton", topButtons.transform, "Save");
        Button saveAsNewButton = CreateButton("SaveAsNewButton", topButtons.transform, "Save As New");
        Button refreshCatalogButton = CreateButton("RefreshCatalogButton", topButtons.transform, "Refresh Catalog");
        Button refreshDesignsButton = CreateButton("RefreshDesignsButton", topButtons.transform, "Refresh Designs");

        ScrollRect catalogScroll = CreateScrollView("CatalogScroll", canvas.transform, new Vector2(0.03f, 0.05f), new Vector2(0.46f, 0.76f));
        PrepareScrollableContent(catalogScroll.content);
        ScrollRect savedDesignsScroll = CreateScrollView("SavedDesignsScroll", canvas.transform, new Vector2(0.54f, 0.05f), new Vector2(0.97f, 0.76f));
        PrepareScrollableContent(savedDesignsScroll.content);

        GameObject bottomBar = CreateAnchoredPanel("BottomBar", canvas.transform, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.03f, 0.0f), new Vector2(0.97f, 0.045f));
        HorizontalLayoutGroup bottomLayout = bottomBar.AddComponent<HorizontalLayoutGroup>();
        bottomLayout.padding = new RectOffset(10, 10, 8, 8);
        bottomLayout.spacing = 10;
        bottomLayout.childControlHeight = true;
        bottomLayout.childControlWidth = true;
        bottomLayout.childForceExpandWidth = true;

        Button clearButton = CreateButton("ClearButton", bottomBar.transform, "Clear");
        Button deleteButton = CreateButton("DeleteButton", bottomBar.transform, "Delete");
        Button rotateLeftButton = CreateButton("RotateLeftButton", bottomBar.transform, "Rotate -");
        Button rotateRightButton = CreateButton("RotateRightButton", bottomBar.transform, "Rotate +");
        Button scaleUpButton = CreateButton("ScaleUpButton", bottomBar.transform, "Scale +");
        Button scaleDownButton = CreateButton("ScaleDownButton", bottomBar.transform, "Scale -");
        Button openBuyButton = CreateButton("OpenBuyButton", bottomBar.transform, "Open Seller");
        openBuyButton.GetComponent<Image>().color = Constants.AccentColor;

        GameObject loadingPanel = CreateLoadingPanel(canvas.transform);

        ARPlacementController controller = canvas.gameObject.AddComponent<ARPlacementController>();
        AssignObjectReferences(controller, new Dictionary<string, Object>
        {
            { "arCamera", arCamera },
            { "raycastManager", raycastManager },
            { "planeManager", planeManager },
            { "cameraManager", cameraManager },
            { "sceneLight", sceneLight },
            { "statusText", statusText },
            { "selectedFurnitureText", selectedText },
            { "designNameInput", designNameInput },
            { "catalogContentRoot", catalogScroll.content },
            { "savedDesignsContentRoot", savedDesignsScroll.content },
            { "backButton", backButton },
            { "refreshCatalogButton", refreshCatalogButton },
            { "refreshDesignsButton", refreshDesignsButton },
            { "saveButton", saveButton },
            { "saveAsNewButton", saveAsNewButton },
            { "clearButton", clearButton },
            { "deleteButton", deleteButton },
            { "rotateLeftButton", rotateLeftButton },
            { "rotateRightButton", rotateRightButton },
            { "scaleUpButton", scaleUpButton },
            { "scaleDownButton", scaleDownButton },
            { "openBuyButton", openBuyButton },
            { "loadingPanel", loadingPanel }
        });

        EditorSceneManager.SaveScene(scene, ARScenePath);
    }

    private static void UpdateBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(LoginScenePath, true),
            new EditorBuildSettingsScene(LandingScenePath, true),
            new EditorBuildSettingsScene(AdminScenePath, true),
            new EditorBuildSettingsScene(ARScenePath, true)
        };
    }

    private static Canvas CreateCanvas(string name)
    {
        EnsureEventSystem();
        GameObject canvasObject = new(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static void CreateBackground(Transform parent, Color color, bool opaque = true)
    {
        GameObject background = new("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(parent, false);
        Image image = background.GetComponent<Image>();
        image.color = opaque ? color : new Color(color.r, color.g, color.b, 0f);
        image.raycastTarget = false;
        Stretch(background.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchor, Vector2 size)
    {
        GameObject panel = new(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        return panel;
    }

    private static GameObject CreateAnchoredPanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject panel = new(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return panel;
    }

    private static TextMeshProUGUI CreateStaticLabel(string name, Transform parent, string text, float fontSize, FontStyles style, TextAlignmentOptions alignment = TextAlignmentOptions.Left, Color? color = null)
    {
        GameObject labelObject = new(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        labelObject.transform.SetParent(parent, false);
        TextMeshProUGUI textComponent = labelObject.GetComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.fontStyle = style;
        textComponent.alignment = alignment;
        textComponent.color = color ?? new Color(0.14f, 0.16f, 0.16f, 1f);
        textComponent.raycastTarget = false;
        return textComponent;
    }

    private static Button CreateButton(string name, Transform parent, string label)
    {
        GameObject buttonObject = TMP_DefaultControls.CreateButton(GetTMPResources());
        buttonObject.name = name;
        buttonObject.transform.SetParent(parent, false);
        buttonObject.AddComponent<LayoutElement>().minHeight = 56f;
        TextMeshProUGUI text = buttonObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = 24;
            text.alignment = TextAlignmentOptions.Center;
        }
        return buttonObject.GetComponent<Button>();
    }

    private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, bool password = false, bool multiLine = false, float preferredHeight = 72f)
    {
        GameObject inputObject = TMP_DefaultControls.CreateInputField(GetTMPResources());
        inputObject.name = name;
        inputObject.transform.SetParent(parent, false);
        inputObject.AddComponent<LayoutElement>().minHeight = preferredHeight;
        TMP_InputField inputField = inputObject.GetComponent<TMP_InputField>();
        inputField.textComponent.fontSize = 24;
        inputField.placeholder.GetComponent<TMP_Text>().text = placeholder;
        inputField.placeholder.GetComponent<TMP_Text>().fontSize = 22;
        if (password)
        {
            inputField.contentType = TMP_InputField.ContentType.Password;
        }
        if (multiLine)
        {
            inputField.lineType = TMP_InputField.LineType.MultiLineNewline;
        }
        return inputField;
    }

    private static TMP_Dropdown CreateDropdown(string name, Transform parent)
    {
        GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(GetTMPResources());
        dropdownObject.name = name;
        dropdownObject.transform.SetParent(parent, false);
        dropdownObject.AddComponent<LayoutElement>().minHeight = 72f;
        TMP_Dropdown dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
        dropdown.captionText.fontSize = 24;
        return dropdown;
    }

    private static ScrollRect CreateScrollView(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject scrollObject = DefaultControls.CreateScrollView(GetUIResources());
        scrollObject.name = name;
        scrollObject.transform.SetParent(parent, false);
        RectTransform rect = scrollObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        scrollObject.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.9f);
        return scrollObject.GetComponent<ScrollRect>();
    }

    private static void PrepareScrollableContent(RectTransform content)
    {
        VerticalLayoutGroup layout = content.gameObject.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 18, 18);
        layout.spacing = 14;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = content.gameObject.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static GameObject CreateLoadingPanel(Transform parent)
    {
        GameObject panel = CreateAnchoredPanel("LoadingPanel", parent, new Color(0f, 0f, 0f, 0.45f), Vector2.zero, Vector2.one);
        TextMeshProUGUI loadingText = CreateStaticLabel("LoadingText", panel.transform, "Loading...", 34, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        Stretch(loadingText.rectTransform, new Vector2(40f, 40f), new Vector2(-40f, -40f));
        panel.SetActive(false);
        return panel;
    }

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void PlaceAnchored(RectTransform rect, Vector2 anchorMin, Vector2 size, Vector2 anchoredPosition)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMin;
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
    }

    private static void AssignObjectReferences(Object target, Dictionary<string, Object> references)
    {
        SerializedObject serializedObject = new(target);
        foreach ((string fieldName, Object reference) in references)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.objectReferenceValue = reference;
            }
        }
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static DefaultControls.Resources GetUIResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };
    }

    private static TMP_DefaultControls.Resources GetTMPResources()
    {
        return new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };
    }
}
#endif
