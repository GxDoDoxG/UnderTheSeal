using UnityEngine;

public interface IStunnable
{
    void Stun(float duration);
}

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ThrownMug : MonoBehaviour
{
    [Header("暈眩與生命週期設定")]
    [SerializeField] private float stunDuration = 3f;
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
        {
            return;
        }

        _hasHit = true;
        Debug.Log($"[馬克杯] 砸中了 {collision.gameObject.name}！");

        IStunnable stunnable = collision.collider.GetComponentInParent<IStunnable>();
        if (stunnable != null)
        {
            stunnable.Stun(stunDuration);
            Debug.Log($"[馬克杯] 觸發暈眩 {stunDuration} 秒：{collision.gameObject.name}");
        }
        else
        {
            Debug.Log("[馬克杯] 目標未實作 IStunnable（測試階段正常，之後接怪物即可暈眩）");
        }
    }
}