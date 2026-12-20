using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// =====================================================================
// 怪物：大腦 + 眼睛 + 五個狀態（徘徊、追緝、停留、暈眩、抓到玩家）都在這個檔
// IMonsterState、IStunnable 介面在 Core/GameCore.cs
//
// 偵測一：看到玩家（前方 120°、10m、沒有牆擋、不在安全區）→ 追
// 偵測二：GameEvents.Noise（開門、開櫃子）→ 在聽覺範圍、自己區域內 → 衝過去看
// 偵測三：被馬克杯砸到（IStunnable.Stun）→ 暈眩
// 抓到玩家：Jumpscare → GameEvents.PlayerCaught()（道具刷新、門重置、清鑰匙；怪物從原地回去徘徊）
// 新的一天：GameEvents.OnDayStart → 還沒到 activeFromDay 就隱藏，到了就出現並回起點
// =====================================================================

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterBrain : MonoBehaviour, IStunnable
{
    [Header("目標")]
    [Tooltip("玩家的頭（相機）。留空 = 自動用 Main Camera")]
    public Transform target;

    [Header("出現天數")]
    [Tooltip("第幾天開始出現（第二隻怪物填 3）。怪物在場景裡要保持開啟，腳本會自己隱藏")]
    [Min(1)] public int activeFromDay = 1;

    [Header("區域")]
    [Tooltip("這隻怪物負責的轉角點（PathNode）的父物件")]
    public Transform zoneRoot;

    [Tooltip("每天切換的區域（Element 0=Day1, 1=Day2, 2=Day3）。留空就維持用上面的 zoneRoot")]
    public Transform[] dayZoneRoots;

    [Header("偵測一：視覺")]
    public MonsterSight sight = new MonsterSight();

    [Header("偵測二：聽覺")]
    [Tooltip("聽覺範圍（公尺）")]
    public float hearingRange = 8f;

    [Header("狀態（展開調參數）")]
    public WanderState wander = new WanderState();
    public ChaseState chase = new ChaseState();
    public LingerState linger = new LingerState();
    public StunState stun = new StunState();
    public CaughtState caught = new CaughtState();

    [Header("暴走（暈眩後）")]
    public float berserkSpeedMultiplier = 1.5f;
    public float berserkDuration = 5f;

    [Header("表現")]
    [Tooltip("留空 = 自動找子物件的 Animator。⚠ Apply Root Motion 要關掉，移動交給 NavMeshAgent")]
    public Animator animator;
    [Tooltip("Animator 的 float 參數（0 = Idle、徘徊約 1.5 = Walk、追擊約 3.5 = Run）")]
    public string speedParam = "Speed";
    [Tooltip("怪物嘴巴的 AudioSource（吼叫、尖叫）")]
    public AudioSource voiceSource;
    public bool debugLog = true;

    public NavMeshAgent Agent { get; private set; }
    public IMonsterState Current { get; private set; }
    public PathNode[] Nodes { get; private set; }
    public float ExternalSpeedMultiplier { get; set; } = 1f;
    public float SpeedMultiplier => (berserkTimer > 0f ? berserkSpeedMultiplier : 1f) * ExternalSpeedMultiplier;

    // 同一時間只能有一隻怪物抓住玩家；抓住期間所有怪物都看不到玩家
    static MonsterBrain catcher;
    public static bool PlayerIsCaught => catcher != null;

    float baseSpeed;
    float berserkTimer;
    Vector3 startPosition;
    Quaternion startRotation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => catcher = null;

    // ───────────────────────── 生命週期 ─────────────────────────

    void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>(); // 模型在子物件也抓得到
        if (target == null && Camera.main != null) target = Camera.main.transform;
        Nodes = zoneRoot != null ? zoneRoot.GetComponentsInChildren<PathNode>() : new PathNode[0];
        startPosition = transform.position;
        startRotation = transform.rotation;

        // 「新的一天」在 Awake/OnDestroy 訂閱：怪物被隱藏時也收得到
        GameEvents.OnDayStart += OnDayStart;
        if (activeFromDay > 1) gameObject.SetActive(false); // 遊戲從第 1 天開始
    }

    void OnDestroy() => GameEvents.OnDayStart -= OnDayStart;

    void OnEnable()
    {
        GameEvents.OnNoise += OnNoise;
        GameEvents.OnPlayerCaught += ResumeWander;
    }

    void OnDisable()
    {
        GameEvents.OnNoise -= OnNoise;
        GameEvents.OnPlayerCaught -= ResumeWander;
        if (catcher == this) catcher = null;
    }

    void Start()
    {
        if (Current == null) ChangeState(wander);
    }

    void Update()
    {
        if (berserkTimer > 0f) berserkTimer -= Time.deltaTime;
        if (Agent.enabled) Agent.speed = baseSpeed * SpeedMultiplier;

        sight.Tick(this);

        // 偵測一：不管在做什麼，看到玩家就追（暈眩、抓到玩家時除外）
        if (Current.ReactsToPlayer && sight.CanSeePlayer && !PlayerIsCaught)
            ChasePlayer();

        Current.Tick(this);

        if (animator != null && !string.IsNullOrEmpty(speedParam))
            animator.SetFloat(speedParam, Agent.enabled ? Agent.velocity.magnitude : 0f);
    }

    // ───────────────────────── 狀態切換 ─────────────────────────

    public void ChangeState(IMonsterState next)
    {
        if (debugLog) Debug.Log($"[{name}] {(Current != null ? Current.Name : "無")} → {next.Name}", this);
        Current?.Exit(this);
        Current = next;
        Current.Enter(this);
    }

    public void Wander() => ChangeState(wander);
    public void ChasePlayer() { chase.SetupPlayer(); ChangeState(chase); }
    public void InvestigateSound(Vector3 position) { chase.SetupSound(position); ChangeState(chase); }
    public void Linger(float seconds, bool berserkAfter) { linger.Setup(seconds, berserkAfter); ChangeState(linger); }
    public void CatchPlayer() => ChangeState(caught);
    public void StartBerserk() => berserkTimer = berserkDuration;

    // ───────────────────────── 事件 ─────────────────────────

    /// <summary>偵測二：開門、開櫃子的聲音</summary>
    void OnNoise(Vector3 position)
    {
        if (Current == null || !Current.ReactsToSound) return;
        if (Vector3.Distance(transform.position, position) > hearingRange) return;
        if (!PathNode.InZone(position, zoneRoot)) return; // 只管自己區域的聲音
        InvestigateSound(position);
    }

    /// <summary>偵測三：被馬克杯砸到。秒數統一用 stun.duration（5 秒），不用杯子傳來的</summary>
    public void Stun(float duration)
    {
        if (Current == stun || Current == caught) return;
        ChangeState(stun);
    }

    void OnDayStart(int day)
    {
        bool active = day >= activeFromDay;
        if (gameObject.activeSelf != active) gameObject.SetActive(active);
        if (active)
        {
            if (dayZoneRoots != null && dayZoneRoots.Length > 0)
            {
                int idx = Mathf.Clamp(day - 1, 0, dayZoneRoots.Length - 1);
                if (dayZoneRoots[idx] != null)
                {
                    zoneRoot = dayZoneRoots[idx];
                    Nodes = zoneRoot.GetComponentsInChildren<PathNode>();
                }
            }
            ResetToStart();
        }
    }

    /// <summary>玩家被抓後：不回起點，從現在的位置回去徘徊</summary>
    public void ResumeWander()
    {
        StopAllCoroutines(); // 中斷 Jumpscare
        if (catcher == this) catcher = null;

        // Jumpscare 時 Agent 被關掉、怪物被移到玩家面前 → 從最近的 NavMesh 位置接著走
        Vector3 here = transform.position;
        if (NavMesh.SamplePosition(here, out NavMeshHit hit, 3f, NavMesh.AllAreas)) here = hit.position;
        Agent.enabled = true;
        Agent.Warp(here);

        berserkTimer = 0f;
        sight.Clear();
        ChangeState(wander);
    }

    /// <summary>回到起點重新徘徊（新的一天時自動呼叫）</summary>
    public void ResetToStart()
    {
        StopAllCoroutines();
        if (catcher == this) catcher = null;

        Agent.enabled = true;
        Agent.Warp(startPosition);
        transform.rotation = startRotation;
        berserkTimer = 0f;
        sight.Clear();
        ChangeState(wander);
    }

    public bool TryClaimCatch()
    {
        if (catcher != null) return false;
        catcher = this;
        return true;
    }

    // ───────────────────────── 移動工具（給各狀態用） ─────────────────────────

    public void MoveTo(Vector3 position, float speed)
    {
        if (!Agent.enabled || !Agent.isOnNavMesh) return;
        baseSpeed = speed;
        Agent.speed = baseSpeed * SpeedMultiplier;
        Agent.isStopped = false;
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 15f, NavMesh.AllAreas))
            Agent.SetDestination(hit.position);
    }

    public void StopMoving()
    {
        if (!Agent.enabled || !Agent.isOnNavMesh) return;
        Agent.isStopped = true;
        Agent.ResetPath();
    }

    public bool Arrived()
    {
        if (!Agent.enabled || Agent.pathPending) return false;
        if (Agent.remainingDistance > Agent.stoppingDistance + 0.1f) return false;
        return !Agent.hasPath || Agent.velocity.sqrMagnitude < 0.01f;
    }

    public static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // ───────────────────────── 除錯顯示 ─────────────────────────

    void OnDrawGizmosSelected()
    {
        sight.DrawGizmos(this);
        Gizmos.color = new Color(0f, 1f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, hearingRange);
        if (Application.isPlaying && Current == wander) wander.DrawRouteGizmos();
    }

    void OnDrawGizmos()
    {
#if UNITY_EDITOR
        if (Application.isPlaying && Current != null)
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.3f, Current.Name);
#endif
    }
}

