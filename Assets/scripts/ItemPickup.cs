using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this on an object in the world (with a Collider set as a trigger; the
/// trigger's size is how close the player must stand).
/// While the player is inside it, a prompt appears, and pressing E (the
/// interact key) picks the item up into a free slot. If both slots are full,
/// E swaps the item in the selected slot with this one: the old item stays
/// here and can be swapped back.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour
{
    public ItemData item;

    public KeyCode interactKey = KeyCode.E;

    [Tooltip("When both slots are full, E swaps the selected slot's item with " +
             "this pickup instead of doing nothing.")]
    public bool allowSwap = true;

    [Tooltip("Remove this object from the world after a normal pickup " +
             "(not after a swap).")]
    public bool destroyOnPickup = true;

    [Header("Pickup Zone")]
    [Tooltip("Automatically size the trigger zone to fit the item's mesh, plus " +
             "the padding below. Works with a Box or Sphere Collider.")]
    public bool fitZoneToMesh = true;

    [Tooltip("How much bigger than the mesh the zone is, in units, on every " +
             "side. This is how much closer than touching the player can be " +
             "and still interact.")]
    public float zonePadding = 0.75f;

    // Pickups the player is currently standing in. Only the closest one reacts
    // to E and shows its prompt, so overlapping pickups don't clash.
    private static readonly List<ItemPickup> inRange = new List<ItemPickup>();

    private PlayerInventory inventory;
    private int contacts;
    private GUIStyle promptStyle;

    // Runs when the component is first added: make the collider a trigger.
    // (Use a Box or Sphere Collider. A concave Mesh Collider can't be a trigger.)
    private void Reset()
    {
        Collider col = GetComponent<Collider>();

        MeshCollider mesh = col as MeshCollider;
        if (mesh != null && !mesh.convex)
            return;

        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerInventory found = other.GetComponentInParent<PlayerInventory>();
        if (found == null)
            return;

        inventory = found;

        // The player can have several colliders, so count the contacts.
        contacts++;

        if (!inRange.Contains(this))
            inRange.Add(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerInventory>() == null)
            return;

        contacts = Mathf.Max(0, contacts - 1);

        if (contacts == 0)
            LeaveRange();
    }

    // Also runs when the object is destroyed or disabled.
    private void OnDisable()
    {
        contacts = 0;
        LeaveRange();
    }

    private void LeaveRange()
    {
        inRange.Remove(this);
        inventory = null;
    }

    private void Update()
    {
        if (inventory == null || !IsClosestInRange())
            return;

        if (Input.GetKeyDown(interactKey))
            Interact();
    }

    private bool IsClosestInRange()
    {
        Vector3 playerPosition = inventory.transform.position;

        ItemPickup closest = null;
        float bestDistance = float.MaxValue;

        foreach (ItemPickup pickup in inRange)
        {
            float distance = (pickup.transform.position - playerPosition).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                closest = pickup;
            }
        }

        return closest == this;
    }

    private void Interact()
    {
        if (item == null)
            return;

        // Free slot: a normal pickup.
        if (inventory.TryAddItem(item))
        {
            Debug.Log("Picked up: " + item.itemName);

            if (destroyOnPickup)
                Destroy(gameObject);

            return;
        }

        if (!allowSwap)
        {
            Debug.Log("Inventory is full.");
            return;
        }

        // Both slots full: swap with the selected slot. The old item now
        // sits in this pickup, so it can be taken back later.
        ItemData previous = inventory.ReplaceSelectedItem(item);

        Debug.Log("Swapped " + (previous != null ? previous.itemName : "nothing") +
                  " for " + item.itemName + ".");

        item = previous;
    }

    // "Press E ..." prompt above the slot bar.
    private void OnGUI()
    {
        if (inventory == null || item == null || !IsClosestInRange())
            return;

        string text;

        if (inventory.HasFreeSlot)
        {
            text = "Press " + interactKey + " to pick up " + item.itemName;
        }
        else if (allowSwap && inventory.SelectedItem != null)
        {
            text = "Press " + interactKey + " to swap " +
                   inventory.SelectedItem.itemName + " for " + item.itemName;
        }
        else
        {
            text = "Inventory full";
        }

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.label);
            promptStyle.alignment = TextAnchor.MiddleCenter;
            promptStyle.fontSize = 22;
            promptStyle.fontStyle = FontStyle.Bold;
        }

        Rect rect = new Rect(0f, Screen.height - 170f, Screen.width, 40f);

        // Dark shadow, then white text.
        promptStyle.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height),
            text, promptStyle);

        promptStyle.normal.textColor = Color.white;
        GUI.Label(rect, text, promptStyle);
    }
}