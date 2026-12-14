using UnityEngine;

// 房間裡「逃生鑰匙可能出現的位置」。
public class KeyPoint : MonoBehaviour
{
    public int roomIndex;   // 0 = room A, 1 = B, 2 = C, 3 = D

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}
