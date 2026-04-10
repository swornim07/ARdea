using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages scene transitions throughout the app
/// Implements: System Flow as per Use Case Diagrams
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadScene(string sceneName)
    {
        if (SceneManager.GetActiveScene().name == sceneName)
        {
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void LoadLoginScene()
    {
        LoadScene(Constants.LoginSceneName);
    }

    public void LoadLandingScene()
    {
        LoadScene(Constants.LandingSceneName);
    }

    public void LoadARScene()
    {
        LoadScene(Constants.ARSceneName);
    }

    public void LoadAdminScene()
    {
        // Verify admin access before loading
        if (AuthManager.Instance != null && AuthManager.Instance.IsAdmin())
        {
            LoadScene(Constants.AdminSceneName);
        }
        else
        {
            Debug.LogWarning("Unauthorized admin access attempt");
        }
    }
}
