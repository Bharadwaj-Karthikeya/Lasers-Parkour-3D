using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private UnityEngine.UI.Image[] slotBackgrounds;
    [SerializeField] private UnityEngine.UI.Image[] slotAccentBars;
    [SerializeField] private TMP_Text[] slotTexts;

    [Header("Appearance")]
    [SerializeField] private Color normalColor = new Color(0.25f, 0.25f, 0.25f, 0.85f);
    [SerializeField] private Color selectedColor = new Color(0.20f, 0.65f, 0.28f, 0.95f);
    [SerializeField] private Color emptyColor = new Color(0.15f, 0.15f, 0.15f, 0.70f);

    public void Bind(
        PlayerInventory targetInventory,
        UnityEngine.UI.Image[] backgrounds,
        UnityEngine.UI.Image[] accents,
        TMP_Text[] texts)
    {
        inventory = targetInventory;
        slotBackgrounds = backgrounds;
        slotAccentBars = accents;
        slotTexts = texts;
    }

    private void Update()
    {
        if (inventory == null || slotBackgrounds == null || slotTexts == null)
            return;

        UpdateHotbar();
    }

    private void UpdateHotbar()
    {
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (slotBackgrounds[i] == null || slotTexts[i] == null)
                continue;

            OpticalComponentType? slotItem = inventory.GetSlotType(i);
            if (!slotItem.HasValue)
            {
                slotBackgrounds[i].gameObject.SetActive(false);
                continue;
            }

            slotBackgrounds[i].gameObject.SetActive(true);
            OpticalComponentType item = slotItem.Value;
            int count = inventory.GetItemCount(item);
            bool selected = inventory.SelectedSlot == i;

            if (selected)
                slotBackgrounds[i].color = selectedColor;
            else if (count <= 0)
                slotBackgrounds[i].color = emptyColor;
            else
                slotBackgrounds[i].color = normalColor;

            if (slotAccentBars != null && i < slotAccentBars.Length && slotAccentBars[i] != null)
            {
                Color accent = Palette.GetComponentBadgeColor(item);
                if (!selected && count <= 0) accent.a = 0.35f;
                slotAccentBars[i].color = accent;
            }

            slotTexts[i].color = count > 0 || selected ? Palette.TextPrimary : Palette.TextSecondary;
            slotTexts[i].text = $"[{i + 1}] {item.GetShortLabel()}\n×{count}";
        }
    }
}