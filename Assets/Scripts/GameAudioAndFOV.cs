using UnityEngine;

public class GameAudioAndFOV : MonoBehaviour
{
    [Header("參考")]
    public PlayerControllerAndStamina player;
    public CharacterController playerCC;
    public Camera playerCamera;
    public ChaseMonster chaseMonster;

    [Header("FOV 視野變寬（可疊加）")]
    public float baseFov = 60f;
    public float chaseFovBonus = 12f;
    public float speedDrinkFovBonus = 12f;
    public float fovSmooth = 6f;

    [Header("BGM 音軌（都會自動 Loop）")]
    public AudioSource ambientBgm;      // 深海背景音效
    public AudioSource normalChaseBgm;  // 被一般怪追
    public AudioSource finalChaseBgm;   // 走廊追逐戰
    public float bgmVolume = 0.6f;
    public float fadeSpeed = 3f;

    [Header("玩家腳步聲（AudioSource，會自動 Loop）")]
    public AudioSource walkSource;
    public AudioSource sprintSource;

    MonsterBrain[] _monsters;

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerControllerAndStamina>();
        if (player != null && playerCC == null) playerCC = player.GetComponent<CharacterController>();
        if (playerCamera == null) playerCamera = Camera.main;
        if (chaseMonster == null) chaseMonster = FindFirstObjectByType<ChaseMonster>();
        _monsters = FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        InitLoop(ambientBgm, bgmVolume);
        InitLoop(normalChaseBgm, 0f);
        InitLoop(finalChaseBgm, 0f);

        if (walkSource != null) { walkSource.loop = true; walkSource.Stop(); }
        if (sprintSource != null) { sprintSource.loop = true; sprintSource.Stop(); }
    }

    void InitLoop(AudioSource src, float vol)
    {
        if (src == null) return;
        src.loop = true;
        src.volume = vol;
        src.Play();
    }

    void Update()
    {
        bool finalChase = chaseMonster != null && chaseMonster.IsRunning;
        bool normalChase = false;
        if (!finalChase && _monsters != null)
        {
            foreach (var m in _monsters)
            {
                if (m != null && m.isActiveAndEnabled && m.Current is ChaseState)
                {
                    normalChase = true;
                    break;
                }
            }
        }
        bool anyChase = finalChase || normalChase;

        // 1. 疊加 FOV：基礎 + 被追 + 藍飲料加速
        if (playerCamera != null)
        {
            float targetFov = baseFov;
            if (anyChase) targetFov += chaseFovBonus;
            if (player != null && player.IsSpeedBoosted) targetFov += speedDrinkFovBonus;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * fovSmooth);
        }

        // 2. BGM 平滑淡入淡出
        Fade(ambientBgm, anyChase ? 0f : bgmVolume);
        Fade(normalChaseBgm, normalChase ? bgmVolume : 0f);
        Fade(finalChaseBgm, finalChase ? bgmVolume : 0f);

        // 3. 玩家腳步聲（走路 / 跑步 AudioSource 切換）
        UpdateFootsteps();
    }

    void Fade(AudioSource src, float target)
    {
        if (src == null) return;
        src.volume = Mathf.MoveTowards(src.volume, target, Time.deltaTime * fadeSpeed);
    }

    void UpdateFootsteps()
    {
        if (playerCC == null || player == null) return;
        Vector3 vel = playerCC.velocity; vel.y = 0f;
        bool moving = vel.magnitude > 0.5f && playerCC.isGrounded;
        bool sprinting = moving && player.IsSprinting;
        bool walking = moving && !sprinting;

        SetLoopPlaying(walkSource, walking);
        SetLoopPlaying(sprintSource, sprinting);
    }

    void SetLoopPlaying(AudioSource src, bool play)
    {
        if (src == null) return;
        if (play && !src.isPlaying) src.Play();
        else if (!play && src.isPlaying) src.Stop();
    }
}