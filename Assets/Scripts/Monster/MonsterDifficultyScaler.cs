using UnityEngine;

// =====================================================================
// 怪物難度縮放器：依「天數」與「當天經過時間」調整所有怪物的速度倍率
// 會寫入 MonsterBrain.ExternalSpeedMultiplier（不覆蓋暴走倍率）
// =====================================================================

public class MonsterDifficultyScaler : MonoBehaviour
{
    [Header("目標怪物")]
    [Tooltip("要縮放速度的怪物列表。留空且勾選 autoFindMonsters 時，會自動搜尋場景中所有怪物（含未啟用）")]
    public MonsterBrain[] monsters;
    [Tooltip("monsters 留空時，是否自動搜尋場景中的 MonsterBrain（含未啟用物件）")]
    public bool autoFindMonsters = true;

    [Header("天數基礎倍率")]
    [Tooltip("第 1、2、3... 天的基礎速度倍率（超出陣列長度時會停在最後一個值）")]
    public float[] dayMultipliers = { 1.0f, 1.15f, 1.3f };

    [Header("當天時間遞增")]
    [Tooltip("每經過 1 分鐘增加的速度倍率")]
    [Min(0f)] public float speedIncreasePerMinute = 0.05f;
    [Tooltip("當天時間加成的上限")]
    [Min(0f)] public float maxTimeBonus = 0.3f;
    [Tooltip("玩家躲藏／換場時（GameManager.PlayerHidden）是否暫停計算經過時間")]
    public bool pauseWhilePlayerHidden = true;

    [Header("除錯（唯讀參考）")]
    public bool debugLog = false;

    public int CurrentDay { get; private set; } = 1;
    public float ElapsedDaySeconds { get; private set; }
    public float CurrentMultiplier { get; private set; } = 1f;

    // ───────────────────────── 生命週期 ─────────────────────────

    void Awake()
    {
        if ((monsters == null || monsters.Length == 0) && autoFindMonsters)
            monsters = FindAllMonstersIncludingInactive();

        // 在 Awake/OnDestroy 訂閱：就算腳本被停用也收得到換天事件
        GameEvents.OnDayStart += OnDayStart;

        ElapsedDaySeconds = 0f;
        ApplyMultiplier();
    }

    void OnDestroy() => GameEvents.OnDayStart -= OnDayStart;

    void Update()
    {
        if (pauseWhilePlayerHidden && GameManager.PlayerHidden) return;

        ElapsedDaySeconds += Time.deltaTime;
        ApplyMultiplier();
    }

    // ───────────────────────── 事件 ─────────────────────────

    void OnDayStart(int day)
    {
        CurrentDay = Mathf.Max(1, day);
        ElapsedDaySeconds = 0f;
        ApplyMultiplier();

        if (debugLog)
            Debug.Log($"[MonsterDifficultyScaler] 第 {CurrentDay} 天開始，重置計時，目前倍率：{CurrentMultiplier:F2}", this);
    }

    // ───────────────────────── 計算與套用 ─────────────────────────

    float GetDayBaseMultiplier(int day)
    {
        if (dayMultipliers == null || dayMultipliers.Length == 0) return 1f;
        int index = Mathf.Clamp(day - 1, 0, dayMultipliers.Length - 1);
        return dayMultipliers[index];
    }

    void ApplyMultiplier()
    {
        float dayBase = GetDayBaseMultiplier(CurrentDay);
        float elapsedMinutes = ElapsedDaySeconds / 60f;
        float timeBonus = Mathf.Clamp(elapsedMinutes * speedIncreasePerMinute, 0f, Mathf.Max(0f, maxTimeBonus));

        CurrentMultiplier = Mathf.Max(0f, dayBase + timeBonus);

        if (monsters == null) return;
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] != null)
                monsters[i].ExternalSpeedMultiplier = CurrentMultiplier;
        }
    }

    static MonsterBrain[] FindAllMonstersIncludingInactive()
    {
#if UNITY_2022_2_OR_NEWER
        return FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
        return FindObjectsOfType<MonsterBrain>(true);
#endif
    }
}
