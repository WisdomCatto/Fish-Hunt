using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Put this on the Player. Enemies call TakeDamage to hurt the player.
/// The current HP is drawn in the top-left corner by this script itself.
/// No Canvas or other UI object is needed.
/// When health reaches 0 the game over scene is loaded.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;

    [Header("HP Display (top-left)")]
    public bool showHealth = true;

    [Tooltip("Distance from the top-left corner of the screen, in pixels.")]
    public Vector2 screenOffset = new Vector2(20f, 15f);

    public int fontSize = 32;

    [Header("Game Over")]
    [Tooltip("Load the game over scene when the player dies.")]
    public bool loadGameOverScene = true;

    [Tooltip("Seconds to wait after dying before the game over scene loads.")]
    public float gameOverDelay = 0.75f;

    [Header("Events")]
    [Tooltip("Runs once when health reaches 0 (before the game over scene loads).")]
    public UnityEvent onDeath;

    private int currentHealth;
    private bool dead;
    private GUIStyle style;

    public int CurrentHealth
    {
        get { return currentHealth; }
    }

    private void Awake()
    {
        currentHealth = maxHealth;

        // Two PlayerHealth components would each draw their own HP text on top
        // of each other, and enemies would only damage one of them.
        int count = FindObjectsByType<PlayerHealth>(FindObjectsInactive.Exclude).Length;
        if (count > 1)
        {
            Debug.LogWarning("There are " + count + " PlayerHealth components in " +
                "the scene. This one is on '" + name + "'. Remove the extras, " +
                "or their HP texts will overlap.", this);
        }
    }

    public void TakeDamage(int amount)
    {
        if (dead || amount <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - amount);

        Debug.Log("Player took " + amount + " damage. Health: " +
            currentHealth + "/" + maxHealth);

        if (currentHealth == 0)
            Die();
    }

    private void Die()
    {
        dead = true;
        Debug.Log("Player died.");

        // Stop the player from moving once dead.
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
            movement.enabled = false;

        // Stop the player from attacking once dead.
        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null)
            combat.enabled = false;

        onDeath.Invoke();

        if (loadGameOverScene)
            Invoke(nameof(LoadGameOver), Mathf.Max(0f, gameOverDelay));
    }

    private void LoadGameOver()
    {
        RunStats.TriggerGameOver();
    }

    // Draws the HP in the top-left corner (no Canvas needed).
    private void OnGUI()
    {
        if (!showHealth)
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontStyle = FontStyle.Bold;
        }

        style.fontSize = fontSize;

        string text = "HP: " + currentHealth + " / " + maxHealth;
        Rect rect = new Rect(screenOffset.x, screenOffset.y, 500f, fontSize * 1.6f);

        // Dark shadow so it stays readable on any background.
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height),
            text, style);

        // Green when healthy, turning red as health drops.
        float ratio = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
        style.normal.textColor = Color.Lerp(Color.red, Color.green, ratio);
        GUI.Label(rect, text, style);
    }
}