using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Piranha behaviour.
///  1. It chases the player.
///  2. When the player is inside the BITE BOX (a box in front of the piranha,
///     "Bite Range" long), it stops, flashes red and shows the red box.
///  3. After the warning ("Wind Up Time") it bites. The player is only hurt if
///     he is still inside the box at that moment, so he can dodge.
/// Nothing can be bitten from outside the box: no distance check is used.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    [Header("Pergerakan")]
    public float moveSpeed = 4.5f;

    [Header("Gigitan (bite box)")]
    [Tooltip("How far in front of the piranha the bite reaches, measured from its center.")]
    public float biteRange = 1.8f;

    [Tooltip("Width of the bite box.")]
    public float biteWidth = 1.5f;

    [Tooltip("Height of the bite box.")]
    public float biteHeight = 1.5f;

    public int attackDamage = 10;

    [Tooltip("Seconds between the start of one bite and the start of the next.")]
    public float attackCooldown = 1f;

    [Header("Peringatan sebelum gigit")]
    [Tooltip("How long the piranha flashes red before it bites.")]
    public float windUpTime = 0.4f;

    [Tooltip("How fast it flashes, in seconds per color change.")]
    public float flashInterval = 0.08f;

    public Color flashColor = Color.red;

    [Tooltip("Show the see-through red box during the warning and the bite.")]
    public bool showBiteBox = true;

    private Transform player;
    private Rigidbody rb;

    private bool isBiting;
    private float nextBiteTime;

    // This piranha's own material copies, so flashing it doesn't change the others.
    private readonly List<Material> bodyMaterials = new List<Material>();
    private readonly List<string> colorProperties = new List<string>();
    private readonly List<Color> originalColors = new List<Color>();

    private GameObject biteBoxVisual;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        CacheMaterials();
        CariPlayer();
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            CariPlayer();
            return;
        }

        // Standing still while winding up and biting.
        if (isBiting)
            return;

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(targetPos);

        // The player is in front of the piranha, inside the bite box.
        if (FindPlayerInBiteBox() != null)
        {
            if (Time.time >= nextBiteTime)
                StartCoroutine(BiteRoutine());

            return; // don't walk into the player
        }

        // Mengejar pemain
        Vector3 direction = (targetPos - transform.position).normalized;
        rb.MovePosition(transform.position + direction * moveSpeed * Time.fixedDeltaTime);
    }

    // Dipanggil oleh RoomEnemyTrigger saat enemy di-spawn.
    public void SetTarget(Transform target)
    {
        player = target;
    }

    // ------------------------------------------------------------------
    // Bite
    // ------------------------------------------------------------------

    private IEnumerator BiteRoutine()
    {
        isBiting = true;
        nextBiteTime = Time.time + attackCooldown;

        // The box is fixed now: the piranha doesn't turn while winding up, so
        // the player can step out of it.
        Vector3 center;
        Vector3 halfExtents;
        Quaternion rotation;
        GetBiteBox(out center, out halfExtents, out rotation);

        if (showBiteBox)
            biteBoxVisual = CreateBiteBoxVisual(center, halfExtents * 2f, rotation);

        // Warning: flash red.
        float timer = 0f;
        float interval = Mathf.Max(0.01f, flashInterval);

        while (timer < windUpTime)
        {
            SetFlash(((int)(timer / interval)) % 2 == 0);
            timer += Time.deltaTime;
            yield return null;
        }

        // The bite itself: only hurts if the player is still inside the box.
        SetFlash(true);

        PlayerHealth victim = FindPlayerInBox(center, halfExtents, rotation);

        if (victim != null)
        {
            Debug.Log(gameObject.name + " menggigit Player!", this);
            victim.TakeDamage(attackDamage);
        }
        else
        {
            Debug.Log(gameObject.name + " menggigit tapi meleset.", this);
        }

        if (biteBoxVisual != null)
        {
            SetBoxColor(biteBoxVisual, new Color(1f, 0f, 0f, 0.7f));
            Destroy(biteBoxVisual, 0.15f);
            biteBoxVisual = null;
        }

        yield return new WaitForSeconds(0.15f);

        SetFlash(false);
        isBiting = false;
    }

    // The box in front of the piranha: starts at its center and reaches
    // 'biteRange' forward.
    private void GetBiteBox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation)
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;

        forward.Normalize();

        rotation = Quaternion.LookRotation(forward, Vector3.up);
        center = transform.position + forward * (biteRange * 0.5f);
        halfExtents = new Vector3(biteWidth * 0.5f, biteHeight * 0.5f, biteRange * 0.5f);
    }

    private PlayerHealth FindPlayerInBiteBox()
    {
        Vector3 center;
        Vector3 halfExtents;
        Quaternion rotation;
        GetBiteBox(out center, out halfExtents, out rotation);

        return FindPlayerInBox(center, halfExtents, rotation);
    }

    // Returns the player's health if the player's collider touches the box.
    private PlayerHealth FindPlayerInBox(Vector3 center, Vector3 halfExtents, Quaternion rotation)
    {
        Collider[] colliders = Physics.OverlapBox(
            center, halfExtents, rotation, ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider c in colliders)
        {
            PlayerHealth health = c.GetComponentInParent<PlayerHealth>();

            if (health != null)
                return health;
        }

        return null;
    }

    // ------------------------------------------------------------------
    // Red flash
    // ------------------------------------------------------------------

    private void CacheMaterials()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            // Reading .materials gives this piranha its own copies.
            foreach (Material m in r.materials)
            {
                string property = null;

                if (m.HasProperty("_BaseColor"))
                    property = "_BaseColor";
                else if (m.HasProperty("_Color"))
                    property = "_Color";

                if (property == null)
                    continue;

                bodyMaterials.Add(m);
                colorProperties.Add(property);
                originalColors.Add(m.GetColor(property));
            }
        }
    }

    private void SetFlash(bool red)
    {
        for (int i = 0; i < bodyMaterials.Count; i++)
        {
            if (bodyMaterials[i] == null)
                continue;

            bodyMaterials[i].SetColor(
                colorProperties[i], red ? flashColor : originalColors[i]);
        }
    }

    // ------------------------------------------------------------------
    // Red bite box (visual only)
    // ------------------------------------------------------------------

    private GameObject CreateBiteBoxVisual(Vector3 center, Vector3 size, Quaternion rotation)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "Bite Box Visual";

        // Visual only: it must never block or hit anything.
        Collider boxCollider = box.GetComponent<Collider>();
        if (boxCollider != null)
            Destroy(boxCollider);

        box.transform.SetPositionAndRotation(center, rotation);
        box.transform.localScale = size;

        Renderer boxRenderer = box.GetComponent<Renderer>();
        boxRenderer.material = CreateColoredMaterial(new Color(1f, 0f, 0f, 0.3f));
        boxRenderer.shadowCastingMode = ShadowCastingMode.Off;
        boxRenderer.receiveShadows = false;

        return box;
    }

    private void SetBoxColor(GameObject box, Color color)
    {
        Renderer boxRenderer = box.GetComponent<Renderer>();

        if (boxRenderer == null)
            return;

        Material mat = boxRenderer.material;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
    }

    private Material CreateColoredMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        // Make the URP Unlit material see-through.
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        return mat;
    }

    // ------------------------------------------------------------------
    // Finding the player
    // ------------------------------------------------------------------

    void CariPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        // Cadangan kalau Player belum diberi tag "Player".
        if (playerObj == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
                playerObj = movement.gameObject;
        }

        if (playerObj != null)
            SetTarget(playerObj.transform);
    }

    // ------------------------------------------------------------------
    // Cleanup and editor preview
    // ------------------------------------------------------------------

    void OnDestroy()
    {
        if (biteBoxVisual != null)
            Destroy(biteBoxVisual);

        foreach (Material m in bodyMaterials)
        {
            if (m != null)
                Destroy(m);
        }
    }

    // Select the piranha to see its bite box in the Scene view while tuning.
    void OnDrawGizmosSelected()
    {
        Vector3 center;
        Vector3 halfExtents;
        Quaternion rotation;
        GetBiteBox(out center, out halfExtents, out rotation);

        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
    }
}