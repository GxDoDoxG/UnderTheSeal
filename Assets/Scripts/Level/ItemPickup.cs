using UnityEngine;

/// <summary>
/// 地上（或櫃子裡）可以撿的東西：飲料、馬克杯、鑰匙。互動就放進物品欄，自己消失。
/// 鑰匙要填 keyId（A~D、Exit）；ItemSystem／Cabinet 生成時會自動填。
/// （合併了原本的 ItemPickup 和 KeyItem）
/// </summary>
public class ItemPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemType itemType = ItemType.BlueDrink;

    [Tooltip("只有鑰匙要填：A~D 或 Exit")]
    public string keyId;

    public ItemType Type => itemType;

    public string PromptText => itemType == ItemType.Key
        ? $"pick up Key {keyId}"
        : $"pick up {ItemHelper.GetDisplayName(itemType)}";

    /// <summary>生成時設定（ItemSystem／Cabinet 呼叫）</summary>
    public void Setup(ItemType type, string id)
    {
        itemType = type;
        keyId = id;
    }

    public void Interact(PlayerInteractor interactor)
    {
        PlayerInventory inventory = interactor.GetComponentInParent<PlayerInventory>();
        if (inventory == null) return;

        bool picked = itemType == ItemType.Key ? inventory.AddKey(keyId) : inventory.AddItem(itemType);
        if (picked) gameObject.SetActive(false);
    }
}
