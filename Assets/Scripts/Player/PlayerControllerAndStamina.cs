using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerControllerAndStamina : MonoBehaviour
{
    [Header("視角與移動物件")]
    [SerializeField] private Transform yawPivot;
    [SerializeField] private Transform cameraPitchTransform;

    [Header("移動與轉向參數（防暈微調）")]
    [SerializeField] private float walkSpeed = 2.6f;
    [SerializeField] private float sprintSpeed = 4.6f;
    [SerializeField] private float yawTurnSpeed = 100f;
    [SerializeField] private float pitchTurnSpeed = 65f;
    [SerializeField] private float minPitch = -25f;
    [SerializeField] private float maxPitch = 25f;
    [SerializeField] private float lookDeadzone = 0.15f;
    [SerializeField] private float lookSmoothTime = 0.06f;
    [SerializeField] private float gravity = -20f;

    [Header("體力參數")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainPerSec = 25f;
    [SerializeField] private float staminaRegenPerSec = 15f;
    [SerializeField] private float regenDelay = 1.2f;

    [Header("聲音參數")]
    [SerializeField] private float sprintNoiseInterval = 0.5f;

    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsSprinting { get; private set; }

    public static bool InputLocked;
    public bool IsSpeedBoosted => _speedMultiplier > 1.05f;

    private CharacterController _cc;
    private PlayerControls _controls;
    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private Vector2 _smoothedLook;
    private Vector2 _lookSmoothVel;
    private bool _sprintHeld;
    private float _pitch;
    private float _verticalVelocity;
    private float _regenCooldownTimer;
    private float _speedMultiplier = 1f;
    private float _speedBoostTimer;
    private float _sprintNoiseTimer;

    public static bool ExternalHeadTracking;
    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _controls = new PlayerControls();
        CurrentStamina = maxStamina;
    }

    // += 和 -= 成對：用具名函式，不用 lambda（lambda 沒辦法 -=，物件關掉再打開會重複觸發）
    private void OnEnable()
    {
        _controls.GamePlay.Enable();
        _controls.GamePlay.Move.performed += OnMove;
        _controls.GamePlay.Move.canceled += OnMove;
        _controls.GamePlay.Look.performed += OnLook;
        _controls.GamePlay.Look.canceled += OnLook;
        _controls.GamePlay.Sprint.performed += OnSprint;
        _controls.GamePlay.Sprint.canceled += OnSprint;
    }

    private void OnDisable()
    {
        _controls.GamePlay.Move.performed -= OnMove;
        _controls.GamePlay.Move.canceled -= OnMove;
        _controls.GamePlay.Look.performed -= OnLook;
        _controls.GamePlay.Look.canceled -= OnLook;
        _controls.GamePlay.Sprint.performed -= OnSprint;
        _controls.GamePlay.Sprint.canceled -= OnSprint;
        _controls.GamePlay.Disable();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
    }

    private void OnMove(InputAction.CallbackContext ctx) => _moveInput = ctx.canceled ? Vector2.zero : ctx.ReadValue<Vector2>();
    private void OnLook(InputAction.CallbackContext ctx) => _lookInput = ctx.canceled ? Vector2.zero : ctx.ReadValue<Vector2>();
    private void OnSprint(InputAction.CallbackContext ctx) => _sprintHeld = !ctx.canceled;

    private void Update()
    {
        if (InputLocked || MonsterBrain.PlayerIsCaught || ChaseMonster.IsJumpscaring) return;
        HandleSpeedBoost();
        HandleLook();
        HandleStaminaAndMove();
    }

    private void HandleSpeedBoost()
    {
        if (_speedBoostTimer > 0f)
        {
            _speedBoostTimer -= Time.deltaTime;
            if (_speedBoostTimer <= 0f) _speedMultiplier = 1f;
        }
    }

    private void HandleLook()
    {
        Vector2 filteredLook = _lookInput.magnitude < lookDeadzone ? Vector2.zero : _lookInput;
        _smoothedLook = Vector2.SmoothDamp(_smoothedLook, filteredLook, ref _lookSmoothVel, lookSmoothTime);

        if (yawPivot != null)
            yawPivot.Rotate(Vector3.up, _smoothedLook.x * yawTurnSpeed * Time.deltaTime, Space.World);

        if (!ExternalHeadTracking && cameraPitchTransform != null)
        {
            _pitch -= _smoothedLook.y * pitchTurnSpeed * Time.deltaTime;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            cameraPitchTransform.localEulerAngles = new Vector3(_pitch, 0f, 0f);
        }
    }

    private void HandleStaminaAndMove()
    {
        bool wantsMove = _moveInput.sqrMagnitude > 0.01f;
        bool canSprint = _sprintHeld && wantsMove && CurrentStamina > 0.1f;

        if (canSprint)
        {
            IsSprinting = true;
            CurrentStamina = Mathf.Max(0f, CurrentStamina - staminaDrainPerSec * Time.deltaTime);
            _regenCooldownTimer = regenDelay;

            _sprintNoiseTimer -= Time.deltaTime;
            if (_sprintNoiseTimer <= 0f)
            {
                GameEvents.Noise(transform.position);
                _sprintNoiseTimer = sprintNoiseInterval;
            }
        }
        else
        {
            IsSprinting = false;
            _sprintNoiseTimer = 0f;
            if (_regenCooldownTimer > 0f)
                _regenCooldownTimer -= Time.deltaTime;
            else if (CurrentStamina < maxStamina)
                CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenPerSec * Time.deltaTime);
        }

        float finalSpeed = (IsSprinting ? sprintSpeed : walkSpeed) * _speedMultiplier;

        Transform forwardRef = yawPivot != null ? yawPivot : transform;
        Vector3 forward = Vector3.ProjectOnPlane(forwardRef.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(forwardRef.right, Vector3.up).normalized;

        Vector3 moveDir = forward * _moveInput.y + right * _moveInput.x;
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * finalSpeed;
        velocity.y = _verticalVelocity;
        _cc.Move(velocity * Time.deltaTime);
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        _speedMultiplier = multiplier;
        _speedBoostTimer = duration;
    }

    public void RestoreFullStamina()
    {
        CurrentStamina = maxStamina;
        _regenCooldownTimer = 0f;
    }

    public void ResetState()
    {
        _speedMultiplier = 1f;
        _speedBoostTimer = 0f;
        CurrentStamina = maxStamina;
        _regenCooldownTimer = 0f;
        IsSprinting = false;
        _sprintHeld = false;
        _sprintNoiseTimer = 0f;
        _verticalVelocity = 0f;
    }
}
