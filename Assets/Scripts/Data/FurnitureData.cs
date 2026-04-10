using System;
using Firebase.Firestore;

/// <summary>
/// Furniture metadata structure matching Firestore schema
/// Implements: Data Flow Diagram furniture data structure
/// </summary>
[FirestoreData]
public class FurnitureData
{
    [FirestoreProperty]
    public string furnitureId { get; set; }

    [FirestoreProperty]
    public string name { get; set; }

    [FirestoreProperty]
    public string category { get; set; }

    [FirestoreProperty]
    public double price { get; set; }

    [FirestoreProperty]
    public string sellerURL { get; set; }

    [FirestoreProperty]
    public int favouriteCount { get; set; }

    [FirestoreProperty]
    public string modelName { get; set; } // Prefab name in Unity Resources

    [FirestoreProperty]
    public string description { get; set; }

    [FirestoreProperty]
    public FurnitureDimensions dimensions { get; set; }

    [FirestoreProperty]
    public Timestamp createdAt { get; set; }

    [FirestoreProperty]
    public Timestamp updatedAt { get; set; }

    [FirestoreProperty]
    public bool isActive { get; set; }

    public string GetPriceLabel()
    {
        return $"${price:0.00}";
    }

    public string GetResourcePath()
    {
        return $"{Constants.FurnitureResourcesFolder}/{modelName}";
    }
}

[FirestoreData]
public class FurnitureDimensions
{
    [FirestoreProperty]
    public float width { get; set; }

    [FirestoreProperty]
    public float height { get; set; }

    [FirestoreProperty]
    public float depth { get; set; }

    public static FurnitureDimensions Default()
    {
        return new FurnitureDimensions
        {
            width = 1.5f,
            height = 1f,
            depth = 1f
        };
    }
}
