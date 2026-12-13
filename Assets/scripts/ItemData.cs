using UnityEngine;

public enum ItemCategory
{
    Other,
    Ranged,
    Melee,
    Utility
}

/// <summary>
/// Base for everything the player can carry: a name, an icon and a
/// description. The weapon and utility templates (RangedWeaponData,
/// MeleeWeaponData, UtilityItemData) all build on this.
/// This class on its own is a plain "Basic Item" with no effect.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Fish Hunt/Items/Basic Item")]
public class ItemData : ScriptableObject
{
    public string itemName = "New Item";

    [Tooltip("Shown in the inventory slot. If empty, the name is shown instead. " +
             "The image must be imported as Sprite (2D and UI).")]
    public Sprite icon;

    [TextArea]
    public string description;

    /// <summary>Which kind of item this is. Subclasses override it.</summary>
    public virtual ItemCategory Category
    {
        get { return ItemCategory.Other; }
    }
}