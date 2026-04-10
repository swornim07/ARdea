using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Defines the local prefab options that admins can assign to catalog items.
/// </summary>
public static class FurnitureAssetLibrary
{
    private static readonly IReadOnlyList<FurnitureAssetOption> options = new List<FurnitureAssetOption>
    {
        new("ModernSofa", "Modern Sofa", "Sofa", new Vector3(2.2f, 0.9f, 0.95f)),
        new("ArmChair", "Arm Chair", "Chair", new Vector3(0.95f, 1.05f, 0.9f)),
        new("CoffeeTable", "Coffee Table", "Table", new Vector3(1.2f, 0.45f, 0.7f)),
        new("FloorLamp", "Floor Lamp", "Lighting", new Vector3(0.4f, 1.75f, 0.4f)),
        new("Bookshelf", "Bookshelf", "Storage", new Vector3(1.1f, 1.9f, 0.38f))
    };

    public static IReadOnlyList<FurnitureAssetOption> GetOptions()
    {
        return options;
    }

    public static string[] GetModelNames()
    {
        return options.Select(option => option.ModelName).ToArray();
    }

    public static FurnitureAssetOption GetOption(string modelName)
    {
        return options.FirstOrDefault(option => option.ModelName == modelName) ?? options[0];
    }

    public static bool IsValidModelName(string modelName)
    {
        return options.Any(option => option.ModelName == modelName);
    }

    public static GameObject LoadPrefab(string modelName)
    {
        return Resources.Load<GameObject>($"{Constants.FurnitureResourcesFolder}/{modelName}");
    }
}

public class FurnitureAssetOption
{
    public string ModelName { get; }
    public string DisplayName { get; }
    public string SuggestedCategory { get; }
    public Vector3 SuggestedSize { get; }

    public FurnitureAssetOption(string modelName, string displayName, string suggestedCategory, Vector3 suggestedSize)
    {
        ModelName = modelName;
        DisplayName = displayName;
        SuggestedCategory = suggestedCategory;
        SuggestedSize = suggestedSize;
    }
}
