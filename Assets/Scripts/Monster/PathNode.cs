using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 轉角點（走廊轉角、岔路口的方塊）＋算路徑。
/// 同一隻怪物的轉角點放在同一個父物件底下，把父物件拖進 MonsterBrain.zoneRoot。
/// 相鄰點只要拉一邊（A 拉 B），執行時會自動變雙向。
///
/// ⚠ 方塊的 Box Collider 要移除（會擋怪物視線），也要排除在 NavMesh 烘焙之外（會被當障礙物）。
///   也可以直接用空物件，Scene 視窗會畫方塊。
/// </summary>
public class PathNode : MonoBehaviour
{
    public List<PathNode> neighbors = new List<PathNode>();

    [Tooltip("執行時把方塊藏起來")]
    public bool hideInPlayMode = true;

    static readonly List<PathNode> all = new List<PathNode>();

    void Awake()
    {
        foreach (var n in neighbors)
            if (n != null && !n.neighbors.Contains(this))
                n.neighbors.Add(this);

        if (hideInPlayMode && TryGetComponent(out MeshRenderer r)) r.enabled = false;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => all.Clear();

    // ───────────────────────── 查詢 ─────────────────────────

    public static PathNode Nearest(IEnumerable<PathNode> nodes, Vector3 position)
    {
        PathNode best = null;
        float bestDist = float.MaxValue;
        foreach (var n in nodes)
        {
            float d = (n.transform.position - position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = n; }
        }
        return best;
    }

    /// <summary>隨機抽一個不是 except 的點；只有一個點時回傳 null</summary>
    public static PathNode RandomExcept(PathNode[] nodes, PathNode except)
    {
        if (nodes.Length <= 1) return null;
        PathNode n;
        do { n = nodes[Random.Range(0, nodes.Length)]; } while (n == except);
        return n;
    }

    /// <summary>某個位置算不算在這個區域：全場離它最近的轉角點在 zoneRoot 底下就算</summary>
    public static bool InZone(Vector3 position, Transform zoneRoot)
    {
        if (zoneRoot == null) return true;
        PathNode nearest = Nearest(all, position);
        return nearest != null && nearest.transform.IsChildOf(zoneRoot);
    }

    // ───────────────────────── 算路徑 ─────────────────────────

    /// <summary>
    /// 算路徑（現在點, 目的點）：用 DFS 回溯列出所有「不重複經過同一個點」（＝不往回走）的路線，
    /// 隨機挑一條回傳。只走 allowed 裡的點（自己區域）。找不到回傳 null。
    /// maxRoutes：岔路很多時路線數量會爆炸，列到這個數量就停。
    /// </summary>
    public static List<PathNode> RandomRoute(PathNode start, PathNode goal, PathNode[] allowed, int maxRoutes = 200)
    {
        var allowedSet = new HashSet<PathNode>(allowed);
        var routes = new List<List<PathNode>>();
        var current = new List<PathNode> { start };
        var visited = new HashSet<PathNode> { start };

        Dfs(start, goal, allowedSet, current, visited, routes, maxRoutes);

        return routes.Count == 0 ? null : routes[Random.Range(0, routes.Count)];
    }

    static void Dfs(PathNode node, PathNode goal, HashSet<PathNode> allowed, List<PathNode> current,
                    HashSet<PathNode> visited, List<List<PathNode>> routes, int maxRoutes)
    {
        if (routes.Count >= maxRoutes) return;
        if (node == goal)
        {
            routes.Add(new List<PathNode>(current));
            return;
        }

        foreach (var next in node.neighbors)
        {
            if (next == null || !allowed.Contains(next) || visited.Contains(next)) continue;

            visited.Add(next);
            current.Add(next);
            Dfs(next, goal, allowed, current, visited, routes, maxRoutes);
            current.RemoveAt(current.Count - 1); // 回溯
            visited.Remove(next);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.5f);
        foreach (var n in neighbors)
            if (n != null) Gizmos.DrawLine(transform.position, n.transform.position);
    }
}
