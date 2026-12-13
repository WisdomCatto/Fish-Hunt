using System;
using UnityEngine;

/// <summary>
/// Put this on the Player. Holds 2 items and lets the player switch between
/// them with the 1 / 2 keys or the mouse wheel. The slot bar is drawn at the
/// bottom of the screen by this script (no Canvas needed).
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public const int SlotCount = 2;

    [Header("Slots")]
    [Tooltip("The two inventory slots. You can drag items in here to test.")]
    [SerializeField] private ItemData[] slots = new ItemData[SlotCount];

    [Tooltip("Which slot is selected at the start (0 = first, 1 = second).")]
    [SerializeField] private int selectedSlot = 0;

    [Header("Scene Changes")]
    [Tooltip("Take the items the player was carrying in the previous scene. " +
             "Tick this in scenes the player ARRIVES in (like the dungeon). " +
             "Untick it in the scene where a new run STARTS (like the boat): it " +
             "then begins with its own slots and forgets old items.")]
    public bool loadCarriedItems = true;

    [Header("Controls")]
    public KeyCode slot1Key = KeyCode.Alpha1;
    public KeyCode slot2Key = KeyCode.Alpha2;

    [Tooltip("Scroll the mouse wheel to switch between the slots.")]
    public bool useScrollWheel = true;

    [Header("Display (bottom of the screen)")]
    public bool showInventory = true;
    public float slotSize = 80f;
    public float slotGap = 12f;
    public float bottomMargin = 30f;

    /// <summary>Raised whenever the selected slot or its item changes.</summary>
    public event Action<ItemData> SelectedItemChanged;

    private GUIStyle nameStyle;
    private GUIStyle numberStyle;

    // The inventory is copied here every time it changes. Statics survive
    // loading another scene, so the next scene's inventory can pick it up.
    private static ItemData[] carriedSlots;
    private static int carriedSelectedSlot;

    // Starts every play session with nothing carried over.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCarried()
    {
        carriedSlots = null;
        carriedSelectedSlot = 0;
    }

    /// <summary>
    /// Forgets everything carried between scenes. Called when a new run starts
    /// (for example from the game over screen).
    /// </summary>
    public static void ClearCarried()
    {
        carriedSlots = null;
        carriedSelectedSlot = 0;
    }

    public int SelectedSlot
    {
        get { return selectedSlot; }
    }

    public ItemData SelectedItem
    {
        get { return slots[selectedSlot]; }
    }

    /// <summary>True if at least one slot is empty.</summary>
    public bool HasFreeSlot
    {
        get
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i] == null)
                    return true;
            }

            return false;
        }
    }

    public ItemData GetItem(int index)
    {
        if (index < 0 || index >= SlotCount)
            return null;

        return slots[index];
    }

    private void Awake()
    {
        if (slots == null || slots.Length != SlotCount)
            Array.Resize(ref slots, SlotCount);

        selectedSlot = Mathf.Clamp(selectedSlot, 0, SlotCount - 1);

        if (loadCarriedItems)
        {
            // Arriving from another scene: take over what was carried.
            if (carriedSlots != null && carriedSlots.Length == SlotCount)
            {
                slots = (ItemData[])carriedSlots.Clone();
                selectedSlot = Mathf.Clamp(carriedSelectedSlot, 0, SlotCount - 1);
            }
        }
        else
        {
            // A new run starts here: forget anything carried from before.
            carriedSlots = null;
        }

        SaveCarried();
    }

    // Remembers the current slots for the next scene.
    private void SaveCarried()
    {
        carriedSlots = (ItemData[])slots.Clone();
        carriedSelectedSlot = selectedSlot;
    }

    private void Update()
    {
        if (Input.GetKeyDown(slot1Key))
            SelectSlot(0);
        else if (Input.GetKeyDown(slot2Key))
            SelectSlot(1);

        if (useScrollWheel)
        {
            float scroll = Input.mouseScrollDelta.y;

            if (scroll > 0f)
                CycleSlot(-1);
            else if (scroll < 0f)
                CycleSlot(1);
        }
    }

    public void SelectSlot(int index)
    {
        index = Mathf.Clamp(index, 0, SlotCount - 1);

        if (index == selectedSlot)
            return;

        selectedSlot = index;
        SaveCarried();
        RaiseSelectedChanged();
    }

    public void CycleSlot(int direction)
    {
        int next = (selectedSlot + direction + SlotCount) % SlotCount;
        SelectSlot(next);
    }

    /// <summary>
    /// Puts an item in the first empty slot. Returns false if both are full.
    /// </summary>
    public bool TryAddItem(ItemData item)
    {
        if (item == null)
            return false;

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] != null)
                continue;

            slots[i] = item;
            SaveCarried();

            if (i == selectedSlot)
                RaiseSelectedChanged();

            return true;
        }

        return false;
    }

    /// <summary>
    /// Takes the selected item out of the inventory and returns it
    /// (null if the slot was empty). Use this for consumables or dropping.
    /// </summary>
    public ItemData RemoveSelectedItem()
    {
        ItemData removed = slots[selectedSlot];

        if (removed != null)
        {
            slots[selectedSlot] = null;
            SaveCarried();
            RaiseSelectedChanged();
        }

        return removed;
    }

    /// <summary>
    /// Puts a new item into the selected slot and returns the item that was
    /// there (null if the slot was empty). Used to swap with a pickup.
    /// </summary>
    public ItemData ReplaceSelectedItem(ItemData newItem)
    {
        ItemData previous = slots[selectedSlot];
        slots[selectedSlot] = newItem;
        SaveCarried();
        RaiseSelectedChanged();
        return previous;
    }

    private void RaiseSelectedChanged()
    {
        if (SelectedItemChanged != null)
            SelectedItemChanged(SelectedItem);
    }

    // ------------------------------------------------------------------
    // On-screen slot bar
    // ------------------------------------------------------------------

    private void OnGUI()
    {
        if (!showInventory)
            return;

        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label);
            nameStyle.alignment = TextAnchor.MiddleCenter;
            nameStyle.fontSize = 14;
            nameStyle.fontStyle = FontStyle.Bold;
            nameStyle.wordWrap = true;
            nameStyle.normal.textColor = Color.white;

            numberStyle = new GUIStyle(GUI.skin.label);
            numberStyle.fontSize = 14;
            numberStyle.fontStyle = FontStyle.Bold;
            numberStyle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        }

        float totalWidth = SlotCount * slotSize + (SlotCount - 1) * slotGap;
        float startX = (Screen.width - totalWidth) * 0.5f;
        float y = Screen.height - slotSize - bottomMargin;

        for (int i = 0; i < SlotCount; i++)
        {
            Rect rect = new Rect(startX + i * (slotSize + slotGap), y, slotSize, slotSize);
            bool selected = (i == selectedSlot);

            // Border: bright yellow for the selected slot, grey for the other.
            float border = selected ? 4f : 2f;
            GUI.color = selected ? new Color(1f, 0.85f, 0.2f, 1f)
                                 : new Color(0.6f, 0.6f, 0.6f, 1f);
            GUI.DrawTexture(
                new Rect(rect.x - border, rect.y - border,
                         rect.width + border * 2f, rect.height + border * 2f),
                Texture2D.whiteTexture);

            // Slot background.
            GUI.color = selected ? new Color(0.15f, 0.15f, 0.15f, 0.9f)
                                 : new Color(0.1f, 0.1f, 0.1f, 0.75f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            DrawItem(rect, slots[i]);

            // Slot number in the corner.
            GUI.Label(new Rect(rect.x + 5f, rect.y + 2f, 30f, 22f),
                (i + 1).ToString(), numberStyle);
        }

        GUI.color = Color.white;
    }

    private void DrawItem(Rect rect, ItemData item)
    {
        if (item == null)
            return;

        Rect inner = new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f);

        if (item.icon != null)
        {
            // Draw only the sprite's part of its texture.
            Texture2D texture = item.icon.texture;
            Rect source = item.icon.textureRect;
            Rect uv = new Rect(
                source.x / texture.width,
                source.y / texture.height,
                source.width / texture.width,
                source.height / texture.height);

            GUI.DrawTextureWithTexCoords(inner, texture, uv);
        }
        else
        {
            GUI.Label(inner, item.itemName, nameStyle);
        }
    }
}