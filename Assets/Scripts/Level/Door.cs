using System.Collections;
using UnityEngine;

// 房門與出口都用這個。
// 分工：鑰匙插進鎖孔的動作是陳愷宥的互動，插入時呼叫 TryUnlock(keyId)；
// 鑰匙對不對、發 OnDoorOpened 是這裡負責。
public class Door : MonoBehaviour
{
    public string requiredKeyId = "A";   // "A" "B" "C" "D" 或 "Exit"

    [Header("測試用開關（正式版請關掉）")]
    public bool autoOpenWhenNear = true;   // 玩家靠近且 PlayerInventory 有鑰匙就開（根物件需要 isTrigger Collider）
    public bool animateOnUnlock = true;    // 由腳本轉動門板

    [Header("結構")]
    public Transform hinge;
    public float openAngle = 95f;
    public float openTime = 0.6f;

    public bool IsOpen { get { return opened; } }

    bool opened;
    Quaternion closedRot;

    void Awake()
    {
        if (hinge != null) closedRot = hinge.localRotation;
    }

    void OnEnable()
    {
        GameEvents.OnDayStart += OnDay;
        GameEvents.OnPlayerCaught += ResetDoor;
    }

    void OnDisable()
    {
        GameEvents.OnDayStart -= OnDay;
        GameEvents.OnPlayerCaught -= ResetDoor;
    }

    void OnDay(int day) { ResetDoor(); }

    void OnTriggerEnter(Collider other)
    {
        if (!autoOpenWhenNear || opened || !other.CompareTag("Player")) return;
        var inv = other.GetComponentInParent<PlayerInventory>();
        if (inv != null && inv.Has(requiredKeyId)) TryUnlock(requiredKeyId);
        else Debug.Log($"需要鑰匙 {requiredKeyId}");   // 之後可換成 UI 提示或上鎖音效
    }

    // 愷宥的插鎖互動呼叫：把插入的鑰匙 id 傳進來
    public bool TryUnlock(string keyId)
    {
        if (opened) return true;
        if (keyId != requiredKeyId)
        {
            Debug.Log($"鑰匙不對：需要 {requiredKeyId}，拿到 {keyId}");
            return false;
        }
        opened = true;
        if (animateOnUnlock && hinge != null)
        {
            StopAllCoroutines();
            StartCoroutine(Rotate(closedRot * Quaternion.Euler(0f, openAngle, 0f)));
        }
        GameEvents.DoorOpened(requiredKeyId);
        return true;
    }

    void ResetDoor()
    {
        opened = false;
        StopAllCoroutines();
        if (hinge != null) hinge.localRotation = closedRot;
    }

    IEnumerator Rotate(Quaternion to)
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
