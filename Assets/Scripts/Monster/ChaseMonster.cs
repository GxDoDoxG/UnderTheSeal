using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class ChaseMonster : MonoBehaviour
{
    [Tooltip("玩家的頭（相機）。留空 = 自動用 Main Camera")]
    public Transform target;

    [Header("路線")]
    [Tooltip("依序經過的點（空物件，放在地面高度）")]
    public Transform[] route;
    public float speed = 4f;
    [Tooltip("轉向速度（度/秒）")]
    public float turnSpeed = 720f;

    [Header("碰到玩家")]
    [Tooltip("水平距離小於這個值 = 碰到（若改用 BoxCollider Trigger 就設 0）")]
    public float touchDistance = 0f;
    [Tooltip("檢查怪物跟玩家之間是不是牆（取消勾 Player 與 Monster）")]
    public LayerMask wallMask = ~0;
    [Tooltip("呼叫 RestartChase() 後幾秒重新開始追")]
    public float restartDelay = 2f;

    [Header("Jumpscare（放大，不動 Y 軸）")]
    public float jumpscareDistance = 1.2f;
    public float jumpscareHoldTime = 2f;
    public float jumpscareScale = 1.5f;
    public AudioClip screamClip;
    public AudioSource screamSource;
    public static bool IsJumpscaring;

    [Header("事件（Inspector 接）")]
    public UnityEvent onChaseStarted;
    [Tooltip("回到原位時：例如落石 Animator.Rebind")]
    public UnityEvent onChaseReset;
    public UnityEvent onChaseCleared;

    public bool IsRunning { get; private set; }
    public bool IsCleared { get; private set; }

    int index;
    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 startScale;

    void Awake()
    {
        if (target == null && Camera.main != null) target = Camera.main.transform;
        startPosition = transform.position;
        startRotation = transform.rotation;
        startScale = transform.localScale;
    }

    void OnEnable()
    {
        GameEvents.OnChaseCaught += ResetChase;
        GameEvents.OnDayStart += OnDayStart;
    }

    void OnDisable()
    {
        GameEvents.OnChaseCaught -= ResetChase;
        GameEvents.OnDayStart -= OnDayStart;
    }

    void OnDayStart(int day)
    {
        IsCleared = false;
        ResetChase();
    }

    public void StartChase()
    {
        if (IsRunning || IsCleared) return;
        index = 0;
        IsRunning = true;
        onChaseStarted?.Invoke();
    }

    public void RestartChase()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        ResetChase();
        StartCoroutine(StartAfter(restartDelay));
    }

    public void ClearChase()
    {
        StopAllCoroutines();
        IsRunning = false;
        IsCleared = true;
        IsJumpscaring = false;
        transform.localScale = startScale;
        onChaseCleared?.Invoke();
    }

    public void ResetChase()
    {
        StopAllCoroutines();
        IsRunning = false;
        IsJumpscaring = false;
        index = 0;
        transform.SetPositionAndRotation(startPosition, startRotation);
        transform.localScale = startScale;
        onChaseReset?.Invoke();
    }

    IEnumerator StartAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        StartChase();
    }

    public void TriggerCatch()
    {
        if (IsJumpscaring) return;
        IsRunning = false;
        StartCoroutine(JumpscareRoutine());
    }

    IEnumerator JumpscareRoutine()
    {
        IsJumpscaring = true;

        if (target != null)
        {
            Vector3 fwd = target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 pos = target.position + fwd * jumpscareDistance;
            pos.y = transform.position.y;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-fwd));
            transform.localScale = startScale * jumpscareScale;
        }

        if (screamClip != null)
        {
            Vector3 earPos = target != null ? target.position : transform.position;
            AudioSource.PlayClipAtPoint(screamClip, earPos, 1f);
        }
        else if (screamSource != null)
        {
            screamSource.spatialBlend = 0f;
            screamSource.Play();
        }

        yield return new WaitForSeconds(jumpscareHoldTime);

        transform.localScale = startScale;
        IsJumpscaring = false;
        GameEvents.ChaseCaught();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsRunning || IsJumpscaring || GameManager.PlayerHidden) return;
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player")) return;

        // 防穿牆：怪物與玩家之間若有牆則不判死
        if (target != null)
        {
            Vector3 eye = transform.position + Vector3.up * 1.2f;
            if (Physics.Linecast(eye, target.position, wallMask, QueryTriggerInteraction.Ignore))
                return;
        }

        TriggerCatch();
    }

    void Update()
    {
        if (!IsRunning || IsJumpscaring) return;

        if (touchDistance > 0f && target != null && !GameManager.PlayerHidden &&
            MonsterBrain.FlatDistance(transform.position, target.position) <= touchDistance)
        {
            TriggerCatch();
            return;
        }

        if (route == null || index >= route.Length) return;

        Vector3 next = route[index].position;
        transform.position = Vector3.MoveTowards(transform.position, next, speed * Time.deltaTime);

        Vector3 dir = next - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);

        if ((transform.position - next).sqrMagnitude < 0.0025f) index++;
    }

    void OnDrawGizmos()
    {
        if (route == null) return;
        Gizmos.color = Color.magenta;
        Vector3 prev = transform.position;
        foreach (var p in route)
        {
            if (p == null) continue;
            Gizmos.DrawLine(prev, p.position);
            Gizmos.DrawSphere(p.position, 0.15f);
            prev = p.position;
        }
    }
}