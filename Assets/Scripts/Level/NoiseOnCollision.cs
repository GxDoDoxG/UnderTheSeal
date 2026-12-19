using UnityEngine;

// =====================================================================
// 碰撞發出聲音：物件撞擊力道超過門檻時發送 GameEvents.Noise(transform.position)
// 需搭配 Collider，且碰撞雙方至少一方需有 Rigidbody 才會觸發 OnCollisionEnter
// =====================================================================

[RequireComponent(typeof(Collider))]
public class NoiseOnCollision : MonoBehaviour
{
    [Header("聲音觸發設定")]
    [Tooltip("觸發聲音的最低相對撞擊速度（m/s）")]
    [Min(0f)] public float minImpactSpeed = 1.5f;
    [Tooltip("兩次發出聲音之間的冷卻時間（秒）")]
    [Min(0f)] public float cooldown = 1.0f;
    [Tooltip("啟用／場景載入後的靜音保護時間（秒），避免物理初始化時狂發聲音")]
    [Min(0f)] public float startMuteTime = 1.0f;

    [Header("除錯")]
    public bool debugLog = false;

    float muteUntil;
    float lastNoiseTime = -Mathf.Infinity;

    // ───────────────────────── 生命週期 ─────────────────────────

    void OnEnable()
    {
        muteUntil = Time.time + startMuteTime;
    }

    // ───────────────────────── 碰撞偵測 ─────────────────────────

    void OnCollisionEnter(Collision collision)
    {
        if (Time.time < muteUntil) return;
        if (Time.time < lastNoiseTime + cooldown) return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed <= minImpactSpeed) return;

        lastNoiseTime = Time.time;
        GameEvents.Noise(transform.position);

        if (debugLog)
            Debug.Log($"[{name}] 碰撞發出聲音（速度 {impactSpeed:F2} m/s）", this);
    }
}
