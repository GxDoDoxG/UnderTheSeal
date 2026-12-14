using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>體力條、互動提示、目前道具與鑰匙</summary>
public class PlayerHUD : MonoBehaviour
{
    [Header("玩家系統參考")]
    [SerializeField] private PlayerControllerAndStamina playerController;
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private PlayerInventory playerInventory;

    [Header("UI 元件")]
    [SerializeField] private Slider staminaBar;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private TextMeshProUGUI itemText;

    private void OnEnable()
    {
        if (playerInventory != null) playerInventory.OnInventoryChanged += UpdateItemDisplay;
        UpdateItemDisplay();
    }

    private void OnDisable()
    {
        if (playerInventory != null) playerInventory.OnInventoryChanged -= UpdateItemDisplay;
    }

    private void Update()
    {
        if (playerController != null && staminaBar != null)
            staminaBar.value = playerController.CurrentStamina / Mathf.Max(playerController.MaxStamina, 0.01f);

        if (playerInteractor != null && promptText != null)
            promptText.text = playerInteractor.CurrentPrompt;
    }

    private void UpdateItemDisplay()
    {
        if (playerInventory == null || itemText == null) return;

        string items = playerInventory.Items.Count == 0
            ? "Item:none"
            : $"Item [{playerInventory.SelectedIndex + 1}/{playerInventory.Items.Count}]:{playerInventory.GetCurrentItemName()}";

        string keys = playerInventory.Keys.Count == 0
            ? ""
            : $"\nKeys: {string.Join(", ", playerInventory.Keys)}";

        itemText.text = items + keys;
    }
}
