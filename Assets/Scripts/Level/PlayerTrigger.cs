using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 玩家走進這個範圍就觸發 onPlayerEnter（Collider 要勾 Is Trigger；玩家的 Tag 要是 Player）。
/// 用在：落石觸發點（→ FallingRocks.Drop）、長廊盡頭（→ GameManager.Escape）。
/// 被抓、新的一天會重置，可以再觸發一次。
/// </summary>
[RequireComponent(typeof(Collider))]
public class PlayerTrigger : MonoBehaviour
{
    [Tooltip("只觸發一次（被抓、新的一天會重置）")]
    public bool triggerOnce = true;

    public UnityEvent onPlayerEnter;

    bool used;

    // 加上這個元件時，自動把 Collider 設成 Trigger
    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnEnable()
    {
        GameEvents.OnPlayerCaught += ResetTrigger;
        GameEvents.OnDayStart += OnDayStart;
    }

    void OnDisable()
    {
        GameEvents.OnPlayerCaught -= ResetTrigger;
        GameEvents.OnDayStart -= OnDayStart;
    }

    void OnDayStart(int day) => ResetTrigger();

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player")) return;
        if (triggerOnce && used) return;

        used = true;
        onPlayerEnter?.Invoke();
    }

    public void ResetTrigger() => used = false;
}
