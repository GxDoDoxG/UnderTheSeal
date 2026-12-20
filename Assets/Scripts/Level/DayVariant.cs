using UnityEngine;

/// <summary>
/// 依天數自動顯示／隱藏物件（路障門、封鎖牆、新區域裝飾都能用）。
///  掛有這支腳本的物件在場景裡要保持「打勾開啟」，腳本會在 Awake/OnDayStart 自己控制開關。
///   用法範例：
///     - 第 2 天打開（消失）的封鎖門：minDay = 2，勾選 hideFromMinDay
///     - 第 3 天打開（消失）的封鎖門：minDay = 3，勾選 hideFromMinDay
///     - 第 2 天才出現的東西：minDay = 2，不勾 hideFromMinDay
/// </summary>
public class DayVariant : MonoBehaviour
{
    [Header("天數條件")]
    [Tooltip("從第幾天開始觸發（例如 2 = 第 2 天起；第 3 天也會維持）")]
    [Min(1)] public int minDay = 2;

    [Tooltip("勾選 = 到了 minDay 就「隱藏／打開通道」（適合封鎖門、路障）；取消勾選 = 到了 minDay 才「顯示」")]
    public bool hideFromMinDay = true;

    void Awake()
    {
        GameEvents.OnDayStart += ApplyDay;
    }

    void OnDestroy()
    {
        GameEvents.OnDayStart -= ApplyDay;
    }

    void ApplyDay(int day)
    {
        bool reached = day >= minDay;
        bool shouldBeActive = hideFromMinDay ? !reached : reached;
        if (gameObject.activeSelf != shouldBeActive)
            gameObject.SetActive(shouldBeActive);
    }
}