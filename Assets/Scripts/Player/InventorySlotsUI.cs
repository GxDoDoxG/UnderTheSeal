using UnityEngine;
using UnityEngine.UI;

public class InventorySlotsUI : MonoBehaviour
{
    public PlayerInventory inventory;

    [Header("3 格底框與內層色塊")]
    public Image[] slotBackgrounds = new Image[3];
    public Image[] slotIcons = new Image[3];

    [Header("外框顏色（選中會變色）")]
    public Color normalBorderColor = new Color(0f, 0f, 0f, 0.45f);
    public Color selectedBorderColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    [Header("道具顏色")]
    public Color blueDrinkColor = new Color(0.2f, 0.55f, 1f, 1f);
    public Color greenDrinkColor = new Color(0.2f, 0.9f, 0.35f, 1f);
    public Color mugColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    void Start()
    {
        if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null) inventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
    }

    void Refresh()
    {
        if (inventory == null) return;
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            bool hasItem = i < inventory.Items.Count;
            bool selected = hasItem && i == inventory.SelectedIndex;

            if (slotBackgrounds[i] != null)
                slotBackgrounds[i].color = selected ? selectedBorderColor : normalBorderColor;

            if (i < slotIcons.Length && slotIcons[i] != null)
            {
                slotIcons[i].enabled = hasItem;
                if (hasItem) slotIcons[i].color = GetColor(inventory.Items[i]);
            }
        }
    }

    Color GetColor(ItemType type)
    {
        return type switch
        {
            ItemType.BlueDrink => blueDrinkColor,
            ItemType.GreenDrink => greenDrinkColor,
            ItemType.Mug => mugColor,
            _ => Color.white
        };
    }
}