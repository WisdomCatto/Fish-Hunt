using UnityEngine;

/// <summary>
/// Template for ranged weapons (guns, harpoons, bows...).
/// Create one with right-click > Create > Fish Hunt > Items > Ranged Weapon.
/// </summary>
[CreateAssetMenu(fileName = "NewRangedWeapon", menuName = "Fish Hunt/Items/Ranged Weapon")]
public class RangedWeaponData : ItemData
{
    [Header("Ranged Stats")]
    [Min(0)]
    public int damage = 10;

    [Tooltip("Attacks per second: how fast the player can use this weapon. " +
             "2 = two shots every second.")]
    [Min(0.1f)]
    public float attackSpeed = 1f;

    [Tooltip("How many EXTRA enemies one projectile can pass through after its " +
             "first hit. 0 = it stops at the first enemy it hits.")]
    [Min(0)]
    public int pierceCount = 0;

    [Header("Weapon Model")]
    [Tooltip("The weapon's 3D model, held by the player.")]
    public GameObject weaponPrefab;

    [Tooltip("Turns the model while it is held, in degrees. Use this when the " +
             "model doesn't point forward. Try 90, -90 or 180 on X, Y or Z.")]
    public Vector3 heldRotation = Vector3.zero;

    [Tooltip("Moves the model while it is held: X = right, Y = up, Z = forward. " +
             "Use it to center the model or slide it forward or back.")]
    public Vector3 heldOffset = Vector3.zero;

    [Header("Projectile")]
    [Tooltip("The object that is fired.")]
    public GameObject projectilePrefab;

    public float projectileSpeed = 15f;

    [Tooltip("How far the projectile travels before it disappears.")]
    public float range = 12f;

    /// <summary>Seconds to wait between two shots.</summary>
    public float AttackCooldown
    {
        get { return 1f / Mathf.Max(0.1f, attackSpeed); }
    }

    public override ItemCategory Category
    {
        get { return ItemCategory.Ranged; }
    }
}