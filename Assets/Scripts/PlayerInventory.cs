using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Inventory")]
    [SerializeField] private int maxSlots = 6;
    [SerializeField] private List<OpticalComponentType> initialLevelSlots = new List<OpticalComponentType>();

    private readonly List<OpticalComponentType> slotTypes = new List<OpticalComponentType>();
    private readonly Dictionary<OpticalComponentType, int> itemCounts = new Dictionary<OpticalComponentType, int>();
    private int selectedSlot;

    public int SelectedSlot => selectedSlot;
    public int ActiveSlotCount => slotTypes.Count;
    public int MaxSlots => maxSlots;
    public bool HasSelectedItem => selectedSlot >= 0 && selectedSlot < slotTypes.Count;

    public OpticalComponentType SelectedItem =>
        HasSelectedItem ? slotTypes[selectedSlot] : OpticalComponentType.FlatMirror;

    private void Awake()
    {
        for (int i = 0; i < initialLevelSlots.Count; i++)
            RegisterLevelComponentType(initialLevelSlots[i]);
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            return;

        HandleSlotSelection();
    }

    public void RegisterLevelComponentType(OpticalComponentType type)
    {
        if (!initialLevelSlots.Contains(type) && initialLevelSlots.Count < maxSlots)
            initialLevelSlots.Add(type);

        if (!slotTypes.Contains(type) && slotTypes.Count < maxSlots)
        {
            slotTypes.Add(type);
            if (!itemCounts.ContainsKey(type))
                itemCounts[type] = 0;
        }
    }

    public void AddItem(OpticalComponentType item, int amount = 1)
    {
        if (amount <= 0)
            return;

        if (!slotTypes.Contains(item))
        {
            if (slotTypes.Count >= maxSlots)
                return;
            slotTypes.Add(item);
        }

        if (!itemCounts.ContainsKey(item))
            itemCounts[item] = 0;

        itemCounts[item] += amount;

        // Auto-select newly collected slot if current slot is empty.
        if (!HasSelectedItem || GetItemCount(SelectedItem) <= 0)
            selectedSlot = slotTypes.IndexOf(item);
    }

    public bool RemoveItem(OpticalComponentType item, int amount = 1)
    {
        if (amount <= 0 || !itemCounts.ContainsKey(item) || itemCounts[item] < amount)
            return false;

        itemCounts[item] -= amount;
        return true;
    }

    public int GetItemCount(OpticalComponentType item)
    {
        return itemCounts.TryGetValue(item, out int count) ? count : 0;
    }

    public OpticalComponentType? GetSlotType(int index)
    {
        if (index < 0 || index >= slotTypes.Count)
            return null;
        return slotTypes[index];
    }

    public void SelectSlot(int index)
    {
        if (slotTypes.Count == 0 || index < 0 || index >= slotTypes.Count)
            return;

        selectedSlot = index;
    }

    private void HandleSlotSelection()
    {
        if (slotTypes.Count == 0)
            return;

        for (int i = 0; i < Mathf.Min(maxSlots, 9); i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) && i < slotTypes.Count)
                SelectSlot(i);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f)
            SelectSlot((selectedSlot + slotTypes.Count - 1) % slotTypes.Count);
        else if (scroll < 0f)
            SelectSlot((selectedSlot + 1) % slotTypes.Count);
    }
}
