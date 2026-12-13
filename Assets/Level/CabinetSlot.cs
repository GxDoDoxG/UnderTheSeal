using UnityEngine;

// 放在場景裡的空物件上，代表「這裡可以放一個櫃子」。
public class CabinetSlot : MonoBehaviour
{
    [Min(1)] public int availableFromDay = 1;   // 第幾天起可用（未開放區域的位置設 2 或 3）

    void OnDrawGizmos()
    {
        Gizmos.color = availableFromDay == 1 ? Color.green : availableFromDay == 2 ? Color.yellow : Color.red;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 0.8f));
    }
}
