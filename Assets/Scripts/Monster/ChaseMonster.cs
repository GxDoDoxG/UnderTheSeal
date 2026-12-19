using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 追逐戰專用怪物（放在長廊起點後面，跟巡邏怪無關）。
///   GameManager 傳送玩家到長廊後呼叫 RestartChase()：回原位，restartDelay 秒後開始往前
///   沿 route 固定速度往前（長廊是直的話，route 只要放一個終點），走到最後一個點就停
///   碰到玩家 → GameEvents.ChaseCaught() → GameManager 把玩家送回長廊起點，整段重來
///   ClearChase()：過關（GameManager.Escape 會呼叫）
/// </summary>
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
    [Tooltip("水平距離小於這個值 = 碰到")]
    public float touchDistance = 1f;
    [Tooltip("呼叫 RestartChase() 後幾秒重新開始追")]
    public float restartDelay = 2f;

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

    void Awake()
    {
        if (target == null && Camera.main != null) target = Camera.main.transform;
        startPosition = transform.position;
        startRotation = transform.rotation;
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
        ResetChase();
        StartCoroutine(StartAfter(restartDelay));
    }

    public void ClearChase()
    {
        StopAllCoroutines();
        IsRunning = false;
        IsCleared = true;
        onChaseCleared?.Invoke();
    }

    /// <summary>回原位、停下</summary>
    public void ResetChase()
    {
        StopAllCoroutines();
        IsRunning = false;
        index = 0;
        transform.SetPositionAndRotation(startPosition, startRotation);
        onChaseReset?.Invoke();
    }

    IEnumerator StartAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        StartChase();
    }

    void Update()
    {
        if (!IsRunning) return;

        // 碰到玩家 = 死亡
        if (target != null && !GameManager.PlayerHidden &&
            MonsterBrain.FlatDistance(transform.position, target.position) <= touchDistance)
        {
            IsRunning = false;
            GameEvents.ChaseCaught(); // 會觸發 ResetChase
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
