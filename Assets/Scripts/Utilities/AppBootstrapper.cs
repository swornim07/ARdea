using UnityEngine;

/// <summary>
/// Creates the persistent app services before the first scene is shown.
/// </summary>
public static class AppBootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        GameObject existingRoot = GameObject.Find(Constants.AppRootName);
        if (existingRoot != null)
        {
            return;
        }

        GameObject appRoot = new(Constants.AppRootName);
        Object.DontDestroyOnLoad(appRoot);

        appRoot.AddComponent<SceneLoader>();
        appRoot.AddComponent<AuthManager>();
        appRoot.AddComponent<FirestoreManager>();
        appRoot.AddComponent<TemplateUiBootstrapper>();
    }
}
