using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Singleton manager handling Firebase Authentication operations.
/// </summary>
public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    private FirebaseAuth auth;
    private FirebaseUser currentUser;
    private readonly TaskCompletionSource<bool> initializationSource = new();
    private bool isInitialized;

    public event Action<FirebaseUser> OnAuthStateChanged;
    public event Action<string> OnAuthError;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirebase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                const string message = "Firebase initialization failed.";
                Debug.LogError(message);
                initializationSource.TrySetResult(false);
                OnAuthError?.Invoke(message);
                return;
            }

            if (task.Result != DependencyStatus.Available)
            {
                Debug.LogError($"Firebase dependency error: {task.Result}");
                initializationSource.TrySetResult(false);
                OnAuthError?.Invoke("Firebase initialization failed. Please check internet connection.");
                return;
            }

            auth = FirebaseAuth.DefaultInstance;
            auth.StateChanged += AuthStateChanged;
            currentUser = auth.CurrentUser;
            isInitialized = true;
            initializationSource.TrySetResult(true);
            OnAuthStateChanged?.Invoke(currentUser);
            Debug.Log("Firebase Authentication initialized successfully");
        });
    }

    private void AuthStateChanged(object sender, EventArgs eventArgs)
    {
        if (auth == null)
        {
            return;
        }

        if (auth.CurrentUser == currentUser)
        {
            return;
        }

        bool signedIn = currentUser != auth.CurrentUser && auth.CurrentUser != null;
        currentUser = auth.CurrentUser;

        if (signedIn)
        {
            Debug.Log($"Signed in: {currentUser.Email}");
        }
        else
        {
            Debug.Log("Signed out");
        }

        OnAuthStateChanged?.Invoke(currentUser);
    }

    public async Task<bool> EnsureInitializedAsync()
    {
        bool success = await initializationSource.Task;
        if (!success)
        {
            OnAuthError?.Invoke("Firebase Authentication is not ready.");
        }

        return success;
    }

    public async Task<bool> RegisterWithEmail(string email, string password, string displayName)
    {
        if (!await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(email, password);

            UserProfile profile = new() { DisplayName = displayName };
            await result.User.UpdateUserProfileAsync(profile);

            if (FirestoreManager.Instance != null)
            {
                await FirestoreManager.Instance.CreateUserDocument(
                    result.User.UserId,
                    email,
                    displayName,
                    email.Equals(Constants.DefaultAdminEmail, StringComparison.OrdinalIgnoreCase));
            }

            Debug.Log($"User registered successfully: {email}");
            return true;
        }
        catch (FirebaseException exception)
        {
            HandleAuthError(exception);
            return false;
        }
    }

    public async Task<bool> SignInWithEmail(string email, string password)
    {
        if (!await EnsureInitializedAsync())
        {
            return false;
        }

        try
        {
            await auth.SignInWithEmailAndPasswordAsync(email, password);
            Debug.Log($"User signed in: {email}");
            return true;
        }
        catch (FirebaseException exception)
        {
            HandleAuthError(exception);
            return false;
        }
    }

    public async Task<bool> SignInWithGoogle()
    {
        if (!await EnsureInitializedAsync())
        {
            return false;
        }

        OnAuthError?.Invoke("Google Sign-In needs Google OAuth / web client ID setup in Firebase and the Google Sign-In Unity plugin.");
        return false;
    }

    public void SignOut()
    {
        if (auth == null)
        {
            return;
        }

        auth.SignOut();
    }

    public bool IsAdmin()
    {
        return currentUser != null &&
               !string.IsNullOrWhiteSpace(currentUser.Email) &&
               currentUser.Email.Equals(Constants.DefaultAdminEmail, StringComparison.OrdinalIgnoreCase);
    }

    public FirebaseUser GetCurrentUser()
    {
        return currentUser;
    }

    public string GetCurrentUserId()
    {
        return currentUser?.UserId;
    }

    public bool IsAuthenticated()
    {
        return isInitialized && currentUser != null;
    }

    private void HandleAuthError(FirebaseException exception)
    {
        AuthError errorCode = (AuthError)exception.ErrorCode;
        string message = "Authentication failed";

        switch (errorCode)
        {
            case AuthError.EmailAlreadyInUse:
                message = "This email is already registered";
                break;
            case AuthError.InvalidEmail:
                message = "Invalid email format";
                break;
            case AuthError.WeakPassword:
                message = "Password must be at least 6 characters";
                break;
            case AuthError.WrongPassword:
                message = "Incorrect password";
                break;
            case AuthError.UserNotFound:
                message = "No account found with this email";
                break;
            case AuthError.NetworkRequestFailed:
                message = "Network error. Check internet connection";
                break;
            default:
                message = $"Error: {exception.Message}";
                break;
        }

        Debug.LogError($"Auth Error: {message}");
        OnAuthError?.Invoke(message);
    }

    private void OnDestroy()
    {
        if (auth != null)
        {
            auth.StateChanged -= AuthStateChanged;
        }
    }
}
