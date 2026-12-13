using System.Collections;
using UnityEngine;

// 掛在 Cabinet prefab 根物件上。根物件需要一個 isTrigger 的 Collider（只在測試用的靠近開門時需要）。
// 分工：誰「拉開」櫃子是陳愷宥的互動，拉開時呼叫 Open()；Open() 負責生出內容並發事件。
public class Cabinet : MonoBehaviour
{
    [Header("測試用開關（正式版請關掉）")]
    public bool autoOpenWhenNear = true;   // 玩家靠近就開
    public bool animateDoor = true;        // 由腳本轉動櫃門；若正式版用 Hinge Joint 拉開就關掉

    [Header("結構")]
    public Transform door;          // 櫃門（樞軸要在門的邊緣）
    public Transform itemPoint;     // 櫃子裡面放東西的位置
    public float openAngle = 100f;
    public float openTime = 0.4f;

    public ItemType Content { get; private set; }
    public bool IsOpen { get { return opened; } }

    string keyId;
    GameObject itemPrefab;
    bool opened;

    // 由 ItemSystem 生成櫃子時呼叫
    public void Setup(ItemType type, GameObject prefab, string roomKeyId)
    {
        Content = type;
        itemPrefab = prefab;
        keyId = roomKeyId;
    }

    void OnTriggerEnter(Collider other)
    {
        if (autoOpenWhenNear && !opened && other.CompareTag("Player")) Open();
    }

    // 愷宥的拉開互動在櫃子被拉開時呼叫這個
    public void Open()
    {
        if (opened) return;
        opened = true;

        if (animateDoor && door != null) StartCoroutine(OpenRoutine());

        if (Content != ItemType.Empty && itemPrefab != null)
        {
            var go = Instantiate(itemPrefab, itemPoint.position, itemPoint.rotation, transform.parent);
            var pickup = go.GetComponent<KeyItem>();
            if (pickup != null) pickup.keyId = keyId;
        }
        GameEvents.CabinetOpened(this);
    }

    IEnumerator OpenRoutine()
    {
        Quaternion from = door.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, openAngle, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            door.localRotation = Quaternion.Slerp(from, to, t);
            yield return null;
        }
        door.localRotation = to;
    }
}
