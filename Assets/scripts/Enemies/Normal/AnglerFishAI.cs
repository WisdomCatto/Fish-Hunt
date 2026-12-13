using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Angler fish behaviour.
///  1. Keeps its distance from the player (retreats when too close, approaches when too far).
///  2. Always shows an aim laser from its muzzle toward the player.
///  3. When it can shoot, it stops, locks its aim, flashes red and the laser
///     turns bright. After "Wind Up Time" it fires a projectile that visibly
///     travels in a straight line. The player can dodge by leaving the laser.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class AnglerFishAI : MonoBehaviour
{
    [Header("Jarak & Pergerakan")]
    public float moveSpeed = 3.5f;
    public float preferredDistance = 7f;  // Jarak ideal menembak
    public float retreatDistance = 4f;    // Jarak batas untuk mundur menjauh

    [Header("Serangan Projectile")]
    [Tooltip("Optional. If empty, a small glowing ball is created. " +
             "Any old projectile script on the prefab is disabled automatically.")]
    public GameObject projectilePrefab;
    public Transform firePoint;           // Opsional: titik moncong tembakan
    public float fireCooldown = 2f;
    public int projectileDamage = 10;
    public float projectileSpeed = 12f;
    public float projectileRange = 20f;
    public float projectileRadius = 0.25f;
    [Tooltip("Projectile disappears when it hits scenery.")]
    public bool projectileStopsOnWalls = true;

    [Header("Peringatan sebelum menembak")]
    public float windUpTime = 0.6f;
    public float flashInterval = 0.08f;
    public Color flashColor = Color.red;

    [Header("Laser bidik")]
    public bool showLaser = true;
    public float laserLength = 20f;
    public float laserWidth = 0.08f;
    public Color laserIdleColor = new Color(1f, 0f, 0f, 0.3f);
    public Color laserChargeColor = new Color(1f, 0.2f, 0.2f, 1f);

    private Transform player;
    private Rigidbody rb;
    private float nextFireTime;

    private bool isFiring;
    private Vector3 lockedAim;

    private LineRenderer laser;
    private Material laserMaterial;

    private readonly List<Material> bodyMaterials = new List<Material>();
    private readonly List<string> colorProperties = new List<string>();
    private readonly List<Color> originalColors = new List<Color>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        CacheMaterials();
        CreateLaser();
        CariPlayer();
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            CariPlayer();
            return;
        }

        // Stand still while charging a shot.
        if (isFiring)
            return;

        Vector3 targetPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        float distance = Vector3.Distance(transform.position, targetPos);

        // Selalu menghadap ke arah pemain
        transform.LookAt(targetPos);

        if (distance < retreatDistance)
        {
            Vector3 awayDirection = (transform.position - targetPos).normalized;
            rb.MovePosition(transform.position + awayDirection * moveSpeed * Time.fixedDeltaTime);
        }
        else if (distance > preferredDistance)
        {
            Vector3 towardDirection = (targetPos - transform.position).normalized;
            rb.MovePosition(transform.position + towardDirection * moveSpeed * Time.fixedDeltaTime);
        }

        if (Time.time >= nextFireTime && distance <= preferredDistance + 2f)
            StartCoroutine(FireRoutine());
    }

    // The laser is drawn every frame so it stays smooth.
    void LateUpdate()
    {
        UpdateLaser();
    }

    // ------------------------------------------------------------------
    // Firing
    // ------------------------------------------------------------------

    private IEnumerator FireRoutine()
    {
        isFiring = true;
        nextFireTime = Time.time + fireCooldown + windUpTime;

        // Lock the aim now: the fish doesn't turn while charging, so the player can dodge.
        lockedAim = GetAimDirection();

        float timer = 0f;
        float interval = Mathf.Max(0.01f, flashInterval);

        while (timer < windUpTime)
        {
            SetFlash(((int)(timer / interval)) % 2 == 0);
            timer += Time.deltaTime;
            yield return null;
        }

        SetFlash(true);
        ShootProjectile(lockedAim);

        yield return new WaitForSeconds(0.15f);

        SetFlash(false);
        isFiring = false;
    }

    private Vector3 GetMuzzle()
    {
        return firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1.2f;
    }

    // Flat direction from the muzzle to the player.
    private Vector3 GetAimDirection()
    {
        if (player == null)
            return transform.forward;

        Vector3 muzzle = GetMuzzle();
        Vector3 dir = new Vector3(player.position.x, muzzle.y, player.position.z) - muzzle;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            return transform.forward;

        return dir.normalized;
    }

    private void ShootProjectile(Vector3 direction)
    {
        Vector3 spawnPos = GetMuzzle();
        GameObject obj;

        if (projectilePrefab != null)
        {
            obj = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(direction, Vector3.up));

            // The new script does all the moving, so remove anything that could
            // fight with it: old projectile scripts, rigidbodies, colliders.
            foreach (MonoBehaviour mb in obj.GetComponentsInChildren<MonoBehaviour>())
            {
                if (!(mb is AnglerProjectile))
                    mb.enabled = false;
            }

            foreach (Rigidbody r in obj.GetComponentsInChildren<Rigidbody>())
                Destroy(r);

            foreach (Collider c in obj.GetComponentsInChildren<Collider>())
                Destroy(c);
        }
        else
        {
            obj = CreateDefaultProjectile(spawnPos);
        }

        AnglerProjectile projectile = obj.GetComponent<AnglerProjectile>();
        if (projectile == null)
            projectile = obj.AddComponent<AnglerProjectile>();

        projectile.Launch(direction, projectileSpeed, projectileRange, projectileDamage,
                          projectileRadius, projectileStopsOnWalls, transform);
    }

    private GameObject CreateDefaultProjectile(Vector3 position)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Angler Projectile";
        ball.transform.position = position;
        ball.transform.localScale = Vector3.one * 0.4f;

        Collider c = ball.GetComponent<Collider>();
        if (c != null)
            Destroy(c);

        Renderer r = ball.GetComponent<Renderer>();
        r.material = CreateColoredMaterial(new Color(1f, 0.4f, 0.1f, 1f));
        r.shadowCastingMode = ShadowCastingMode.Off;

        return ball;
    }

    // ------------------------------------------------------------------
    // Laser
    // ------------------------------------------------------------------

    private void CreateLaser()
    {
        if (!showLaser)
            return;

        GameObject laserObj = new GameObject("Aim Laser");
        laserObj.transform.SetParent(transform, false);

        laser = laserObj.AddComponent<LineRenderer>();
        laser.useWorldSpace = true;
        laser.positionCount = 2;
        laser.shadowCastingMode = ShadowCastingMode.Off;
        laser.receiveShadows = false;

        laserMaterial = CreateColoredMaterial(laserIdleColor);
        laser.material = laserMaterial;
    }

    private void UpdateLaser()
    {
        if (laser == null)
            return;

        bool visible = player != null;
        laser.enabled = visible;

        if (!visible)
            return;

        Vector3 muzzle = GetMuzzle();
        Vector3 aim = isFiring ? lockedAim : GetAimDirection();

        laser.SetPosition(0, muzzle);
        laser.SetPosition(1, muzzle + aim * laserLength);

        // Faint while idle, bright and blinking while charging.
        Color c = laserIdleColor;
        float width = laserWidth;

        if (isFiring)
        {
            bool blink = ((int)(Time.time / Mathf.Max(0.01f, flashInterval))) % 2 == 0;
            c = blink ? laserChargeColor : laserIdleColor;
            width = laserWidth * 1.8f;
        }

        laser.startWidth = width;
        laser.endWidth = width;

        if (laserMaterial.HasProperty("_BaseColor"))
            laserMaterial.SetColor("_BaseColor", c);
        else if (laserMaterial.HasProperty("_Color"))
            laserMaterial.SetColor("_Color", c);
    }

    // ------------------------------------------------------------------
    // Red flash (same approach as the piranha)
    // ------------------------------------------------------------------

    private void CacheMaterials()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is LineRenderer)
                continue;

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

            bodyMaterials[i].SetColor(colorProperties[i], red ? flashColor : originalColors[i]);
        }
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
    // Finding the player / cleanup
    // ------------------------------------------------------------------

    void CariPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if (playerObj == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
                playerObj = movement.gameObject;
        }

        if (playerObj != null)
            player = playerObj.transform;
    }

    // Called by RoomEnemyTrigger on spawn, same as the piranha.
    public void SetTarget(Transform target)
    {
        player = target;
    }

    void OnDestroy()
    {
        if (laserMaterial != null)
            Destroy(laserMaterial);

        foreach (Material m in bodyMaterials)
        {
            if (m != null)
                Destroy(m);
        }
    }
}