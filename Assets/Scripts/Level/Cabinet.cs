using System.Collections;
using UnityEngine;

/// <summary>
/// 櫃子（合併了原本的 Cabinet 和 CabinetDoor）。
///   互動：打開／關上
///   第一次打開：生出內容物（ItemSystem 設定的），發 GameEvents.CabinetOpened
///   每次打開：發 GameEvents.Noise → 怪物可能聽到
/// 場景裡直接擺的櫃子沒經過 ItemSystem，就是空櫃子，只會開關。
/// </summary>
public class Cabinet : MonoBehaviour, IInteractable
{
    [Header("結構")]
    [Tooltip("櫃門（樞軸要在門的邊緣）")]
    public Transform door;
    [Tooltip("櫃子裡放東西的位置")]
    public Transform itemPoint;
    public float openAngle = 100f;
    public float openTime = 0.4f;

    [Header("提示文字")]
    public string openPrompt = "Open Cabinet";
    public string closePrompt = "Close Cabinet";

    public ItemType Content { get; private set; } = ItemType.Empty;
    public bool IsOpen { get; private set; }
    public string PromptText => IsOpen ? closePrompt : openPrompt;

    string keyId;
    GameObject itemPrefab;
    bool contentSpawned;
    Quaternion closedRot;

    void Awake()
    {
        if (door != null) closedRot = door.localRotation;
    }

    /// <summary>ItemSystem 生成櫃子時呼叫</summary>
    public void Setup(ItemType type, GameObject prefab, string roomKeyId)
    {
        Content = type;
        itemPrefab = prefab;
        keyId = roomKeyId;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        RotateDoor(openAngle);

        if (!contentSpawned)
        {
            contentSpawned = true;
            SpawnContent();
            GameEvents.CabinetOpened(this);
        }

        GameEvents.Noise(transform.position);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        RotateDoor(0f);
    }

    void SpawnContent()
    {
        if (Content == ItemType.Empty || itemPrefab == null || itemPoint == null) return;

        // 生在櫃子的父物件底下（ItemSystem 的 SpawnedItems），刷新時會一起清掉
        var go = Instantiate(itemPrefab, itemPoint.position, itemPoint.rotation, transform.parent);
        var pickup = go.GetComponent<ItemPickup>();
        if (pickup != null) pickup.Setup(Content, keyId);
    }

    void RotateDoor(float angle)
    {
        if (door == null) return;
        StopAllCoroutines();
        StartCoroutine(RotateRoutine(closedRot * Quaternion.Euler(0f, angle, 0f)));
    }

    IEnumerator RotateRoutine(Quaternion to)
    {
        Quaternion from = door.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            door.localRotation = Quaternion.Slerp(from, to, t);
            yield return null;
        }
        door.localRotation = to;
    }
}
