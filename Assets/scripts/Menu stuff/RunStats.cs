using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps the numbers of the current run (they survive scene loads) and starts
/// the game over screen.
///
/// From PlayerHealth, when HP reaches 0, call:   RunStats.TriggerGameOver();
/// </summary>
public static class RunStats
{
    /// <summary>Name of the game over scene. It must be in Build Settings.</summary>
    public const string GameOverSceneName = "GameOverScene";

    /// <summary>How many times the player went down to a new dungeon.</summary>
    public static int FloorsDescended;

    private static bool gameOverStarted;

    // Static values would otherwise survive entering Play mode when Domain
    // Reload is turned off in the editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLaunch()
    {
        ResetRun();
    }

    /// <summary>Starts a fresh run: floor count and carried inventory are cleared.
    /// Call before loading the game scene again.</summary>
    public static void ResetRun()
    {
        FloorsDescended = 0;
        gameOverStarted = false;

        // A new run starts with an empty inventory.
        PlayerInventory.ClearCarried();
    }

    /// <summary>Loads the game over scene. Safe to call more than once.</summary>
    public static void TriggerGameOver()
    {
        if (gameOverStarted)
            return;

        gameOverStarted = true;
        SceneManager.LoadScene(GameOverSceneName);
    }
}