using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 遊戲流程（場景裡放一個）：
///   開始 → 第 1 天
///   用 Exit 鑰匙打開出口門 → 黑幕 → 下一天（回重生點）
///   第 3 天打開出口門 → 黑幕 → 傳送到長廊，追逐戰開始
///   跑到長廊盡頭（PlayerTrigger 呼叫 Escape）→「你逃脫了!!!」→ 按互動鍵從第 1 天重來
///   被抓 → 黑幕 → 回重生點，同一天繼續；追逐戰中被抓 → 回長廊起點重來
/// 換場（黑幕）期間玩家不能動，怪物也看不到、碰不到玩家。
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum Phase { Transition, Playing, Chase, Ended }

    [Header("玩家")]
    [Tooltip("玩家根物件（有 CharacterController 的那個）。留空 = 找 Tag 是 Player 的物件")]
    public Transform player;
    [Tooltip("重生點：每天開始、被抓都回這裡（藍色箭頭 = 面向）")]
    public Transform spawnPoint;

    [Header("天數")]
    [Tooltip("最後一天：這天打開出口門 → 進追逐戰")]
    public int lastDay = 3;
    [Tooltip("出口門的鑰匙 id")]
    public string exitKeyId = "Exit";

    [Header("追逐戰")]
    public ChaseMonster chaseMonster;
    [Tooltip("長廊起點：傳送過去的位置，追逐戰中被抓也回這裡")]
    public Transform chaseStartPoint;

    [Header("畫面")]
    [Tooltip("全黑畫面的 CanvasGroup（Canvas 底下一張全黑 Image）")]
    public CanvasGroup fade;
    [Tooltip("黑畫面上的文字（放在 fade 底下，會跟著一起淡入淡出）")]
    public TMP_Text message;
    public float fadeTime = 0.6f;
    [Tooltip("全黑停留幾秒（顯示「第 N 天」）")]
    public float blackHoldTime = 1.2f;
    public bool showDayTitle = true;
    public string escapeText = "You Escaped!!!";
    public string restartHint = "Click to restart";

    [Header("結局（之後做好結局場景再填）")]
    [Tooltip("")]
    public string endingSceneName = "";

    public static GameManager Instance { get; private set; }

    /// <summary>換場、結束時為 true：怪物看不到、碰不到玩家</summary>
    public static bool PlayerHidden { get; private set; }

    public int CurrentDay { get; private set; }
    public Phase CurrentPhase { get; private set; } = Phase.Transition;

    PlayerControls controls;
    CharacterController characterController;
    PlayerControllerAndStamina playerController;
    PlayerInventory inventory;
    Behaviour[] playerControlScripts;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        PlayerHidden = false;
    }

    // ───────────────────────── 生命週期 ─────────────────────────

    void Awake()
    {
        Instance = this;

        if (player == null)
        {
            GameObject go = GameObject.FindWithTag("Player");
            if (go != null) player = go.transform;
        }
        if (player != null)
        {
            characterController = player.GetComponent<CharacterController>();
            playerController = player.GetComponentInChildren<PlayerControllerAndStamina>();
            inventory = player.GetComponentInChildren<PlayerInventory>();
            // 換場時關掉移動和互動（物品欄不關，它要收到換天事件清鑰匙）
            playerControlScripts = new Behaviour[]
            {
                playerController,
                player.GetComponentInChildren<PlayerInteractor>()
            };
        }
        else Debug.LogWarning("[GameManager] 找不到玩家：拖進 player 欄位，或把玩家的 Tag 設成 Player");

        controls = new PlayerControls();
        if (fade != null) fade.alpha = 1f; // 一開始全黑
        if (message != null) message.text = "";
    }

    void OnEnable()
    {
        GameEvents.OnDoorOpened += OnDoorOpened;
        GameEvents.OnPlayerCaught += OnPlayerCaught;
        GameEvents.OnChaseCaught += OnChaseCaught;
        GameEvents.OnDayStart += OnDayStart;
        controls.GamePlay.Interact.performed += OnInteractPressed;
    }

    void OnDisable()
    {
        GameEvents.OnDoorOpened -= OnDoorOpened;
        GameEvents.OnPlayerCaught -= OnPlayerCaught;
        GameEvents.OnChaseCaught -= OnChaseCaught;
        GameEvents.OnDayStart -= OnDayStart;
        controls.GamePlay.Interact.performed -= OnInteractPressed;
        controls.GamePlay.Disable();
    }

    void OnDestroy()
    {
        controls?.Dispose();
    }

    void Start() => StartGame();

    // ───────────────────────── 對外 ─────────────────────────

    /// <summary>從第 1 天開始（遊戲開始、逃脫後按互動鍵）</summary>
    public void StartGame()
    {
        StopAllCoroutines();
        if (inventory != null) inventory.ClearAll();
        StartCoroutine(GoToDay(1));
    }

    /// <summary>長廊盡頭的 PlayerTrigger 呼叫</summary>
    public void Escape()
    {
        if (CurrentPhase != Phase.Chase) return;
        StopAllCoroutines();
        StartCoroutine(EscapeRoutine());
    }

    // ───────────────────────── 事件 ─────────────────────────

    void OnDayStart(int day) => CurrentDay = day; // ItemSystem 的 Test Day 也會同步

    void OnDoorOpened(string keyId)
    {
        if (CurrentPhase != Phase.Playing || keyId != exitKeyId) return;

        if (CurrentDay < lastDay) StartCoroutine(GoToDay(CurrentDay + 1));
        else StartCoroutine(StartChase());
    }

    void OnPlayerCaught()
    {
        if (CurrentPhase == Phase.Playing) StartCoroutine(Respawn(spawnPoint, Phase.Playing));
    }

    void OnChaseCaught()
    {
        if (CurrentPhase == Phase.Chase) StartCoroutine(Respawn(chaseStartPoint, Phase.Chase));
    }

    void OnInteractPressed(InputAction.CallbackContext ctx)
    {
        if (CurrentPhase != Phase.Ended) return;
        controls.GamePlay.Disable();
        StartGame();
    }

    // ───────────────────────── 流程 ─────────────────────────

    IEnumerator GoToDay(int day)
    {
        yield return StartCoroutine(BeginTransition());

        Teleport(spawnPoint);
        playerController?.ResetState();
        GameEvents.DayStart(day); // 道具刷新、門重置、清鑰匙、怪物出現／回起點
        if (showDayTitle && message != null) message.text = $"The {day}'s Day";

        yield return new WaitForSeconds(blackHoldTime);
        yield return StartCoroutine(EndTransition(Phase.Playing));
    }

    IEnumerator Respawn(Transform point, Phase backTo)
    {
        yield return StartCoroutine(BeginTransition());
        Teleport(point);
        playerController?.ResetState();
        yield return new WaitForSeconds(blackHoldTime * 0.5f);
        yield return StartCoroutine(EndTransition(backTo));

        if (backTo == Phase.Chase && chaseMonster != null) chaseMonster.RestartChase(); // 追逐戰整段重來
    }

    IEnumerator StartChase()
    {
        yield return StartCoroutine(BeginTransition());
        Teleport(chaseStartPoint);
        playerController?.ResetState();
        yield return new WaitForSeconds(blackHoldTime * 0.5f);
        yield return StartCoroutine(EndTransition(Phase.Chase));

        if (chaseMonster != null) chaseMonster.RestartChase(); // 回原位，幾秒後開始追
    }

    IEnumerator EscapeRoutine()
    {
        CurrentPhase = Phase.Ended;
        PlayerHidden = true;
        SetPlayerControl(false);
        if (chaseMonster != null) chaseMonster.ClearChase();

        if (message != null) message.text = escapeText;
        yield return StartCoroutine(Fade(1f));

        if (!string.IsNullOrEmpty(endingSceneName))
        {
            yield return new WaitForSeconds(2f);
            SceneManager.LoadScene(endingSceneName);
            yield break;
        }

        yield return new WaitForSeconds(1.5f);
        if (message != null) message.text = $"{escapeText}\n\n{restartHint}";
        controls.GamePlay.Enable(); // 等互動鍵
    }

    IEnumerator BeginTransition()
    {
        CurrentPhase = Phase.Transition;
        PlayerHidden = true;
        SetPlayerControl(false);
        yield return StartCoroutine(Fade(1f));
    }

    IEnumerator EndTransition(Phase next)
    {
        yield return StartCoroutine(Fade(0f));
        if (message != null) message.text = "";
        SetPlayerControl(true);
        PlayerHidden = false;
        CurrentPhase = next;
    }

    // ───────────────────────── 工具 ─────────────────────────

    IEnumerator Fade(float to)
    {
        if (fade == null) yield break;
        float from = fade.alpha;
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            fade.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        fade.alpha = to;
    }

    void Teleport(Transform point)
    {
        if (player == null || point == null)
        {
            Debug.LogWarning("[GameManager] 沒有設定 player 或傳送點");
            return;
        }

        // CharacterController 開著時直接改位置會被蓋掉，要先關
        if (characterController != null) characterController.enabled = false;
        player.SetPositionAndRotation(point.position, Quaternion.Euler(0f, point.eulerAngles.y, 0f));
        Physics.SyncTransforms();
        if (characterController != null) characterController.enabled = true;
    }

    void SetPlayerControl(bool on)
    {
        if (playerControlScripts == null) return;
        foreach (var b in playerControlScripts)
            if (b != null) b.enabled = on;
    }

    [ContextMenu("Test Chase (Skip to Day 3 End)")]
    void TestChase()
    {
        StopAllCoroutines();
        CurrentDay = lastDay;
        StartCoroutine(StartChase());
    }
}
