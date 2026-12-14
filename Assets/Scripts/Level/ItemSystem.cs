using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 每天（或玩家被抓）隨機刷新：櫃子位置、櫃子內容、逃生鑰匙位置。
/// 道具 prefab 上都要有 ItemPickup（鑰匙的 keyId 會自動填）。
/// </summary>
public class ItemSystem : MonoBehaviour
{
    [Header("Prefabs")]
    public Cabinet cabinetPrefab;
    public GameObject roomKeyPrefab;   // 需有 ItemPickup（類型 Key）
    public GameObject exitKeyPrefab;   // 需有 ItemPickup（類型 Key）
    public GameObject blueDrinkPrefab;
    public GameObject greenDrinkPrefab;
    public GameObject mugPrefab;

    [Header("場景固定點（留空會自動抓場景裡全部）")]
    public CabinetSlot[] slots;
    public KeyPoint[] keyPoints;

    [Header("每天設定 Day1~3")]
    public int[] cabinetCount = { 6, 10, 15 };
    public int[] roomKeyCount = { 2, 3, 4 };
    public int[] itemCount = { 3, 5, 7 };
    public string[] roomIds = { "A", "B", "C", "D" };
    [Tooltip("每次刷新的道具總上限")]
    public int maxItems = 10;

    int currentDay = 1;
    Transform spawnRoot;

    void Awake()
    {
        spawnRoot = new GameObject("SpawnedItems").transform;
        if (slots == null || slots.Length == 0) slots = FindObjectsByType<CabinetSlot>(FindObjectsSortMode.None);
        if (keyPoints == null || keyPoints.Length == 0) keyPoints = FindObjectsByType<KeyPoint>(FindObjectsSortMode.None);
    }

    void OnEnable()
    {
        GameEvents.OnDayStart += Refresh;
        GameEvents.OnPlayerCaught += OnCaught;
    }

    void OnDisable()
    {
        GameEvents.OnDayStart -= Refresh;
        GameEvents.OnPlayerCaught -= OnCaught;
    }

    void OnCaught() => Refresh(currentDay);

    public void Refresh(int day)
    {
        currentDay = Mathf.Clamp(day, 1, cabinetCount.Length);
        int d = currentDay - 1;
        Clear();
        SpawnCabinets(d);
        SpawnExitKey();
    }

    void Clear()
    {
        for (int i = spawnRoot.childCount - 1; i >= 0; i--)
            Destroy(spawnRoot.GetChild(i).gameObject);
    }

    void SpawnCabinets(int d)
    {
        var pool = new List<CabinetSlot>();
        foreach (var s in slots) if (s.availableFromDay <= currentDay) pool.Add(s);
        Shuffle(pool);

        int n = Mathf.Min(cabinetCount[d], pool.Count);
        if (n < cabinetCount[d])
            Debug.LogWarning($"Day{currentDay} 只有 {pool.Count} 個可用位置，少於需要的 {cabinetCount[d]} 個櫃子");

        int keys = Mathf.Min(roomKeyCount[d], n);
        int items = Mathf.Clamp(Mathf.Min(itemCount[d], maxItems), 0, n - keys);

        var contents = new List<ItemType>();
        for (int i = 0; i < keys; i++) contents.Add(ItemType.Key);
        for (int i = 0; i < items; i++) contents.Add(RandomItem());
        while (contents.Count < n) contents.Add(ItemType.Empty);
        Shuffle(contents);

        int keyIdx = 0;
        for (int i = 0; i < n; i++)
        {
            var slot = pool[i];
            var cab = Instantiate(cabinetPrefab, slot.transform.position, slot.transform.rotation, spawnRoot);
            ItemType t = contents[i];
            string id = (t == ItemType.Key) ? roomIds[keyIdx++] : null;
            cab.Setup(t, PrefabOf(t), id);
        }
    }

    void SpawnExitKey()
    {
        int roomsOpen = Mathf.Min(currentDay + 1, roomIds.Length); // Day1=2間, Day2=3間, Day3=4間
        var pool = new List<KeyPoint>();
        foreach (var k in keyPoints) if (k.roomIndex < roomsOpen) pool.Add(k);

        if (pool.Count == 0 || exitKeyPrefab == null)
        {
            Debug.LogWarning("沒有可用的鑰匙點或沒指定 exitKeyPrefab");
            return;
        }

        var p = pool[Random.Range(0, pool.Count)];
        var go = Instantiate(exitKeyPrefab, p.transform.position, p.transform.rotation, spawnRoot);
        var pickup = go.GetComponent<ItemPickup>();
        if (pickup != null) pickup.Setup(ItemType.Key, "Exit");
    }

    ItemType RandomItem()
    {
        switch (Random.Range(0, 3))
        {
            case 0: return ItemType.BlueDrink;
            case 1: return ItemType.GreenDrink;
            default: return ItemType.Mug;
        }
    }

    GameObject PrefabOf(ItemType t)
    {
        switch (t)
        {
            case ItemType.Key: return roomKeyPrefab;
            case ItemType.BlueDrink: return blueDrinkPrefab;
            case ItemType.GreenDrink: return greenDrinkPrefab;
            case ItemType.Mug: return mugPrefab;
            default: return null;
        }
    }

    static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // 測試用：Play 時在元件上按右鍵選擇
    [ContextMenu("Test Day 1")] void TestDay1() => GameEvents.DayStart(1);
    [ContextMenu("Test Day 2")] void TestDay2() => GameEvents.DayStart(2);
    [ContextMenu("Test Day 3")] void TestDay3() => GameEvents.DayStart(3);
}
