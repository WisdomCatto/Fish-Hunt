using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Game over screen of Fish Hunt: RESET / RETURN TO MAIN MENU.
/// Same style as MainMenuController: the selected item is shown in brackets
/// "[ RESET ]". Controls: W/S or Up/Down arrows, Enter/Space to choose,
/// mouse hover + click.
/// Shows "FLOOR DESCENDED : #" from RunStats.
/// </summary>
public class GameOverController : MonoBehaviour
{
    public enum GameOverAction { Reset, MainMenu }

    [Serializable]
    public class GameOverItem
    {
        public GameOverAction action;
        [Tooltip("Original text without brackets, e.g. RESET")]
        public string text = "RESET";
        public TMP_Text label;
    }

    [Header("Menu Items (top to bottom)")]
    [SerializeField] private GameOverItem[] items = new GameOverItem[]
    {
        new GameOverItem { action = GameOverAction.Reset,    text = "RESET" },
        new GameOverItem { action = GameOverAction.MainMenu, text = "RETURN TO MAIN MENU" },
    };

    [Header("Score")]
    [SerializeField] private TMP_Text floorText;
    [SerializeField] private string floorPrefix = "FLOOR DESCENDED : ";

    [Header("Scenes (must be in Build Settings)")]
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    [Header("Colors")]
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color normalColor = new Color(1f, 0.8f, 0.8f, 0.85f);
    [SerializeField] private Color backgroundColor = new Color(0.75f, 0f, 0f, 1f);

    [Header("Transition (optional)")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip moveSfx;
    [SerializeField] private AudioClip selectSfx;

    private int index;
    private bool busy;

    private void Awake()
    {
        // The game may have been paused or the cursor locked when the player died.
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Make the camera red too, in case it is showing behind the UI.
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
        }

        // Attach hover/click handlers to every label automatically.
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].label == null) continue;
            var hover = items[i].label.GetComponent<GameOverItemHover>();
            if (hover == null) hover = items[i].label.gameObject.AddComponent<GameOverItemHover>();
            hover.controller = this;
            hover.index = i;
        }

        if (fadeGroup != null) fadeGroup.alpha = 0f;
    }

    private void Start()
    {
        if (floorText != null)
            floorText.text = floorPrefix + RunStats.FloorsDescended;

        index = 0;
        Refresh();
    }

    private void Update()
    {
        if (busy) return;

        if (PressedUp()) Move(-1);
        else if (PressedDown()) Move(1);
        else if (PressedConfirm()) Activate();
    }

    // ---------- Navigation ----------

    private void Move(int dir)
    {
        Select((index + dir + items.Length) % items.Length);
    }

    /// <summary>Called by keyboard or mouse hover.</summary>
    public void Select(int i)
    {
        if (busy) return;
        if (i < 0 || i >= items.Length || i == index) return;
        index = i;
        Play(moveSfx);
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
                it.label.color = selectedColor;
            }
            else
            {
                it.label.text = it.text;
                it.label.color = normalColor;
            }
        }
    }

    // ---------- Actions ----------

    /// <summary>Called by Enter/Space or a mouse click.</summary>
    public void Activate()
    {
        if (busy) return;

        Play(selectSfx);

        switch (items[index].action)
        {
            case GameOverAction.Reset: ResetRun(); break;
            case GameOverAction.MainMenu: ReturnToMainMenu(); break;
        }
    }

    // A fresh scene load also gives the player full health again.
    public void ResetRun()
    {
        RunStats.ResetRun();
        StartCoroutine(LoadSceneRoutine(gameSceneName));
    }

    public void ReturnToMainMenu()
    {
        RunStats.ResetRun();
        StartCoroutine(LoadSceneRoutine(mainMenuSceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        busy = true;

        if (fadeGroup != null)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
        }

        SceneManager.LoadScene(sceneName);
    }

    private void Play(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }

    // ---------- Input (works with the new and the old Input System) ----------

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