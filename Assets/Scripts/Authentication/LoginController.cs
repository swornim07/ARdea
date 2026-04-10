using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles login and registration for the app.
/// </summary>
public class LoginController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_InputField displayNameInput;
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button registerButton;
    [SerializeField] private TextMeshProUGUI helperText;
    [SerializeField] private TextMeshProUGUI errorText;
    [SerializeField] private GameObject loadingPanel;

    private async void Start()
    {
        helperText.text = $"Admin login uses {Constants.DefaultAdminEmail}. Google and Phone OTP need Firebase device setup.";
        errorText.gameObject.SetActive(false);
        loadingPanel.SetActive(false);

        loginButton.onClick.AddListener(OnLoginClicked);
        registerButton.onClick.AddListener(OnRegisterClicked);

        AuthManager.Instance.OnAuthStateChanged += HandleAuthStateChanged;
        AuthManager.Instance.OnAuthError += HandleAuthError;

        if (!await AuthManager.Instance.EnsureInitializedAsync())
        {
            return;
        }

        if (AuthManager.Instance.IsAuthenticated())
        {
            NavigateToLanding();
        }
    }

    private async void OnLoginClicked()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Please enter email and password");
            return;
        }

        if (!IsValidEmail(email))
        {
            ShowError("Please enter a valid email address");
            return;
        }

        ShowLoading(true);
        errorText.gameObject.SetActive(false);
        await AuthManager.Instance.SignInWithEmail(email, password);
        ShowLoading(false);
    }

    private async void OnRegisterClicked()
    {
        string displayName = displayNameInput.text.Trim();
        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(displayName))
        {
            ShowError("Please enter your display name");
            return;
        }

        if (!IsValidEmail(email))
        {
            ShowError("Please enter a valid email address");
            return;
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            ShowError("Password must be at least 6 characters");
            return;
        }

        ShowLoading(true);
        errorText.gameObject.SetActive(false);
        await AuthManager.Instance.RegisterWithEmail(email, password, displayName);
        ShowLoading(false);
    }

    public async void HandleGoogleSignInRequested()
    {
        ShowLoading(true);
        errorText.gameObject.SetActive(false);
        await AuthManager.Instance.SignInWithGoogle();
        ShowLoading(false);
    }

    public void HandlePhoneOtpRequested()
    {
        ShowError("Phone OTP sign-in still needs Firebase console phone-auth setup for this project.");
    }

    private void HandleAuthStateChanged(Firebase.Auth.FirebaseUser user)
    {
        if (user != null)
        {
            Debug.Log($"User authenticated: {user.Email}");
            NavigateToLanding();
        }
    }

    private void HandleAuthError(string error)
    {
        ShowError(error);
        ShowLoading(false);
    }

    private void NavigateToLanding()
    {
        SceneLoader.Instance.LoadLandingScene();
    }

    private void ShowError(string message)
    {
        errorText.text = message;
        errorText.gameObject.SetActive(true);
    }

    private void ShowLoading(bool show)
    {
        loadingPanel.SetActive(show);
        loginButton.interactable = !show;
        registerButton.interactable = !show;
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private void OnDestroy()
    {
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.OnAuthStateChanged -= HandleAuthStateChanged;
            AuthManager.Instance.OnAuthError -= HandleAuthError;
        }
    }
}
