using UnityEngine;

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
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.GamePlay.Enable();
        _controls.GamePlay.Interact.performed += _ => TryInteract();
    }

    private void OnDisable()
    {
        _controls.GamePlay.Disable();
    }

    private void Update()
    {
        DetectTarget();
    }

    private void DetectTarget()
    {
        CurrentTarget = null;

        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.TryGetComponent<IInteractable>(out var interactable))
            {
                CurrentTarget = interactable;
            }
            else if (hit.collider.GetComponentInParent<IInteractable>() is { } parentInteractable)
            {
                CurrentTarget = parentInteractable;
            }
        }
    }

    private void TryInteract()
    {
        if (CurrentTarget == null) return;
        CurrentTarget.Interact(this);
    }

    private void OnDrawGizmos()
    {
        if (playerCamera == null) return;
        Gizmos.color = CurrentTarget != null ? Color.green : Color.yellow;
        Gizmos.DrawRay(playerCamera.transform.position, playerCamera.transform.forward * interactDistance);
    }
}