using UnityEngine;

/// <summary>
/// A box the player can walk into and interact with to travel to a newly
/// generated dungeon.
///
/// Setup: put this on an object with a Box Collider (it is switched to
/// "Is Trigger" automatically) and size the box in the Scene view. It can sit
/// inside the end room prefab or directly in the scene. The generator is found
/// automatically, or you can assign it.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class NextLevelTrigger : MonoBehaviour
{
    [Header("Interaction")]
    public KeyCode interactKey = KeyCode.E;

    [Tooltip("Text shown while the player stands in the box.")]
    public string promptText = "Press E to enter the next level";

    public bool showPrompt = true;

    [Tooltip("Seconds before this trigger can be used again (only matters if " +
             "the trigger survives the rebuild, e.g. it lives in the scene).")]
    public float cooldown = 1f;

    [Header("Generator")]
    [Tooltip("Leave empty to find the RoomChainGenerator in the scene automatically.")]
    public RoomChainGenerator generator;

    [Header("Debug")]
    public bool debugLog = true;

    private bool playerInside;
    private float nextUseTime;

    // Runs when the component is first added: make the box a trigger.
    private void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    private void Awake()
    {
        BoxCollider box = GetComponent<BoxCollider>();

        if (!box.isTrigger)
            box.isTrigger = true;

        if (generator == null)
            generator = FindAnyObjectByType<RoomChainGenerator>();

        if (generator == null && debugLog)
            Debug.LogWarning("NextLevelTrigger: no RoomChainGenerator found in the scene.", this);
    }

    private void Update()
    {
        if (!playerInside || Time.time < nextUseTime)
            return;

        if (Input.GetKeyDown(interactKey))
            Activate();
    }

    private void Activate()
    {
        if (generator == null)
            generator = FindAnyObjectByType<RoomChainGenerator>();

        if (generator == null)
        {
            Debug.LogWarning("NextLevelTrigger: no RoomChainGenerator found, can't build the next level.", this);
            return;
        }

        nextUseTime = Time.time + cooldown;
        playerInside = false;

        if (debugLog)
            Debug.Log("Generating the next level...", this);

        // Counts for the "FLOOR DESCENDED" score on the game over screen.
        RunStats.FloorsDescended++;

        // Clears the old level, builds a new one and moves the player to its
        // start room. This object may be destroyed with the old level.
        generator.GenerateDungeon();
    }

    // ------------------------------------------------------------------
    // Detecting the player
    // ------------------------------------------------------------------

    private bool IsPlayer(Collider other)
    {
        return other.GetComponentInParent<PlayerHealth>() != null ||
               other.GetComponentInParent<PlayerMovement>() != null ||
               other.CompareTag("Player");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayer(other))
            playerInside = true;
    }

    // Keeps the state right if the player was already inside when this started.
    private void OnTriggerStay(Collider other)
    {
        if (!playerInside && Time.time >= nextUseTime && IsPlayer(other))
            playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other))
            playerInside = false;
    }

    // ------------------------------------------------------------------
    // Prompt and editor preview
    // ------------------------------------------------------------------

    private void OnGUI()
    {
        if (!showPrompt || !playerInside)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = 22;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        float width = 500f;
        float height = 40f;
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.75f, width, height);

        // Simple shadow so the text is readable on any background.
        GUIStyle shadow = new GUIStyle(style);
        shadow.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), promptText, shadow);
        GUI.Label(rect, promptText, style);
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            return;

        Gizmos.color = new Color(0f, 1f, 0.4f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}