// =====================================================================
// 眼睛
// =====================================================================

[System.Serializable]
public class MonsterSight
{
    [Tooltip("眼睛位置（頭部底下放一個空物件）。沒設就用怪物位置 + 1.6m")]
    public Transform eyes;
    [Range(0f, 360f)] public float viewAngle = 120f;
    public float viewDistance = 10f;
    [Tooltip("會擋視線的圖層（牆、門）")]
    public LayerMask obstacleMask = ~0;
    [Tooltip("幾秒檢查一次")]
    public float checkInterval = 0.1f;

    public bool CanSeePlayer { get; private set; }
    public Vector3 LastSeenPosition { get; private set; }

    float timer;

    public Vector3 EyePosition(MonsterBrain m) => eyes != null ? eyes.position : m.transform.position + Vector3.up * 1.6f;

    public void Tick(MonsterBrain m)
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;

        CanSeePlayer = Check(m);
        if (CanSeePlayer) LastSeenPosition = m.target.position;
    }

    bool Check(MonsterBrain m)
    {
        Transform t = m.target;
        if (t == null || MonsterBrain.PlayerIsCaught || GameManager.PlayerHidden || SafeZone.Contains(t.position)) return false;

        Vector3 eye = EyePosition(m);
        Vector3 toTarget = t.position - eye;
        float dist = toTarget.magnitude;
        if (dist < 0.01f) return true;
        if (dist > viewDistance) return false;
        if (Vector3.Angle(m.transform.forward, toTarget) > viewAngle * 0.5f) return false;

        // 射線打到的第一個東西是玩家自己 → 看得到；是牆 → 看不到
        if (Physics.Raycast(eye, toTarget / dist, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
            return hit.transform.root == t.root;
        return true;
    }

    public void Clear()
    {
        CanSeePlayer = false;
        timer = 0f;
    }

    public void DrawGizmos(MonsterBrain m)
    {
        Vector3 eye = EyePosition(m);
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.8f);
        Gizmos.DrawRay(eye, Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * m.transform.forward * viewDistance);
        Gizmos.DrawRay(eye, Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * m.transform.forward * viewDistance);
        if (Application.isPlaying && m.target != null)
        {
            Gizmos.color = CanSeePlayer ? Color.red : Color.gray;
            Gizmos.DrawLine(eye, m.target.position);
        }
    }
}

