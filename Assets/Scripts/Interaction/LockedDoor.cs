using UnityEngine;

public class LockedDoor : MonoBehaviour, IInteractable
{
    [Header("門板與旋轉設定")]
    [SerializeField] private Transform doorPivot;
    [SerializeField] private Vector3 openEulerAngles = new Vector3(0f, 90f, 0f);
    [SerializeField] private float openSpeed = 5f;

    [Header("上鎖與提示設定")]
    [SerializeField] private bool isLocked = true;
    [SerializeField] private string lockedPrompt = "門鎖住了（需要鑰匙）";
    [SerializeField] private string unlockPrompt = "使用鑰匙開門";
    [SerializeField] private string openPrompt = "開門";
    [SerializeField] private string closePrompt = "關門";

    public bool IsLocked => isLocked;
    public bool IsOpen { get; private set; }

    public string PromptText
    {
        get
        {
            if (!isLocked)
            {
                return IsOpen ? closePrompt : openPrompt;
            }
            return lockedPrompt;
        }
    }

    private Quaternion _closedRot;
    private Quaternion _openRot;

    private void Awake()
    {
        if (doorPivot == null)
        {
            doorPivot = transform;
        }

        _closedRot = doorPivot.localRotation;
        _openRot = _closedRot * Quaternion.Euler(openEulerAngles);
    }

    private void Update()
    {
        Quaternion targetRot = IsOpen ? _openRot : _closedRot;
        doorPivot.localRotation = Quaternion.Lerp(doorPivot.localRotation, targetRot, Time.deltaTime * openSpeed);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!isLocked)
        {
            IsOpen = !IsOpen;
            Debug.Log($"[門] {(IsOpen ? "打開" : "關上")}了 {gameObject.name}");
            return;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        if (inventory == null)
        {
            inventory = interactor.GetComponentInParent<PlayerInventory>();
        }

        int keyIndex = inventory != null ? inventory.Items.IndexOf(ItemType.Key) : -1;
        if (keyIndex >= 0)
        {
            inventory.RemoveItemAt(keyIndex);

            isLocked = false;
            IsOpen = true;
            Debug.Log($"[門鎖] 使用鑰匙解鎖並打開了 {gameObject.name}！");
        }
        else
        {
            Debug.Log($"[門鎖] {gameObject.name} 上鎖了，身上沒有鑰匙。");
        }
    }
}