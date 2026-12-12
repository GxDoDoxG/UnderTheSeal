using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemType itemType = ItemType.BlueDrink;

    public string PromptText => $"pick up {ItemHelper.GetDisplayName(itemType)}";

    public void Interact(PlayerInteractor interactor)
    {
        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        if (inventory == null)
        {
            inventory = interactor.GetComponentInParent<PlayerInventory>();
        }

        if (inventory != null && inventory.AddItem(itemType))
        {
            gameObject.SetActive(false);
        }
    }
}