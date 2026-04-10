using UnityEngine;

/// <summary>
/// Central place for project-wide constants used by runtime and editor tooling.
/// </summary>
public static class Constants
{
    public const string AppRootName = "__ARdeaApp";

    public const string LoginSceneName = "LoginScene";
    public const string LandingSceneName = "LandingScene";
    public const string ARSceneName = "ARScene";
    public const string AdminSceneName = "AdminScene";

    public const string FurnitureResourcesFolder = "FurniturePrefabs";
    public const string DefaultAdminEmail = "admin@ardea.com";
    public const string SelectedFurniturePlayerPrefsKey = "ARdea_SelectedFurnitureId";

    public static readonly string[] FurnitureCategories =
    {
        "Sofa",
        "Chair",
        "Table",
        "Lighting",
        "Storage",
        "Decor"
    };

    public static readonly Color PrimaryColor = new(0.13f, 0.43f, 0.37f, 1f);
    public static readonly Color AccentColor = new(0.95f, 0.68f, 0.26f, 1f);
    public static readonly Color BackgroundColor = new(0.95f, 0.93f, 0.89f, 1f);
    public static readonly Color PanelColor = new(1f, 1f, 1f, 0.94f);
    public static readonly Color DangerColor = new(0.74f, 0.23f, 0.18f, 1f);
}
