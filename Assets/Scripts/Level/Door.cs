using System.Collections;
using UnityEngine;

/// <summary>
/// 門（合併了原本的 Door 和 LockedDoor）。房門、出口、普通門都用這個。
///   requiredKeyId 有填（A~D、Exit）：上鎖，玩家有那把鑰匙才打得開；開鎖時發 GameEvents.DoorOpened
///   requiredKeyId 留空：普通門，直接開關
///   每次打開：發 GameEvents.Noise → 怪物可能聽到
///   被抓或新的一天：關上、重新上鎖
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Tooltip("需要的鑰匙：A~D、Exit。留空 = 沒上鎖的普通門")]
    public string requiredKeyId = "A";

    [Header("結構")]
    [Tooltip("門板的轉軸。留空 = 轉這個物件自己")]
    public Transform hinge;
    public float openAngle = 95f;
    public float openTime = 0.6f;

    [Header("提示文字")]
    public string lockedPrompt = "Locked (Need Key)";
    public string openPrompt = "Open Door";
    public string closePrompt = "Close Door";

    public bool IsOpen { get; private set; }
    public bool IsLocked { get; private set; }

    public string PromptText => IsLocked ? lockedPrompt : (IsOpen ? closePrompt : openPrompt);

    Quaternion closedRot;

    void Awake()
    {
        if (hinge == null) hinge = transform;
        closedRot = hinge.localRotation;
        IsLocked = !string.IsNullOrEmpty(requiredKeyId);
    }

    void OnEnable()
    {
        GameEvents.OnDayStart += OnDayStart;
        GameEvents.OnPlayerCaught += ResetDoor;
    }

    void OnDisable()
    {
        GameEvents.OnDayStart -= OnDayStart;
        GameEvents.OnPlayerCaught -= ResetDoor;
    }

    void OnDayStart(int day) => ResetDoor();

    public void Interact(PlayerInteractor interactor)
    {
        if (IsLocked)
        {
            var inventory = interactor.GetComponentInParent<PlayerInventory>();
            if (inventory != null && inventory.HasKey(requiredKeyId)) TryUnlock(requiredKeyId);
            else Debug.Log($"[門] {name} 上鎖了，需要鑰匙 {requiredKeyId}");
            return;
        }

        if (IsOpen) Close();
        else Open();
    }

    /// <summary>用鑰匙開鎖（鑰匙對就開鎖並打開）。其他互動方式（例如插鑰匙）也可以直接呼叫。</summary>
    public bool TryUnlock(string keyId)
    {
        if (!IsLocked)
        {
            Open();
            return true;
        }
        if (keyId != requiredKeyId)
        {
            Debug.Log($"[門] 鑰匙不對：需要 {requiredKeyId}，拿到 {keyId}");
            return false;
        }

        IsLocked = false;
        Debug.Log($"[門] 用鑰匙 {keyId} 打開了 {name}");
        GameEvents.DoorOpened(requiredKeyId);
        Open();
        return true;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        Rotate(openAngle);
        GameEvents.Noise(transform.position);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Rotate(0f);
    }

    void ResetDoor()
    {
        StopAllCoroutines();
        IsOpen = false;
        IsLocked = !string.IsNullOrEmpty(requiredKeyId);
        hinge.localRotation = closedRot;
    }

    void Rotate(float angle)
    {
        StopAllCoroutines();
        StartCoroutine(RotateRoutine(closedRot * Quaternion.Euler(0f, angle, 0f)));
    }

    IEnumerator RotateRoutine(Quaternion to)
    {
        Quaternion from = hinge.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            hinge.localRotation = Quaternion.Slerp(from, to, t);
            yield return null;
        }
        hinge.localRotation = to;
    }
}
