using UnityEngine;

/// <summary>依照目前選中的道具，顯示手上對應的 3D 模型（鑰匙不佔格子，不會拿在手上）</summary>
public class HeldItemVisual : MonoBehaviour
{
    [Header("玩家物品欄")]
    [SerializeField] private PlayerInventory playerInventory;

    [Header("道具的 3D 顯示物件")]
    [SerializeField] private GameObject blueDrinkObject;
    [SerializeField] private GameObject greenDrinkObject;
    [SerializeField] private GameObject mugObject;

    private void OnEnable()
    {
        if (playerInventory != null) playerInventory.OnInventoryChanged += RefreshVisual;
        RefreshVisual();
    }

    private void OnDisable()
    {
        if (playerInventory != null) playerInventory.OnInventoryChanged -= RefreshVisual;
    }

    public void RefreshVisual()
    {
        ItemType? current = playerInventory != null ? playerInventory.CurrentItem : null;

        SetActiveSafe(blueDrinkObject, current == ItemType.BlueDrink);
        SetActiveSafe(greenDrinkObject, current == ItemType.GreenDrink);
        SetActiveSafe(mugObject, current == ItemType.Mug);
    }

    private static void SetActiveSafe(GameObject obj, bool active)
    {
        if (obj != null) obj.SetActive(active);
    }
}
