using System;
using System.Collections.Generic;
using Firebase.Firestore;
using UnityEngine;

/// <summary>
/// Saved design data structure
/// Contains only transform data, NOT spatial mesh (privacy & scope constraint)
/// Implements: Sequence Diagram - Save Design
/// </summary>
[FirestoreData]
public class SavedDesign
{
    [FirestoreProperty]
    public string designId { get; set; }

    [FirestoreProperty]
    public string userId { get; set; }

    [FirestoreProperty]
    public string designName { get; set; }

    [FirestoreProperty]
    public Timestamp createdAt { get; set; }

    [FirestoreProperty]
    public Timestamp updatedAt { get; set; }

    [FirestoreProperty]
    public List<PlacedFurnitureItem> furnitureItems { get; set; }

    public SavedDesign()
    {
        furnitureItems = new List<PlacedFurnitureItem>();
    }
}

[FirestoreData]
public class PlacedFurnitureItem
{
    [FirestoreProperty]
    public string furnitureId { get; set; }

    [FirestoreProperty]
    public string modelName { get; set; }

    [FirestoreProperty]
    public string displayName { get; set; }

    [FirestoreProperty]
    public SerializableVector3 position { get; set; }

    [FirestoreProperty]
    public SerializableVector3 rotation { get; set; }

    [FirestoreProperty]
    public SerializableVector3 scale { get; set; }
}

/// <summary>
/// Firestore-compatible Vector3
/// Unity's Vector3 cannot be directly serialized by Firestore
/// </summary>
[FirestoreData]
public class SerializableVector3
{
    [FirestoreProperty]
    public float x { get; set; }

    [FirestoreProperty]
    public float y { get; set; }

    [FirestoreProperty]
    public float z { get; set; }

    public SerializableVector3() { }

    public SerializableVector3(Vector3 vector)
    {
        x = vector.x;
        y = vector.y;
        z = vector.z;
    }
    
    public Vector3 ToVector3()
    {
        return new Vector3(x, y, z);
    }
}
