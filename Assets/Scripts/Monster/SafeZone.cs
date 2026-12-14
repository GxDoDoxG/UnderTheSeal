using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 安全區：玩家的頭在這個範圍裡時，怪物看不到 → 看不到 5 秒就放棄追。
/// 掛在一個 Collider 上（建議 Box Collider、勾 Is Trigger），範圍要夠高，把頭包進去。
/// 怪物進不去：另外用 NavMeshModifierVolume 把這裡設成 Not Walkable。
/// </summary>
[RequireComponent(typeof(Collider))]
public class SafeZone : MonoBehaviour
{
    static readonly List<SafeZone> all = new List<SafeZone>();

    Collider area;

    void Awake() => area = GetComponent<Collider>();
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => all.Clear();

    public static bool Contains(Vector3 point)
    {
        foreach (var zone in all)
            if ((zone.area.ClosestPoint(point) - point).sqrMagnitude < 0.0001f) // 在裡面時會回傳點本身
                return true;
        return false;
    }
}
