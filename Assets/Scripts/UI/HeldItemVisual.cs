using UnityEngine;

public class HeldItemVisual : MonoBehaviour
{
    [Header("玩家物品欄")]
    [SerializeField] private PlayerInventory playerInventory;

    [Header("四種道具的 3D 顯示物件")]
    [SerializeField] private GameObject blueDrinkObject;
    [SerializeField] private GameObject greenDrinkObject;
    [SerializeField] private GameObject mugObject;
    [SerializeField] private GameObject keyObject;

    private void OnEnable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += RefreshVisual;
        }
        RefreshVisual();
    }

    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= RefreshVisual;
        }
    }

    public void RefreshVisual()
    {
        SetActiveSafe(blueDrinkObject, false);
        SetActiveSafe(greenDrinkObject, false);
        SetActiveSafe(mugObject, false);
        SetActiveSafe(keyObject, false);

        if (playerInventory == null || !playerInventory.CurrentItem.HasValue)
        {
            return;
        }

        switch (playerInventory.CurrentItem.Value)
        {
            case ItemType.BlueDrink:
                SetActiveSafe(blueDrinkObject, true);
                break;
            case ItemType.GreenDrink:
                SetActiveSafe(greenDrinkObject, true);
                break;
            case ItemType.Mug:
                SetActiveSafe(mugObject, true);
                break;
            case ItemType.Key:
                SetActiveSafe(keyObject, true);
                break;
        }
    }

    private void SetActiveSafe(GameObject obj, bool active)
    {
        if (obj != null)
        {
            obj.SetActive(active);
        }
    }
}