using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Pause menu of Fish Hunt, opened and closed with the Esc key.
/// RESUME / RESET / RETURN TO MAIN MENU.
///
/// Nothing has to be added to any scene: this object creates itself when the
/// game starts, builds its own UI and survives scene changes. It works in every
/// scene EXCEPT the ones listed in ExcludedScenes below (main menu, game over).
///
/// Same style as MainMenuController: the selected item is shown in brackets
/// "[ RESUME ]". Controls: W/S or Up/Down arrows, Enter/Space to choose,
/// mouse hover + click, Esc to close.
/// While paused, the game is frozen and the player's controls are switched off.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    // ------------------------------------------------------------------
    // Settings: change these names to match your scenes.
    // ------------------------------------------------------------------

    /// <summary>Scene where a new run starts (RESET loads this one).</summary>
    private const string RunStartSceneName = "GameScene";

    private const string MainMenuSceneName = "MainMenuScene";

    /// <summary>Scenes where the pause menu is NOT available.</summary>
    private static readonly string[] ExcludedScenes =
    {
        MainMenuSceneName,
        RunStats.GameOverSceneName,
    };

    private const bool PauseAudio = true;

    private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.7f);
    private static readonly Color SelectedColor = Color.white;
    private static readonly Color NormalColor = new Color(0.78f, 0.88f, 1f, 0.85f);

    // ------------------------------------------------------------------

    private enum PauseAction { Resume, Reset, MainMenu }

    private class PauseItem
    {
        public PauseAction action;
        public string text;
        public TMP_Text label;
    }

    private static PauseMenuController instance;

    private readonly PauseItem[] items =
    {
        new PauseItem { action = PauseAction.Resume,   text = "RESUME" },
        new PauseItem { action = PauseAction.Reset,    text = "RESET" },
        new PauseItem { action = PauseAction.MainMenu, text = "RETURN TO MAIN MENU" },
    };

    private GameObject pausePanel;
    private GameObject createdEventSystem;

    private int index;
    private bool paused;
    private bool allowedHere;

    private PlayerHealth playerHealth;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;

    // Player scripts that were switched off for the pause.
    private readonly List<Behaviour> disabledWhilePaused = new List<Behaviour>();

    public static bool IsPaused
    {
        get { return instance != null && instance.paused; }
    }

    // ------------------------------------------------------------------
    // Creating itself
    // ------------------------------------------------------------------

    // Runs once when the game starts, in whatever scene it begins in.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        GameObject go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenuController>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        if (TMP_Settings.instance == null)
        {
            Debug.LogError("PauseMenu: TextMeshPro is not ready. Import it via " +
                "Window > TextMeshPro > Import TMP Essential Resources.");
            enabled = false;
            return;
        }

        BuildUI();

        allowedHere = IsSceneAllowed(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;

            // Safety: never leave the game frozen if this object disappears.
            if (paused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }
    }

    private bool IsSceneAllowed(string sceneName)
    {
        foreach (string excluded in ExcludedScenes)
        {
            if (sceneName == excluded)
                return false;
        }

        return true;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        allowedHere = IsSceneAllowed(scene.name);

        // Everything from the old scene is gone: start the new one unpaused.
        ForceClose();

        playerHealth = null;

        // If the new scene brings its own EventSystem, ours isn't needed.
        if (createdEventSystem != null && FindOtherEventSystem() != null)
        {
            Destroy(createdEventSystem);
            createdEventSystem = null;
        }
    }

    // ------------------------------------------------------------------
    // Update
    // ------------------------------------------------------------------

    private void Update()
    {
        if (!allowedHere)
            return;

        if (PressedPause())
        {
            if (paused) Resume();
            else Pause();

            return;
        }

        if (!paused) return;

        if (PressedUp()) Move(-1);
        else if (PressedDown()) Move(1);
        else if (PressedConfirm()) Activate();
    }

    // ------------------------------------------------------------------
    // Pause / resume
    // ------------------------------------------------------------------

    private void Pause()
    {
        if (paused) return;

        // A dead player goes to the game over screen, not the pause menu.
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth != null && playerHealth.CurrentHealth <= 0)
            return;

        paused = true;

        Time.timeScale = 0f;
        if (PauseAudio) AudioListener.pause = true;

        // Switch off the player's controls so clicks and keys don't leak
        // through the menu (shooting, switching slots, walking).
        disabledWhilePaused.Clear();
        DisableIfEnabled(FindAnyObjectByType<PlayerCombat>());
        DisableIfEnabled(FindAnyObjectByType<PlayerMovement>());
        DisableIfEnabled(FindAnyObjectByType<PlayerInventory>());

        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        EnsureEventSystem();

        index = 0;
        Refresh();

        pausePanel.SetActive(true);
    }

    private void Resume()
    {
        if (!paused) return;

        paused = false;
        pausePanel.SetActive(false);

        foreach (Behaviour b in disabledWhilePaused)
        {
            if (b != null) b.enabled = true;
        }

        disabledWhilePaused.Clear();

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLock;

        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Closes the menu without restoring anything from the old scene.
    private void ForceClose()
    {
        paused = false;
        disabledWhilePaused.Clear();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void DisableIfEnabled(Behaviour b)
    {
        if (b != null && b.enabled)
        {
            b.enabled = false;
            disabledWhilePaused.Add(b);
        }
    }

    // ------------------------------------------------------------------
    // Navigation
    // ------------------------------------------------------------------

    private void Move(int dir)
    {
        Select((index + dir + items.Length) % items.Length);
    }

    /// <summary>Called by keyboard or mouse hover.</summary>
    public void Select(int i)
    {
        if (!paused) return;
        if (i < 0 || i >= items.Length || i == index) return;
        index = i;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            if (it.label == null) continue;

            if (i == index)
            {
                it.label.text = "[ " + it.text + " ]";
                it.label.color = SelectedColor;
            }
            else
            {
                it.label.text = it.text;
                it.label.color = NormalColor;
            }
        }
    }

    // ------------------------------------------------------------------
    // Actions
    // ------------------------------------------------------------------

    /// <summary>Called by Enter/Space or a mouse click.</summary>
    public void Activate()
    {
        if (!paused) return;

        switch (items[index].action)
        {
            case PauseAction.Resume: Resume(); break;
            case PauseAction.Reset: LeaveScene(RunStartSceneName); break;
            case PauseAction.MainMenu: LeaveScene(MainMenuSceneName); break;
        }
    }

    // RESET and MAIN MENU both end the run: floors and carried inventory are
    // cleared, and the next scene starts unfrozen.
    private void LeaveScene(string sceneName)
    {
        ForceClose();

        RunStats.ResetRun();
        SceneManager.LoadScene(sceneName);
    }

    // ------------------------------------------------------------------
    // UI building (done in code, so no scene setup is needed)
    // ------------------------------------------------------------------

    private void BuildUI()
    {
        // Canvas (sorted above other UI)
        GameObject canvasGO = new GameObject("PauseMenuCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // Panel: dark see-through overlay over the whole screen
        Image panelImage = CreateImage("PausePanel", canvasGO.transform, OverlayColor);
        Stretch(panelImage.rectTransform);
        pausePanel = panelImage.gameObject;
        Transform panel = panelImage.transform;

        // Big PAUSED sign
        TextMeshProUGUI title = CreateText("Title", panel, "PAUSED", 230, Color.white);
        title.fontStyle = FontStyles.Bold;
        title.raycastTarget = false;
        PlaceCentered(title.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(1700f, 300f));

        // Menu items
        float[] ys = { 0.46f, 0.36f, 0.26f };

        for (int i = 0; i < items.Length; i++)
        {
            TextMeshProUGUI t = CreateText("Button_" + items[i].action, panel,
                items[i].text, 56, NormalColor);
            PlaceCentered(t.rectTransform, new Vector2(0.5f, ys[i]), new Vector2(1000f, 80f));

            PauseItemHover hover = t.gameObject.AddComponent<PauseItemHover>();
            hover.controller = this;
            hover.index = i;

            items[i].label = t;
        }

        pausePanel.SetActive(false);
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent,
        string text, float size, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = true;
        return t;
    }

    private void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    // ------------------------------------------------------------------
    // EventSystem (buttons need one, but a scene may not have it)
    // ------------------------------------------------------------------

    private EventSystem FindOtherEventSystem()
    {
        foreach (EventSystem es in FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude))
        {
            if (createdEventSystem == null || es.gameObject != createdEventSystem)
                return es;
        }

        return null;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        createdEventSystem = new GameObject("PauseMenu EventSystem");
        createdEventSystem.transform.SetParent(transform, false);
        createdEventSystem.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
        InputSystemUIInputModule module = createdEventSystem.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        createdEventSystem.AddComponent<StandaloneInputModule>();
#endif
    }

    // ------------------------------------------------------------------
    // Input (works with the new and the old Input System)
    // ------------------------------------------------------------------

    private bool PressedPause()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private bool PressedUp()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
#endif
    }

    private bool PressedDown()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
#endif
    }

    private bool PressedConfirm()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
    }
}