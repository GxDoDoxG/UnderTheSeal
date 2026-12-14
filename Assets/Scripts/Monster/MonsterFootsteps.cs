using UnityEngine;

/// <summary>
/// 怪物腳步聲（3D 音效，玩家可以靠聽判斷怪物在哪）。巡邏怪和追逐戰怪物都能用。
/// 依移動距離自動踩步；跑的時候步伐大、聲音大。
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MonsterFootsteps : MonoBehaviour
{
    [Tooltip("準備 4~8 個不同的腳步聲")]
    public AudioClip[] footstepClips;
    public float stepDistanceWalk = 0.8f;
    public float stepDistanceRun = 1.5f;
    [Tooltip("速度超過這個值算「跑」")]
    public float runSpeedThreshold = 2.5f;
    public float runVolumeBoost = 1.4f;

    [Header("3D 音效")]
    public float minDistance = 1.5f;
    public float maxDistance = 25f;

    AudioSource source;
    Vector3 lastPos;
    float distanceAccumulator;
    int lastClip = -1;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;                      // 完全 3D：有方向、隨距離變小
        source.rolloffMode = AudioRolloffMode.Linear;  // 到 maxDistance 完全聽不到
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.dopplerLevel = 0f;
        lastPos = transform.position;
    }

    void Update()
    {
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        lastPos = transform.position;

        float moved = delta.magnitude;
        if (moved > 2f) return; // 瞬移（Jumpscare、回起點）不算步伐

        bool running = moved / Mathf.Max(Time.deltaTime, 0.0001f) > runSpeedThreshold;
        distanceAccumulator += moved;
        if (distanceAccumulator < (running ? stepDistanceRun : stepDistanceWalk)) return;

        distanceAccumulator = 0f;
        if (footstepClips == null || footstepClips.Length == 0) return;

        int i = Random.Range(0, footstepClips.Length);
        if (footstepClips.Length > 1 && i == lastClip) i = (i + 1) % footstepClips.Length; // 不連續播同一個
        lastClip = i;

        source.pitch = Random.Range(0.9f, 1.1f);
        source.PlayOneShot(footstepClips[i], Random.Range(0.75f, 1f) * (running ? runVolumeBoost : 1f));
    }
}