// =====================================================================
// 狀態一：徘徊
// 隨機抽一個轉角點當終點 → 列出所有不往回走的路線，隨機挑一條 → 一點一點走 → 到終點停留
// =====================================================================

[System.Serializable]
public class WanderState : IMonsterState
{
    public float speed = 1.5f;
    [Tooltip("走到終點後停留幾秒")]
    public float lingerTime = 3f;

    public PathNode LastNode { get; private set; }

    List<PathNode> route;
    int index;

    public string Name => "徘徊";
    public bool ReactsToPlayer => true;
    public bool ReactsToSound => true;

    public void Enter(MonsterBrain m)
    {
        route = null;
        if (m.Nodes.Length == 0)
        {
            Debug.LogWarning($"[{m.name}] zoneRoot 底下沒有 PathNode", m);
            return;
        }

        // 起點用自己區域裡最近的點：追出區域後也會自己走回來
        PathNode start = PathNode.Nearest(m.Nodes, m.transform.position);
        PathNode goal = PathNode.RandomExcept(m.Nodes, start);
        if (goal == null) goal = start;

        route = PathNode.RandomRoute(start, goal, m.Nodes);
        if (route == null)
        {
            Debug.LogWarning($"[{m.name}] {start.name} 走不到 {goal.name}，檢查 PathNode 的相鄰點", m);
            route = new List<PathNode> { start };
        }

        index = 0;
        m.MoveTo(route[0].transform.position, speed);
    }

