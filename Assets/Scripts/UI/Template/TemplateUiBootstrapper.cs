using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Applies the purchased template styling onto the existing Unity 6 scenes
/// so the app keeps the main project's logic while adopting the new UI look.
/// </summary>
public class TemplateUiBootstrapper : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        ApplyTheme(SceneManager.GetActiveScene());
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyTheme(scene);
    }

    private void ApplyTheme(Scene scene)
    {
        switch (scene.name)
        {
            case Constants.LoginSceneName:
                StyleLoginScene();
                break;
            case Constants.LandingSceneName:
                StyleStandardCanvas("LandingCanvas");
                break;
            case Constants.AdminSceneName:
                StyleStandardCanvas("AdminCanvas");
                break;
            case Constants.ARSceneName:
                StyleArScene();
                break;
        }
    }

    private void StyleLoginScene()
    {
        StyleStandardCanvas("LoginCanvas");

        TMP_InputField displayNameInput = FindByName<TMP_InputField>("DisplayNameInput");
        TMP_InputField emailInput = FindByName<TMP_InputField>("EmailInput");
        TMP_InputField passwordInput = FindByName<TMP_InputField>("PasswordInput");
        TemplateAssetCatalog.StyleInput(displayNameInput);
        TemplateAssetCatalog.StyleInput(emailInput);
        TemplateAssetCatalog.StyleInput(passwordInput);

        TemplateAssetCatalog.StyleButton(FindByName<Button>("LoginButton"));
        TemplateAssetCatalog.StyleButton(FindByName<Button>("RegisterButton"), TemplateAssetCatalog.AccentTint);

        LoginController loginController = FindFirstObjectByType<LoginController>();
        Transform loginCard = FindByName<Transform>("LoginCard");
        if (loginCard != null && loginCard.Find("TemplateLogo") == null)
        {
            Sprite logoSprite = TemplateAssetCatalog.LoadSprite("Texture/AppReal Logo");
            if (logoSprite != null)
            {
                GameObject logoObject = new("TemplateLogo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                logoObject.transform.SetParent(loginCard, false);
                logoObject.transform.SetSiblingIndex(0);

                Image image = logoObject.GetComponent<Image>();
                image.sprite = logoSprite;
                image.preserveAspect = true;
                image.color = Color.white;
                logoObject.GetComponent<LayoutElement>().preferredHeight = 160f;
            }
        }

        Transform buttonsRow = FindByName<Transform>("ButtonsRow");
        if (buttonsRow != null && buttonsRow.parent != null && buttonsRow.parent.Find("ExtraAuthRow") == null && loginController != null)
        {
            RectTransform row = RuntimeUIFactory.CreateContainer("ExtraAuthRow", buttonsRow.parent, true, 12, TextAnchor.MiddleCenter);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 58f;

            Button googleButton = RuntimeUIFactory.CreateButton("GoogleSignInButton", row, "Google", loginController.HandleGoogleSignInRequested, TemplateAssetCatalog.PrimaryTint);
            Button phoneButton = RuntimeUIFactory.CreateButton("PhoneOtpButton", row, "Phone OTP", loginController.HandlePhoneOtpRequested, TemplateAssetCatalog.AccentTint);
            TemplateAssetCatalog.StyleButton(googleButton, TemplateAssetCatalog.PrimaryTint);
            TemplateAssetCatalog.StyleButton(phoneButton, TemplateAssetCatalog.AccentTint);
        }

        TextMeshProUGUI helperText = FindByName<TextMeshProUGUI>("HelperText");
        if (helperText != null)
        {
            helperText.color = TemplateAssetCatalog.SoftText;
        }
    }

    private void StyleArScene()
    {
        TemplateAssetCatalog.StyleButton(FindByName<Button>("BackButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("RefreshCatalogButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("SaveButton"), TemplateAssetCatalog.AccentTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("SaveAsNewButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("ClearButton"), TemplateAssetCatalog.AccentTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("DeleteButton"), Constants.DangerColor);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("RotateLeftButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("RotateRightButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("ScaleUpButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("ScaleDownButton"), TemplateAssetCatalog.PrimaryTint);
        TemplateAssetCatalog.StyleButton(FindByName<Button>("OpenBuyButton"), TemplateAssetCatalog.AccentTint);

        TemplateAssetCatalog.StyleInput(FindByName<TMP_InputField>("DesignNameInput"));

        Image topPanel = FindByName<Image>("TopPanel");
        Image bottomBar = FindByName<Image>("BottomBar");
        if (topPanel != null)
        {
            TemplateAssetCatalog.StyleCard(topPanel, new Color(1f, 1f, 1f, 0.9f));
        }

        if (bottomBar != null)
        {
            TemplateAssetCatalog.StyleCard(bottomBar, new Color(1f, 1f, 1f, 0.9f));
        }
    }

    private void StyleStandardCanvas(string canvasName)
    {
        Transform canvasTransform = FindByName<Transform>(canvasName);
        if (canvasTransform == null)
        {
            return;
        }

        TemplateAssetCatalog.EnsureFullscreenImage(
            canvasTransform,
            "TemplateBackground",
            TemplateAssetCatalog.LoadSprite("Texture/UI/HomeTopImage"),
            new Color(1f, 1f, 1f, 0.18f));

        foreach (Button button in canvasTransform.GetComponentsInChildren<Button>(true))
        {
            string name = button.name.ToLowerInvariant();
            Color tint = name.Contains("delete")
                ? Constants.DangerColor
                : name.Contains("seed") || name.Contains("register") || name.Contains("logout")
                    ? TemplateAssetCatalog.AccentTint
                    : TemplateAssetCatalog.PrimaryTint;
            TemplateAssetCatalog.StyleButton(button, tint);
        }

        foreach (TMP_InputField inputField in canvasTransform.GetComponentsInChildren<TMP_InputField>(true))
        {
            TemplateAssetCatalog.StyleInput(inputField);
        }

        foreach (Image image in canvasTransform.GetComponentsInChildren<Image>(true))
        {
            if (image.name.Contains("Canvas") || image.name.Contains("Scroll") || image.name.Contains("Panel") || image.name.Contains("Card"))
            {
                if (image.name == "Background")
                {
                    image.sprite = TemplateAssetCatalog.LoadSprite("Texture/UI/HomeBG");
                    image.type = Image.Type.Sliced;
                    image.color = new Color(1f, 1f, 1f, 0.82f);
                }
            }
        }
    }

    private static T FindByName<T>(string name) where T : Component
    {
        GameObject gameObject = GameObject.Find(name);
        return gameObject != null ? gameObject.GetComponent<T>() : null;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }
}
