using System.Collections.Generic;
using UnityEngine;

// 掛在玩家根物件（XR Origin 或 Player）上，記錄拿到哪些鑰匙。
public class PlayerInventory : MonoBehaviour
{
    readonly HashSet<string> keys = new HashSet<string>();

    public bool Has(string keyId) { return keys.Contains(keyId); }

    public void Add(string keyId)
    {
        keys.Add(keyId);
        Debug.Log($"拿到鑰匙：{keyId}");
    }

    void OnEnable()
    {
        GameEvents.OnPlayerCaught += ClearKeys;
        GameEvents.OnDayStart += OnDay;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerCaught -= ClearKeys;
        GameEvents.OnDayStart -= OnDay;
    }

    void OnDay(int day) { ClearKeys(); }
    void ClearKeys() { keys.Clear(); }
}
