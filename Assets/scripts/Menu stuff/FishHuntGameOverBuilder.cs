#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Builds the whole Fish Hunt game over screen automatically:
/// Canvas, full red background, big GAME OVER sign, FLOOR DESCENDED counter,
/// RESET / RETURN TO MAIN MENU items, fade, EventSystem, and connects
/// everything to GameOverController.
///
/// Put this file in the folder "Assets/Editor".
/// Menu: Tools > Fish Hunt > ...
/// </summary>
public static class FishHuntGameOverBuilder
{
    // Must match RunStats.GameOverSceneName.
    private const string ScenePath = "Assets/Scenes/GameOverScene.unity";

    private static readonly Color RedColor = new Color(0.75f, 0f, 0f, 1f);
    private static readonly Color TextNormal = new Color(1f, 0.8f, 0.8f, 0.85f);

    // ---------- Editor menu ----------

    [MenuItem("Tools/Fish Hunt/Create Game Over Screen (Current Scene)")]
    private static void CreateInCurrentScene()
    {
        Build();
    }

    [MenuItem("Tools/Fish Hunt/Create Game Over Screen (New Scene)")]
    private static void CreateInNewScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Solid red camera so no skybox shows behind the UI.
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RedColor;
        }

        if (!Build()) return;

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string path = AssetDatabase.GenerateUniqueAssetPath(ScenePath);
        EditorSceneManager.SaveScene(scene, path);
        AddSceneToBuildSettings(path);

        Debug.Log("[Fish Hunt] Game over scene saved at: " + path +
            ". Its name must match RunStats.GameOverSceneName.");
    }

    // ---------- Builder ----------

    private static bool Build()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog(
                "TextMeshPro is not ready",
                "Import TMP Essential Resources first:\nWindow > TextMeshPro > Import TMP Essential Resources\n\nThen run this menu again.",
                "OK");
            return false;
        }

        if (Object.FindAnyObjectByType<GameOverController>() != null)
        {
            EditorUtility.DisplayDialog("Already exists",
                "This scene already has a GameOverController. Delete it first to rebuild.", "OK");
            return false;
        }

        // --- Canvas ---
        var canvasGO = new GameObject("GameOverCanvas", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Game Over Screen");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform root = canvasGO.transform;

        // --- Full red background ---
        var bg = CreateImage("Background_Red", root, RedColor);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;

        // --- Big GAME OVER sign ---
        var title = CreateText("Title", root, "GAME OVER", 230, Color.white);
        title.fontStyle = FontStyles.Bold;
        title.raycastTarget = false;
        PlaceCentered(title.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(1700, 300));

        // --- Floor counter ---
        var floor = CreateText("FloorCount", root, "FLOOR DESCENDED : 0", 64, Color.white);
        floor.fontStyle = FontStyles.Bold;
        floor.raycastTarget = false;
        PlaceCentered(floor.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(1400, 100));

        // --- Menu items ---
        string[] names = { "RESET", "RETURN TO MAIN MENU" };
        float[] ys = { 0.30f, 0.20f };
        var labels = new TMP_Text[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            var t = CreateText("Button_" + names[i].Replace(" ", ""), root, names[i], 56, TextNormal);
            PlaceCentered(t.rectTransform, new Vector2(0.5f, ys[i]), new Vector2(1000, 80));
            labels[i] = t;
        }

        // --- Fade overlay (topmost) ---
        var fadeImg = CreateImage("FadeOverlay", root, Color.black);
        Stretch(fadeImg.rectTransform);
        fadeImg.raycastTarget = false;
        var fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.blocksRaycasts = false;
        fade.interactable = false;

        // --- EventSystem ---
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
#if ENABLE_INPUT_SYSTEM
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // --- Controller + wiring ---
        var controllerGO = new GameObject("GameOver");
        Undo.RegisterCreatedObjectUndo(controllerGO, "Create Game Over Screen");
        var controller = controllerGO.AddComponent<GameOverController>();

        var so = new SerializedObject(controller);
        SerializedProperty itemsProp = so.FindProperty("items");
        for (int i = 0; i < labels.Length && i < itemsProp.arraySize; i++)
        {
            itemsProp.GetArrayElementAtIndex(i).FindPropertyRelative("label").objectReferenceValue = labels[i];
        }
        so.FindProperty("floorText").objectReferenceValue = floor;
        so.FindProperty("fadeGroup").objectReferenceValue = fade;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = controllerGO;

        Debug.Log("[Fish Hunt] Game over screen created. Check 'Game Scene Name' and " +
            "'Main Menu Scene Name' on GameOverController.");
        return true;
    }

    // ---------- UI helpers ----------

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = true;
        return t;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    private static void AddSceneToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == path) return;

        var list = new EditorBuildSettingsScene[scenes.Length + 1];
        for (int i = 0; i < scenes.Length; i++) list[i] = scenes[i];
        list[scenes.Length] = new EditorBuildSettingsScene(path, true); // added at the end
        EditorBuildSettings.scenes = list;
    }
}
#endif