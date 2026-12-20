using UnityEngine;

public class GameSFX : MonoBehaviour
{
    [Header("音效 AudioSource（各自拉好音檔，取消勾 Play On Awake / Loop）")]
    public AudioSource cabinetOpenSource;
    public AudioSource doorOpenSource;
    public AudioSource winSource;

    void OnEnable()
    {
        GameEvents.OnCabinetOpened += OnCabinetOpened;
        GameEvents.OnDoorOpened += OnDoorOpened;
    }

    void OnDisable()
    {
        GameEvents.OnCabinetOpened -= OnCabinetOpened;
        GameEvents.OnDoorOpened -= OnDoorOpened;
    }

    void OnCabinetOpened(Cabinet c) => Play(cabinetOpenSource);
    void OnDoorOpened(string keyId) => Play(doorOpenSource);

    /// <summary>在 EscapeZone 的 PlayerTrigger → On Player Enter 拉這個呼叫</summary>
    public void PlayWinSound() => Play(winSource);

    void Play(AudioSource src)
    {
        if (src == null) return;
        src.spatialBlend = 0f;
        src.Play();
    }
}