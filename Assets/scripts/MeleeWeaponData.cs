using UnityEngine;

/// <summary>
/// Template for melee weapons (knives, clubs, fists...).
/// Create one with right-click > Create > Fish Hunt > Items > Melee Weapon.
/// A melee weapon has damage and attack speed. Its hit area is a box around
/// the weapon's own mesh, so it needs no range value.
/// </summary>
[CreateAssetMenu(fileName = "NewMeleeWeapon", menuName = "Fish Hunt/Items/Melee Weapon")]
public class MeleeWeaponData : ItemData
{
    [Header("Melee Stats")]
    [Min(0)]
    public int damage = 10;

    [Tooltip("Attacks per second. 2 = two attacks every second.")]
    [Min(0.1f)]
    public float attackSpeed = 1f;

    [Header("Weapon Model")]
    [Tooltip("The weapon's 3D model. It is held in front of the player, and the " +
             "attack hit area is a box around its mesh. If empty, a default-size " +
             "box is used.")]
    public GameObject weaponPrefab;

    [Tooltip("Turns the model while it is held, in degrees. Use this when the " +
             "model doesn't point forward. Try 90, -90 or 180 on X, Y or Z.")]
    public Vector3 heldRotation = Vector3.zero;

    [Tooltip("Moves the model while it is held: X = right, Y = up, Z = forward. " +
             "Use it to center the model or slide it forward or back.")]
    public Vector3 heldOffset = Vector3.zero;

    /// <summary>Seconds to wait between two attacks.</summary>
    public float AttackCooldown
    {
        get { return 1f / Mathf.Max(0.1f, attackSpeed); }
    }

    public override ItemCategory Category
    {
        get { return ItemCategory.Melee; }
    }
}