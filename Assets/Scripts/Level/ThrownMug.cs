using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ThrownMug : MonoBehaviour
{
    [Header("暈眩與生命週期設定")]
    [SerializeField] private float stunDuration = 5f;
    [SerializeField] private float lifeTime = 5f;

    private Rigidbody _rb;
    private Collider _col;
    private GameObject _owner;
    private bool _hasHit;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _col = GetComponent<Collider>();
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector3 direction, float force, GameObject owner)
    {
        _owner = owner;

        // 關鍵：物理上完全忽略玩家自己（包含所有子物件 collider）
        if (_owner != null && _col != null)
        {
            foreach (var oc in _owner.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(_col, oc, true);
        }

        if (_rb != null)
        {
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.linearVelocity = Vector3.zero;
            // 用 VelocityChange，不受 Mass 影響一定飛得遠
            _rb.AddForce(direction.normalized * force, ForceMode.VelocityChange);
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

        // 撞到東西就消失，不會卡在路上擋人
        Destroy(gameObject);
    }
}