using UnityEngine;

/// <summary>
/// 丟出去的馬克杯：撞到實作 IStunnable 的東西（怪物）就呼叫 Stun()，5 秒後自己消失。
/// IStunnable 定義在 Core/GameCore.cs。
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ThrownMug : MonoBehaviour
{
    [Header("暈眩與生命週期設定")]
    [SerializeField] private float stunDuration = 5f;
    [SerializeField] private float lifeTime = 5f;

    private Rigidbody _rb;
    private GameObject _owner;
    private bool _hasHit;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector3 direction, float force, GameObject owner)
    {
        _owner = owner;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.AddForce(direction.normalized * force, ForceMode.Impulse);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_hasHit) return;
        if (_owner != null && (collision.gameObject == _owner || collision.transform.IsChildOf(_owner.transform)))
            return;

        _hasHit = true;

        IStunnable stunnable = collision.collider.GetComponentInParent<IStunnable>();
        if (stunnable != null)
        {
            stunnable.Stun(stunDuration);
            Debug.Log($"[馬克杯] 砸中 {collision.gameObject.name}，暈眩 {stunDuration} 秒");
        }
    }
}