    public void Tick(MonsterBrain m)
    {
        if (route == null || !m.Arrived()) return;

        LastNode = route[index];
        index++;
        if (index >= route.Count)
        {
            m.Linger(lingerTime, false);
            return;
        }
        m.MoveTo(route[index].transform.position, speed);
    }

    public void Exit(MonsterBrain m) { }

    public void DrawRouteGizmos()
    {
        if (route == null) return;
        Gizmos.color = Color.red;
        for (int i = 0; i + 1 < route.Count; i++)
            Gizmos.DrawLine(route[i].transform.position + Vector3.up * 0.2f, route[i + 1].transform.position + Vector3.up * 0.2f);
    }
}

// =====================================================================
// 狀態二：追緝（抓玩家／去聲音點）
// 抓玩家：看得到追現在位置，看不到去最後看到的位置；沒偵測到 5 秒就放棄
// 去聲音點：途中看到玩家改追玩家；到了沒發現 → 停留
// =====================================================================

[System.Serializable]
public class ChaseState : IMonsterState
{
    public float speed = 3.5f;
    [Tooltip("沒偵測到玩家幾秒就放棄（躲進安全區也算偵測不到）")]
    public float giveUpTime = 5f;
    [Tooltip("水平距離小於這個值 = 抓到")]
    public float catchDistance = 1.2f;
    [Tooltip("到了聲音位置沒發現玩家，停留幾秒")]
    public float lingerAtSoundTime = 3f;
    public float repathInterval = 0.2f;

    bool targetIsPlayer;
    Vector3 soundPoint;
    float lostTimer;
    float repathTimer;

    public string Name => targetIsPlayer ? "追緝（玩家）" : "追緝（聲音）";
    public bool ReactsToPlayer => false; // 自己處理
    public bool ReactsToSound => false;  // 追緝中不理新的聲音

    public void SetupPlayer() => targetIsPlayer = true;

    public void SetupSound(Vector3 position)
    {
        targetIsPlayer = false;
        soundPoint = position;
    }

    public void Enter(MonsterBrain m)
    {
        lostTimer = 0f;
        repathTimer = 0f;
        if (!targetIsPlayer) m.MoveTo(soundPoint, speed);
    }

    public void Tick(MonsterBrain m)
    {
        bool seen = m.sight.CanSeePlayer && !MonsterBrain.PlayerIsCaught;
        if (seen)
        {
            targetIsPlayer = true;
            lostTimer = 0f;
        }

        if (!targetIsPlayer)
        {
            if (m.Arrived()) m.Linger(lingerAtSoundTime, false);
            return;
        }

        if (seen && MonsterBrain.FlatDistance(m.transform.position, m.target.position) <= catchDistance)
        {
            m.CatchPlayer();
            return;
        }

        if (!seen) lostTimer += Time.deltaTime;
        if (lostTimer >= giveUpTime)
        {
            m.Wander();
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            m.MoveTo(seen ? m.target.position : m.sight.LastSeenPosition, speed);
        }
    }

    public void Exit(MonsterBrain m) { }
}

// =====================================================================
// 狀態三：停留（站著吼叫，時間到回徘徊；吼叫中照樣看得到、聽得到）
// =====================================================================

[System.Serializable]
public class LingerState : IMonsterState
{
    [Tooltip("吼叫動畫的 Trigger 名稱（留空 = 不播；目前 Animator 沒有，站著是 Idle）")]
    public string roarTrigger = "";
    public AudioClip roarClip;

    float duration;
    float timer;
    bool berserkAfter;

    public string Name => berserkAfter ? "停留（暈眩後）" : "停留";
    public bool ReactsToPlayer => true;
    public bool ReactsToSound => true;

    public void Setup(float seconds, bool berserk)
    {
        duration = seconds;
        berserkAfter = berserk;
    }

    public void Enter(MonsterBrain m)
    {
        timer = 0f;
        m.StopMoving();
        if (m.animator != null && !string.IsNullOrEmpty(roarTrigger)) m.animator.SetTrigger(roarTrigger);
        if (m.voiceSource != null && roarClip != null) m.voiceSource.PlayOneShot(roarClip);
    }

    public void Tick(MonsterBrain m)
    {
        timer += Time.deltaTime;
        if (timer >= duration) m.Wander();
    }

