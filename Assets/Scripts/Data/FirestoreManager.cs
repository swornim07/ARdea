using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase;
using Firebase.Firestore;
using UnityEngine;

/// <summary>
/// Manages all Firestore database operations for the app.
/// </summary>
public class FirestoreManager : MonoBehaviour
{
    public static FirestoreManager Instance { get; private set; }

    private FirebaseFirestore db;
    private readonly TaskCompletionSource<bool> initializationSource = new();

    private const string USERS_COLLECTION = "Users";
    private const string FURNITURE_COLLECTION = "Furniture";
    private const string SAVED_DESIGNS_COLLECTION = "SavedDesigns";
    private const string FAVOURITES_COLLECTION = "Favourites";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirestore();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private async void InitializeFirestore()
    {
        try
        {
            DependencyStatus dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (dependencyStatus != DependencyStatus.Available)
            {
                Debug.LogError($"Firestore dependency error: {dependencyStatus}");
                initializationSource.TrySetResult(false);
                return;
            }

            db = FirebaseFirestore.DefaultInstance;
            initializationSource.TrySetResult(true);
            Debug.Log("Firestore initialized");
        }
        catch (Exception exception)
        {
            Debug.LogError($"Firestore initialization failed: {exception.Message}");
            initializationSource.TrySetResult(false);
        }
    }

    public async Task<bool> EnsureInitializedAsync()
    {
        return await initializationSource.Task;
    }

    public async Task CreateUserDocument(string userId, string email, string displayName, bool isAdmin)
    {
        if (!await EnsureInitializedAsync())
        {
            return;
        }

        try
        {
            Dictionary<string, object> userData = new()
            {
                { "email", email },
                { "displayName", displayName },
                { "isAdmin", isAdmin },
                { "createdAt", FieldValue.ServerTimestamp }
            };

            await db.Collection(USERS_COLLECTION).Document(userId).SetAsync(userData, SetOptions.MergeAll);
            Debug.Log($"User document created: {userId}");
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error creating user document: {exception.Message}");
        }
    }

    public async Task<List<Dictionary<string, object>>> GetAllUsers()
    {
        List<Dictionary<string, object>> users = new();
        if (!await EnsureInitializedAsync())
        {
            return users;
        }

        try
        {
            QuerySnapshot snapshot = await db.Collection(USERS_COLLECTION).GetSnapshotAsync();
            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                Dictionary<string, object> user = document.ToDictionary();
                user["userId"] = document.Id;
                users.Add(user);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching users: {exception.Message}");
        }

        return users;
    }

    public async Task<List<FurnitureData>> GetFurnitureCatalog()
    {
        List<FurnitureData> furnitureList = new();
        if (!await EnsureInitializedAsync())
        {
            return furnitureList;
        }

        try
        {
            QuerySnapshot snapshot = await db.Collection(FURNITURE_COLLECTION)
                .WhereEqualTo("isActive", true)
                .OrderBy("category")
                .OrderBy("name")
                .GetSnapshotAsync();

            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                FurnitureData furniture = document.ConvertTo<FurnitureData>();
                furniture.furnitureId = document.Id;
                furnitureList.Add(furniture);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching furniture: {exception.Message}");
        }

        return furnitureList;
    }

    public async Task<List<FurnitureData>> GetAdminFurnitureCatalog()
    {
        List<FurnitureData> furnitureList = new();
        if (!await EnsureInitializedAsync())
        {
            return furnitureList;
        }

        try
        {
            QuerySnapshot snapshot = await db.Collection(FURNITURE_COLLECTION)
                .OrderBy("name")
                .GetSnapshotAsync();

            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                FurnitureData furniture = document.ConvertTo<FurnitureData>();
                furniture.furnitureId = document.Id;
                furnitureList.Add(furniture);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching admin furniture list: {exception.Message}");
        }

        return furnitureList;
    }

    public async Task<FurnitureData> GetFurnitureById(string furnitureId)
    {
        if (string.IsNullOrWhiteSpace(furnitureId) || !await EnsureInitializedAsync())
        {
            return null;
        }

        try
        {
            DocumentSnapshot snapshot = await db.Collection(FURNITURE_COLLECTION).Document(furnitureId).GetSnapshotAsync();
            if (!snapshot.Exists)
            {
                return null;
            }

            FurnitureData furniture = snapshot.ConvertTo<FurnitureData>();
            furniture.furnitureId = snapshot.Id;
            return furniture;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching furniture item: {exception.Message}");
            return null;
        }
    }

