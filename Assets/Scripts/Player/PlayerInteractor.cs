using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 從相機往前射線，打到 IInteractable（門、櫃子、道具）就記下來、顯示提示；按互動鍵就呼叫它的 Interact()。
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("偵測設定")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 2.2f;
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

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask, QueryTriggerInteraction.Ignore))
            CurrentTarget = hit.collider.GetComponentInParent<IInteractable>(); // 包含自己
    }

    private void OnDrawGizmos()
    {
        if (playerCamera == null) return;
        Gizmos.color = CurrentTarget != null ? Color.green : Color.yellow;
        Gizmos.DrawRay(playerCamera.transform.position, playerCamera.transform.forward * interactDistance);
    }
}
