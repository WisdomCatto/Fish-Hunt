using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The weapon selected in the PlayerInventory is held in front of the player,
/// pointing at the mouse. Holding the left mouse button attacks at the weapon's
/// attack speed.
///   Melee weapon:  hits everything inside a box around the weapon's mesh
///                  (plus a small padding).
///   Ranged weapon: fires a projectile toward the mouse, using the weapon's
///                  damage and pierce.
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("Weapon")]
    [Tooltip("Used when no melee weapon is selected (empty slot, or no inventory). " +
             "If left empty, a basic one is created: 20 damage, 2 attacks/second.")]
    public MeleeWeaponData defaultWeapon;

    [Tooltip("Where the weapon is held. Created automatically if left empty.")]
    public Transform weaponHolder;

    [Tooltip("How far in front of the player the weapon is held.")]
    public float holdDistance = 1.2f;

    [Header("Hitbox")]
    [Tooltip("How much bigger than the weapon mesh the hit box is, on every side.")]
    public float hitboxPadding = 0.25f;

    [Tooltip("Hit box size used when the weapon has no model (width, height, length).")]
    public Vector3 fallbackHitboxSize = new Vector3(1.2f, 1f, 1.8f);

    [Tooltip("Show a see-through red box for a moment on each attack.")]
    public bool showHitbox = true;

    public float hitboxDuration = 0.2f;

    [Tooltip("Layers that can be hit. If left on Nothing, the 'Enemy' layer is used.")]
    public LayerMask enemyLayers;

    [Header("Debug")]
    public bool debugLog = true;

    private PlayerInventory inventory;
    private Camera cam;
    private Vector3 aimDirection = Vector3.forward;

    private ItemData currentWeapon;
    private MeleeWeaponData currentMelee;
    private RangedWeaponData currentRanged;
    private GameObject weaponModel;
    private Bounds localHitbox;   // the weapon's box, in the holder's own space
    private float nextAttackTime;

    // Runs when the component is first added: pre-select the Enemy layer.
    private void Reset()
    {
        enemyLayers = LayerMask.GetMask("Enemy");
    }

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();

        // An unset mask means "Nothing", which would hit nothing at all.
        if (enemyLayers.value == 0)
            enemyLayers = LayerMask.GetMask("Enemy");

        if (defaultWeapon == null)
        {
            defaultWeapon = ScriptableObject.CreateInstance<MeleeWeaponData>();
            defaultWeapon.itemName = "Basic Weapon";
            defaultWeapon.damage = 20;
            defaultWeapon.attackSpeed = 2f;
        }

        if (weaponHolder == null)
        {
            GameObject holder = new GameObject("Weapon Holder");
            holder.transform.SetParent(transform, false);
            weaponHolder = holder.transform;
        }
    }

    private void Update()
    {
        UpdateAim();

        // The holder sits in front of the player, pointing where the mouse is.
        weaponHolder.position = transform.position + aimDirection * holdDistance;
        weaponHolder.rotation = Quaternion.LookRotation(aimDirection, Vector3.up);

        // Show the weapon that is currently equipped.
        ItemData wanted = ResolveWeapon();
        if (wanted != currentWeapon)
            ShowWeapon(wanted);

        // Hold the left mouse button to keep attacking at the weapon's speed.
        if (Input.GetButton("Fire1"))
            TryAttack();
    }

    // ------------------------------------------------------------------
    // Weapon selection
    // ------------------------------------------------------------------

    // Selected melee or ranged weapon -> that weapon.
    // Empty slot or no inventory -> the default weapon.
    // Selected item that isn't a weapon -> null (nothing to use).
    private ItemData ResolveWeapon()
    {
        if (inventory != null)
        {
            ItemData selected = inventory.SelectedItem;

            if (selected != null)
            {
                if (selected is MeleeWeaponData || selected is RangedWeaponData)
                    return selected;

                return null;
            }
        }

        return defaultWeapon;
    }

    private void ShowWeapon(ItemData weapon)
    {
        if (weaponModel != null)
        {
            Destroy(weaponModel);
            weaponModel = null;
        }

        currentWeapon = weapon;
        currentMelee = weapon as MeleeWeaponData;
        currentRanged = weapon as RangedWeaponData;

        if (weapon == null)
            return;

        // Default: a box of the fallback size, centered on the holder.
        localHitbox = new Bounds(Vector3.zero, fallbackHitboxSize);

        GameObject modelPrefab = null;
        Vector3 heldRotation = Vector3.zero;
        Vector3 heldOffset = Vector3.zero;

        if (currentMelee != null)
        {
            modelPrefab = currentMelee.weaponPrefab;
            heldRotation = currentMelee.heldRotation;
            heldOffset = currentMelee.heldOffset;
        }
        else if (currentRanged != null)
        {
            modelPrefab = currentRanged.weaponPrefab;
            heldRotation = currentRanged.heldRotation;
            heldOffset = currentRanged.heldOffset;
        }

        if (modelPrefab == null)
            return;

        weaponModel = Instantiate(modelPrefab, weaponHolder);
        // Keep the rotation the prefab itself has (for example the 90 degrees
        // on X that models exported from Blender often carry), and add the
        // weapon's Held Rotation on top of it.
        Quaternion prefabRotation = weaponModel.transform.localRotation;
        weaponModel.transform.localPosition = heldOffset;
        weaponModel.transform.localRotation = Quaternion.Euler(heldRotation) * prefabRotation;

        // The model is only for looks: remove anything that could push the
        // player around.
        foreach (Collider c in weaponModel.GetComponentsInChildren<Collider>())
            Destroy(c);

        foreach (Rigidbody r in weaponModel.GetComponentsInChildren<Rigidbody>())
            Destroy(r);

        // Fit the hit box to the weapon's mesh. Every corner of every mesh is
        // converted into the holder's space, so the box turns with the weapon.
        bool found = false;
        Bounds fitted = new Bounds();

        foreach (MeshFilter filter in weaponModel.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null)
                continue;

            Bounds meshBounds = filter.sharedMesh.bounds;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = meshBounds.center + Vector3.Scale(
                    meshBounds.extents,
                    new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f));

                Vector3 inHolder = weaponHolder.InverseTransformPoint(
                    filter.transform.TransformPoint(corner));

                if (!found)
                {
                    fitted = new Bounds(inHolder, Vector3.zero);
                    found = true;
                }
                else
                {
                    fitted.Encapsulate(inHolder);
                }
            }
        }

        if (found)
            localHitbox = fitted;
    }

    // ------------------------------------------------------------------
    // Aiming
    // ------------------------------------------------------------------

    // Points the weapon at the mouse, on the flat ground at the player's height.
    private void UpdateAim()
    {
        if (cam == null)
            cam = Camera.main;

        if (cam == null)
            return;

        Plane ground = new Plane(Vector3.up, transform.position);
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        float distance;
        if (!ground.Raycast(ray, out distance))
            return;

        Vector3 toMouse = ray.GetPoint(distance) - transform.position;
        toMouse.y = 0f;

        // Keep the last direction if the mouse is right on top of the player.
        if (toMouse.sqrMagnitude > 0.01f)
            aimDirection = toMouse.normalized;
    }

    // ------------------------------------------------------------------
    // Attacking
    // ------------------------------------------------------------------

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        if (currentWeapon == null)
        {
            // The selected item isn't a weapon.
            nextAttackTime = Time.time + 0.5f;

            if (debugLog)
                Debug.Log("The selected item isn't a weapon, so nothing was used. " +
                    "(Utility items aren't wired up yet.)");

            return;
        }

        if (currentMelee != null)
        {
            nextAttackTime = Time.time + currentMelee.AttackCooldown;
            MeleeAttack();
        }
        else if (currentRanged != null)
        {
            nextAttackTime = Time.time + currentRanged.AttackCooldown;
            RangedAttack();
        }
    }

    // ------------------------------------------------------------------
    // Melee: a box around the weapon's mesh
    // ------------------------------------------------------------------

    private void MeleeAttack()
    {
        Vector3 center;
        Vector3 halfExtents;
        Quaternion rotation;
        GetHitbox(out center, out halfExtents, out rotation);

        if (showHitbox)
            ShowHitbox(center, halfExtents * 2f, rotation);

        Collider[] hits = Physics.OverlapBox(center, halfExtents, rotation, enemyLayers);

        if (hits.Length == 0)
        {
            if (debugLog)
                ExplainMiss(center, halfExtents, rotation);

            return;
        }

        // One enemy can have several colliders, so only damage each enemy once.
        HashSet<EnemyStatus> alreadyHit = new HashSet<EnemyStatus>();

        foreach (Collider hit in hits)
        {
            EnemyStatus status = FindStatus(hit);

            if (status == null)
            {
                Debug.LogWarning(hit.name + " is on an enemy layer but has no " +
                    "EnemyStatus component.", hit);
                continue;
            }

            if (!alreadyHit.Add(status))
                continue;

            if (debugLog)
                Debug.Log("Hit: " + hit.name + " for " + currentMelee.damage + " damage.");

            status.TakeDamage(currentMelee.damage);
        }
    }

    // ------------------------------------------------------------------
    // Ranged: fire a projectile toward the mouse
    // ------------------------------------------------------------------

    private void RangedAttack()
    {
        // The projectile leaves from the front tip of the weapon.
        Vector3 muzzle = weaponHolder.TransformPoint(new Vector3(
            localHitbox.center.x, localHitbox.center.y, localHitbox.max.z));

        GameObject projectileObject;

        if (currentRanged.projectilePrefab != null)
        {
            projectileObject = Instantiate(
                currentRanged.projectilePrefab, muzzle,
                Quaternion.LookRotation(aimDirection, Vector3.up));
        }
        else
        {
            projectileObject = CreateDefaultProjectile(muzzle);
        }

        Projectile projectile = projectileObject.GetComponent<Projectile>();
        if (projectile == null)
            projectile = projectileObject.AddComponent<Projectile>();

        projectile.Launch(
            aimDirection,
            currentRanged.projectileSpeed,
            currentRanged.range,
            currentRanged.damage,
            currentRanged.pierceCount,
            enemyLayers,
            transform);

        if (debugLog)
            Debug.Log("Fired " + currentRanged.itemName + " (damage " +
                currentRanged.damage + ", pierce " + currentRanged.pierceCount + ").");
    }

    // A small yellow ball, used when the weapon has no Projectile Prefab.
    private GameObject CreateDefaultProjectile(Vector3 position)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Projectile";
        ball.transform.position = position;
        ball.transform.localScale = Vector3.one * 0.3f;

        Renderer ballRenderer = ball.GetComponent<Renderer>();
        ballRenderer.material = CreateColoredMaterial(new Color(1f, 0.85f, 0.1f, 1f));
        ballRenderer.shadowCastingMode = ShadowCastingMode.Off;

        return ball;
    }

    // The weapon's box in the world: its mesh box, a little bigger.
    private void GetHitbox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation)
    {
        center = weaponHolder.TransformPoint(localHitbox.center);
        halfExtents = localHitbox.extents + Vector3.one * hitboxPadding;
        rotation = weaponHolder.rotation;
    }

    // EnemyStatus may sit on the object with the collider, on a parent,
    // or on a child.
    private EnemyStatus FindStatus(Collider hit)
    {
        EnemyStatus status = hit.GetComponentInParent<EnemyStatus>();

        if (status == null)
            status = hit.GetComponentInChildren<EnemyStatus>();

        return status;
    }

    // Works out why nothing was hit: wrong layer, or no enemy in the box.
    private void ExplainMiss(Vector3 center, Vector3 halfExtents, Quaternion rotation)
    {
        bool enemyInBox = false;

        foreach (Collider c in Physics.OverlapBox(center, halfExtents, rotation))
        {
            if (FindStatus(c) == null)
                continue;

            enemyInBox = true;

            Debug.LogWarning("'" + c.name + "' is inside the hit box, but it is on " +
                "layer '" + LayerMask.LayerToName(c.gameObject.layer) + "', which " +
                "is not included in Enemy Layers on PlayerCombat. Add that layer.", c);
        }

        if (!enemyInBox)
            Debug.Log("Attack hit nothing: no enemy inside the weapon's hit box.");
    }

    // ------------------------------------------------------------------
    // Visual
    // ------------------------------------------------------------------

    // Spawns a see-through red box showing the area that was hit.
    private void ShowHitbox(Vector3 center, Vector3 size, Quaternion rotation)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "Attack Visual";

        // Visual only: remove the collider so it can never block or hit anything.
        Collider boxCollider = box.GetComponent<Collider>();
        if (boxCollider != null)
            Destroy(boxCollider);

        box.transform.SetPositionAndRotation(center, rotation);
        box.transform.localScale = size;

        Renderer boxRenderer = box.GetComponent<Renderer>();
        boxRenderer.material = CreateColoredMaterial(new Color(1f, 0f, 0f, 0.35f));
        boxRenderer.shadowCastingMode = ShadowCastingMode.Off;
        boxRenderer.receiveShadows = false;

        Destroy(box, hitboxDuration);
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

        // Make the URP Unlit material see-through (only if the color is).
        if (color.a < 1f && mat.HasProperty("_Surface"))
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

    // While playing, selecting the player shows the current hit box in the
    // Scene view, which helps with tuning the padding.
    private void OnDrawGizmosSelected()
    {
        if (weaponHolder == null || currentMelee == null)
            return;

        Vector3 center;
        Vector3 halfExtents;
        Quaternion rotation;
        GetHitbox(out center, out halfExtents, out rotation);

        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
    }
}