    public async Task<bool> UpsertFurnitureMetadata(FurnitureData furniture)
    {
        if (furniture == null || !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            bool isNewItem = string.IsNullOrWhiteSpace(furniture.furnitureId);
            DocumentReference docRef = isNewItem
                ? db.Collection(FURNITURE_COLLECTION).Document()
                : db.Collection(FURNITURE_COLLECTION).Document(furniture.furnitureId);

            if (isNewItem)
            {
                furniture.furnitureId = docRef.Id;
                furniture.createdAt = Timestamp.GetCurrentTimestamp();
            }

            furniture.updatedAt = Timestamp.GetCurrentTimestamp();
            furniture.isActive = true;

            await docRef.SetAsync(furniture, SetOptions.MergeAll);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error saving furniture metadata: {exception.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteFurnitureMetadata(string furnitureId)
    {
        if (string.IsNullOrWhiteSpace(furnitureId) || !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            await db.Collection(FURNITURE_COLLECTION).Document(furnitureId)
                .UpdateAsync(new Dictionary<string, object>
                {
                    { "isActive", false },
                    { "updatedAt", FieldValue.ServerTimestamp }
                });
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error deleting furniture: {exception.Message}");
            return false;
        }
    }

    public async Task<bool> SaveDesign(SavedDesign design, bool overwriteExisting)
    {
        if (design == null || !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            bool createNew = string.IsNullOrWhiteSpace(design.designId) || !overwriteExisting;
            DocumentReference docRef = createNew
                ? db.Collection(SAVED_DESIGNS_COLLECTION).Document()
                : db.Collection(SAVED_DESIGNS_COLLECTION).Document(design.designId);

            if (createNew)
            {
                design.designId = docRef.Id;
                design.createdAt = Timestamp.GetCurrentTimestamp();
            }

            design.updatedAt = Timestamp.GetCurrentTimestamp();
            await docRef.SetAsync(design);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error saving design: {exception.Message}");
            return false;
        }
    }

    public async Task<List<SavedDesign>> GetUserDesigns(string userId)
    {
        List<SavedDesign> designs = new();
        if (string.IsNullOrWhiteSpace(userId) || !await EnsureInitializedAsync())
        {
            return designs;
        }

        try
        {
            Query query = db.Collection(SAVED_DESIGNS_COLLECTION)
                .WhereEqualTo("userId", userId);

            QuerySnapshot snapshot;
            try
            {
                snapshot = await query
                    .OrderByDescending("updatedAt")
                    .GetSnapshotAsync();
            }
            catch (Exception exception) when (exception.Message.Contains("requires an index", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("SavedDesigns composite index missing. Falling back to client-side sort.");
                snapshot = await query.GetSnapshotAsync();
            }

            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                SavedDesign design = document.ConvertTo<SavedDesign>();
                design.designId = document.Id;
                design.furnitureItems ??= new List<PlacedFurnitureItem>();
                designs.Add(design);
            }

            designs = designs
                .OrderByDescending(design => design.updatedAt?.Seconds ?? 0)
                .ThenByDescending(design => design.updatedAt?.Nanoseconds ?? 0)
                .ToList();
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching designs: {exception.Message}");
        }

        return designs;
    }

    public async Task<bool> DeleteDesign(string designId)
    {
        if (string.IsNullOrWhiteSpace(designId) || !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            await db.Collection(SAVED_DESIGNS_COLLECTION).Document(designId).DeleteAsync();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error deleting design: {exception.Message}");
            return false;
        }
    }

    public async Task<bool> AddToFavourites(string userId, string furnitureId)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(furnitureId) ||
            !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            string favouriteId = $"{userId}_{furnitureId}";
            Dictionary<string, object> favouriteData = new()
            {
                { "userId", userId },
                { "furnitureId", furnitureId },
                { "timestamp", FieldValue.ServerTimestamp }
            };

            await db.Collection(FAVOURITES_COLLECTION).Document(favouriteId).SetAsync(favouriteData);
            await db.Collection(FURNITURE_COLLECTION).Document(furnitureId)
                .UpdateAsync("favouriteCount", FieldValue.Increment(1));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error adding to favourites: {exception.Message}");
            return false;
        }
    }

    public async Task<bool> RemoveFromFavourites(string userId, string furnitureId)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(furnitureId) ||
            !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            string favouriteId = $"{userId}_{furnitureId}";
            await db.Collection(FAVOURITES_COLLECTION).Document(favouriteId).DeleteAsync();
            await db.Collection(FURNITURE_COLLECTION).Document(furnitureId)
                .UpdateAsync("favouriteCount", FieldValue.Increment(-1));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error removing from favourites: {exception.Message}");
            return false;
        }
    }

    public async Task<bool> IsFavourite(string userId, string furnitureId)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(furnitureId) ||
            !await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            string favouriteId = $"{userId}_{furnitureId}";
            DocumentSnapshot snapshot = await db.Collection(FAVOURITES_COLLECTION)
                .Document(favouriteId)
                .GetSnapshotAsync();
            return snapshot.Exists;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error checking favourite status: {exception.Message}");
            return false;
        }
    }

    public async Task<List<string>> GetUserFavourites(string userId)
    {
        List<string> favourites = new();
        if (string.IsNullOrWhiteSpace(userId) || !await EnsureInitializedAsync())
        {
            return favourites;
        }

        try
        {
            QuerySnapshot snapshot = await db.Collection(FAVOURITES_COLLECTION)
                .WhereEqualTo("userId", userId)
                .GetSnapshotAsync();

            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                favourites.Add(document.GetValue<string>("furnitureId"));
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error fetching favourites: {exception.Message}");
        }

        return favourites;
    }

    public async Task SeedStarterCatalogIfEmpty()
    {
        if (!await EnsureInitializedAsync())
        {
            return;
        }

        try
        {
            QuerySnapshot snapshot = await db.Collection(FURNITURE_COLLECTION).Limit(1).GetSnapshotAsync();
            if (snapshot.Count > 0)
            {
                return;
            }

            List<Task<bool>> tasks = FurnitureAssetLibrary.GetOptions()
                .Select(option => UpsertFurnitureMetadata(new FurnitureData
                {
                    name = option.DisplayName,
                    category = option.SuggestedCategory,
                    description = $"Starter catalog item for {option.DisplayName}.",
                    modelName = option.ModelName,
                    price = 199.99,
                    sellerURL = "https://example.com",
                    favouriteCount = 0,
                    dimensions = new FurnitureDimensions
                    {
                        width = option.SuggestedSize.x,
                        height = option.SuggestedSize.y,
                        depth = option.SuggestedSize.z
                    },
                    isActive = true
                }))
                .ToList();

            await Task.WhenAll(tasks);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error seeding starter catalog: {exception.Message}");
        }
    }
}
