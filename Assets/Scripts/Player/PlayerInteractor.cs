using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 從相機往前做寬射線（SphereCast），打到 IInteractable（門、櫃子、道具）就記下來、顯示提示；按互動鍵呼叫 Interact()。
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("偵測設定")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private float interactRadius = 0.25f;
    [SerializeField] private LayerMask interactLayerMask = ~0;

    public IInteractable CurrentTarget { get; private set; }
    public string CurrentPrompt => CurrentTarget != null ? CurrentTarget.PromptText : string.Empty;

    private PlayerControls _controls;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.GamePlay.Enable();
        _controls.GamePlay.Interact.performed += OnInteract;
    }

    private void OnDisable()
    {
        _controls.GamePlay.Interact.performed -= OnInteract;
        _controls.GamePlay.Disable();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (CurrentTarget != null) CurrentTarget.Interact(this);
    }

    private void Update()
    {
        CurrentTarget = null;
        if (playerCamera == null) return;

        Vector3 origin = playerCamera.transform.position;
        Vector3 dir = playerCamera.transform.forward;

        // 先用細射線精準偵測（避免站在門口或櫃子旁被旁邊牆壁搶走目標）
        if (Physics.Raycast(origin, dir, out RaycastHit hit, interactDistance, interactLayerMask, QueryTriggerInteraction.Ignore))
        {
            IInteractable direct = hit.collider.GetComponentInParent<IInteractable>();
            if (direct != null)
            {
                CurrentTarget = direct;
                return;
            }
        }

        // 沒直接瞄到可互動物件時，改用 SphereCast 寬範圍掃描所有碰到的物體，優先撿道具
        RaycastHit[] hits = Physics.SphereCastAll(origin, interactRadius, dir, interactDistance, interactLayerMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        IInteractable best = null;

        foreach (var h in hits)
        {
            IInteractable cand = h.collider.GetComponentInParent<IInteractable>();
            if (cand != null && h.distance < bestDist)
            {
                bestDist = h.distance;
                best = cand;
            }
        }

        CurrentTarget = best;
    }

    private void OnDrawGizmos()
    {
        if (playerCamera == null) return;
        Gizmos.color = CurrentTarget != null ? Color.green : Color.yellow;
        Vector3 origin = playerCamera.transform.position;
        Vector3 end = origin + playerCamera.transform.forward * interactDistance;
        Gizmos.DrawLine(origin, end);
        Gizmos.DrawWireSphere(end, interactRadius);
    }
}