    public void Exit(MonsterBrain m)
    {
        if (berserkAfter) m.StartBerserk(); // 暈眩後的停留結束 → 暴走加速
        berserkAfter = false;
    }
}

// =====================================================================
// 狀態四：暈眩（5 秒不動、不偵測 → 停留 2 秒 → 暴走）
// =====================================================================

[System.Serializable]
public class StunState : IMonsterState
{
    [Tooltip("暈眩幾秒")]
    public float duration = 5f;
    [Tooltip("暈眩後停留（吼叫）幾秒，之後暴走")]
    public float lingerAfter = 2f;
    [Tooltip("暈眩動畫的 Trigger 名稱（留空 = 不播；目前 Animator 沒有，站著是 Idle）")]
    public string stunTrigger = "";

    float timer;

    public string Name => "暈眩";
    public bool ReactsToPlayer => false;
    public bool ReactsToSound => false;

    public void Enter(MonsterBrain m)
    {
        timer = 0f;
        m.StopMoving();
        if (m.animator != null && !string.IsNullOrEmpty(stunTrigger)) m.animator.SetTrigger(stunTrigger);
    }

    public void Tick(MonsterBrain m)
    {
        timer += Time.deltaTime;
        if (timer >= duration) m.Linger(lingerAfter, true);
    }

    public void Exit(MonsterBrain m) { }
}

// =====================================================================
// 狀態五：抓到玩家（Jumpscare → GameEvents.PlayerCaught）
// 不轉玩家的鏡頭（VR 會暈），而是把怪物放到玩家正在看的方向
// =====================================================================

[System.Serializable]
public class CaughtState : IMonsterState
{
    [Tooltip("怪物出現在玩家面前多近（公尺）")]
    public float faceDistance = 0.7f;
    [Tooltip("怪物的臉停留幾秒")]
    public float holdTime = 2f;
    [Tooltip("被嚇時鏡頭往 Y 軸抬高幾公尺（配合放大的怪物）")]
    public float liftY = 5f;
    [Tooltip("Jumpscare 動畫的 Trigger 名稱（Animator 的 Attack）")]
    public string jumpscareTrigger = "Attack";
    public AudioClip screamClip;
    [Tooltip("檢查玩家面前是不是牆")]
    public LayerMask wallMask = ~0;

    public string Name => "抓到玩家";
    public bool ReactsToPlayer => false;
    public bool ReactsToSound => false;

    public void Enter(MonsterBrain m)
    {
        m.StopMoving();
        if (!m.TryClaimCatch())
        {
            m.Wander();
            return;
        }
        m.StartCoroutine(Jumpscare(m));
    }

    IEnumerator Jumpscare(MonsterBrain m)
    {
        Transform head = m.target;
        Vector3 savedHeadLocalPos = Vector3.zero;
        bool lifted = false;

        if (head != null)
        {
            Vector3 forward = head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) { forward = head.up; forward.y = 0f; }
            forward.Normalize();

            if (Physics.Raycast(head.position, forward, faceDistance + 0.3f, wallMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 toMonster = m.transform.position - head.position;
                toMonster.y = 0f;
                if (toMonster.sqrMagnitude > 0.001f) forward = toMonster.normalized;
            }

            Vector3 pos = head.position + forward * faceDistance;
            pos.y = m.transform.position.y;

            m.Agent.enabled = false;
            m.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-forward));

            // 不仰頭，改把鏡頭整個人往 Y 軸抬高平視怪物
            savedHeadLocalPos = head.localPosition;
            head.localPosition = savedHeadLocalPos + Vector3.up * liftY;
            lifted = true;
        }

        if (m.animator != null && !string.IsNullOrEmpty(jumpscareTrigger)) m.animator.SetTrigger(jumpscareTrigger);

        // 獨立播放尖叫聲（不被任何 AudioSource 狀態影響）
        if (screamClip != null)
        {
            Vector3 earPos = head != null ? head.position : m.transform.position;
            AudioSource.PlayClipAtPoint(screamClip, earPos, 1f);
            Debug.Log($"[Jumpscare] 播放尖叫：{screamClip.name}");
        }
        else
        {
            Debug.LogWarning("[Jumpscare] Scream Clip 是空的！", m);
        }

        yield return new WaitForSeconds(holdTime);

        if (lifted && head != null)
            head.localPosition = savedHeadLocalPos;

        GameEvents.PlayerCaught();
    }

    public void Tick(MonsterBrain m) { }
    public void Exit(MonsterBrain m) { }
}