using UnityEngine;

public class TestInteractableBox : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptText = "互動測試方塊";
    public string PromptText => promptText;

    public void Interact(PlayerInteractor interactor)
    {
        Debug.Log($"[互動成功] 觸發了 {gameObject.name}");
    }
}