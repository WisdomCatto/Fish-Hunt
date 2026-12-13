using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The whole game over screen. Put this on one empty object in the GameOver
/// scene: it builds the red background, the GAME OVER sign, the floor counter
/// and both buttons by itself, so no UI has to be made by hand.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    [Header("Scenes (must be added in File > Build Settings)")]
    public string gameSceneName = "GameScene";
    public string mainMenuSceneName = "MainMenu";

    [Header("Look")]
    public Color backgroundColor = new Color(0.75f, 0f, 0f, 1f);
    public Color textColor = Color.white;
    public Color buttonColor = new Color(0.1f, 0.1f, 0.1f, 0.9f);
    public Color buttonHoverColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    [Header("Text")]
    public string titleText = "GAME OVER";
    public string floorLabel = "FLOOR DESCENDED : ";
    public int titleSize = 150;
    public int floorSize = 60;
    public int buttonTextSize = 40;

    private Font font;

    private void Awake()
    {
        // The game may have been paused or the cursor locked when the player died.
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Make the camera red too, in case the scene's camera is showing.
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
        }

        font = LoadFont();

        EnsureEventSystem();
        BuildUI();
    }

    // ------------------------------------------------------------------
    // Buttons
    // ------------------------------------------------------------------

    // Reset: a brand new run in the game scene (a fresh scene load also gives
    // the player full health again).
    public void OnResetClicked()
    {
        RunStats.ResetRun();
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnMainMenuClicked()
    {
        RunStats.ResetRun();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ------------------------------------------------------------------
    // UI building
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        // Canvas
        GameObject canvasObject = new GameObject("Game Over Canvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        // Full red background
        RectTransform background = CreateRect("Background", canvasObject.transform);
        Stretch(background);
        Image bg = background.gameObject.AddComponent<Image>();
        bg.color = backgroundColor;

        // Big GAME OVER sign
        CreateText("Title", canvasObject.transform, titleText, titleSize,
            new Vector2(0.5f, 0.72f), new Vector2(1600f, 220f), FontStyle.Bold);

        // Floor counter
        CreateText("Floor Count", canvasObject.transform,
            floorLabel + RunStats.FloorsDescended, floorSize,
            new Vector2(0.5f, 0.5f), new Vector2(1400f, 100f), FontStyle.Bold);

        // Buttons
        CreateButton("Reset Button", canvasObject.transform, "RESET",
            new Vector2(0.5f, 0.32f), OnResetClicked);

        CreateButton("Main Menu Button", canvasObject.transform, "RETURN TO MAIN MENU",
            new Vector2(0.5f, 0.2f), OnMainMenuClicked);
    }

    private RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private Text CreateText(string objectName, Transform parent, string content,
        int size, Vector2 anchor, Vector2 boxSize, FontStyle style)
    {
        RectTransform rect = CreateRect(objectName, parent);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = boxSize;

        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = textColor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        // Dark outline so the white text pops on the red background.
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(3f, -3f);

        return text;
    }

    private void CreateButton(string objectName, Transform parent, string label,
        Vector2 anchor, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = CreateRect(objectName, parent);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(700f, 100f);

        Image image = rect.gameObject.AddComponent<Image>();
        image.color = buttonColor;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHoverColor;
        colors.pressedColor = Color.white * 0.5f;
        colors.selectedColor = buttonColor;
        button.colors = colors;

        button.onClick.AddListener(onClick);

        CreateText("Label", rect, label, buttonTextSize,
            new Vector2(0.5f, 0.5f), rect.sizeDelta, FontStyle.Bold);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    // Buttons need an EventSystem to be clickable.
    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    // Unity renamed its built-in font in newer versions, so try both names.
    private Font LoadFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (f == null)
            f = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (f == null)
            f = Font.CreateDynamicFontFromOSFont("Arial", 32);

        return f;
    }
}