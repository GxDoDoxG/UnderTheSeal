using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    private void Start()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += UpdateItemDisplay;
        }
        UpdateItemDisplay();
    }

    private void OnDestroy()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= UpdateItemDisplay;
        }
    }

    private void Update()
    {
        if (playerController != null && staminaBar != null)
        {
            staminaBar.value = playerController.CurrentStamina / Mathf.Max(playerController.MaxStamina, 0.01f);
        }

        if (playerInteractor != null && promptText != null)
        {
            promptText.text = playerInteractor.CurrentPrompt;
        }
    }

    private void UpdateItemDisplay()
    {
        if (playerInventory == null || itemText == null) return;

        if (playerInventory.Items.Count == 0)
        {
            itemText.text = "Item:none";
        }
        else
        {
            itemText.text = $"Item [{playerInventory.SelectedIndex + 1}/{playerInventory.Items.Count}]:{playerInventory.GetCurrentItemName()}";
        }
    }
}