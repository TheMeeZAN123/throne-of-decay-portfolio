using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    [Header("Player")]
    public float MoveSpeed = 2.0f;
    public float SprintSpeed = 5.335f;
    [Range(0.0f, 0.3f)] public float RotationSmoothTime = 0.12f;
    public float SpeedChangeRate = 10.0f;

    public float JumpHeight = 1.2f;
    public float Gravity = -15.0f;

    public float JumpTimeout = 0.50f;
    public float FallTimeout = 0.15f;

    [Header("Grounding")]
    public bool Grounded = true;
    public float GroundedOffset = -4.0f;
    public float GroundedRadius = 0.28f;
    public LayerMask GroundLayers;

    [Header("Camera")]
    public GameObject CinemachineCameraTarget;
    public float TopClamp = 70.0f;
    public float BottomClamp = -30.0f;
    public float CameraAngleOverride = 0f;
    public bool LockCameraPosition = false;

    [Header("Input Settings")]
    public float MouseSensitivity = 1.0f;

    public Vector3 LastMoveDirection { get; private set; }
    public bool CanMoveOverride { get; set; } = true;
    public float SprintStaminaPerSecond = 10f;

    // internal variables
    private float _cinemachineTargetYaw;
    private float _cinemachineTargetPitch;

    private float _speed;
    private float _animationBlend;
    private float _targetRotation = 0.0f;
    private float _rotationVelocity;
    private float _verticalVelocity;
    private float _terminalVelocity = 53.0f;

    private float _jumpTimeoutDelta;
    private float _fallTimeoutDelta;

    private CharacterController _controller;
    private Animator _animator;
    private GameObject _mainCamera;
    private Stamina _stamina;

    private int _animIDSpeed;
    private int _animIDGrounded;
    private int _animIDJump;
    private int _animIDFreeFall;
    private int _animIDMotionSpeed;

    private bool _hasAnimator;
    private const float _threshold = 0.01f;

    private void Awake()
    {
        if (_mainCamera == null)
            _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
    }

    private void Start()
    {
        _controller = GetComponent<CharacterController>();
        _hasAnimator = TryGetComponent(out _animator);
        _stamina = GetComponent<Stamina>();

        // Pull persisted sensitivity (if available) so camera speed matches the options menu.
        var settings = GameSettings.Instance ?? GameSettings.EnsureExists();
        if (settings != null)
            MouseSensitivity = settings.MouseSensitivity;

        if (CinemachineCameraTarget != null)
            _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;

        AssignAnimationIDs();

        _jumpTimeoutDelta = JumpTimeout;
        _fallTimeoutDelta = FallTimeout;

        // Lock and hide cursor for better gameplay experience
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
    }

    private void Update()
    {
        // Toggle cursor lock with Escape key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = Cursor.lockState == CursorLockMode.Locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = !Cursor.visible;
        }

        GroundedCheck();
        JumpAndGravity();
        Move();
    }

    private void LateUpdate()
    {
        CameraRotation();
    }

    private void AssignAnimationIDs()
    {
        _animIDSpeed = Animator.StringToHash("Speed");
        _animIDGrounded = Animator.StringToHash("Grounded");
        _animIDJump = Animator.StringToHash("Jump");
        _animIDFreeFall = Animator.StringToHash("FreeFall");
        _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
    }

    private void GroundedCheck()
    {
        Vector3 spherePos = new Vector3(transform.position.x,
                                        transform.position.y - GroundedOffset,
                                        transform.position.z);

        Grounded = Physics.CheckSphere(spherePos, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);

        if (_hasAnimator)
        {
            _animator.SetBool(_animIDGrounded, Grounded);
            
            // Reset FreeFall when grounded
            if (Grounded)
            {
                _animator.SetBool(_animIDFreeFall, false);
            }
        }
    }

    private void CameraRotation()
    {
        if (LockCameraPosition)
            return;

        // Get mouse input
        float mouseX = Input.GetAxis("Mouse X") * MouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * MouseSensitivity;

        if (Mathf.Abs(mouseX) >= _threshold || Mathf.Abs(mouseY) >= _threshold)
        {
            _cinemachineTargetYaw += mouseX;
            _cinemachineTargetPitch -= mouseY; // Inverted for natural camera control
        }

        _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
        _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

        if (CinemachineCameraTarget != null)
        {
            CinemachineCameraTarget.transform.rotation =
                Quaternion.Euler(_cinemachineTargetPitch + CameraAngleOverride,
                                 _cinemachineTargetYaw, 0f);
        }
    }

    private void Move()
    {
        if (_stamina != null && _stamina.IsExhausted)
        {
            // immobile while exhausted; still allow gravity
            LastMoveDirection = Vector3.zero;
            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, 0f);
                _animator.SetFloat(_animIDMotionSpeed, 0f);
            }
            _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
            return;
        }

        // Get movement input from WASD/Arrow keys
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        Vector2 moveInput = new Vector2(horizontal, vertical);

        // Get sprint input (Left Shift)
        bool sprintInput = Input.GetKey(KeyCode.LeftShift) && CanMoveOverride;

        float targetSpeed = sprintInput ? SprintSpeed : MoveSpeed;

        if (moveInput == Vector2.zero) 
            targetSpeed = 0f;

        float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0, _controller.velocity.z).magnitude;

        float speedOffset = 0.1f;
        float inputMagnitude = moveInput.magnitude;

        if (currentHorizontalSpeed < targetSpeed - speedOffset ||
            currentHorizontalSpeed > targetSpeed + speedOffset)
        {
            _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);
            _speed = Mathf.Round(_speed * 1000f) / 1000f;
        }
        else
        {
            _speed = targetSpeed;
        }

        _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
        if (_animationBlend < 0.01f) _animationBlend = 0f;

        Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;

        if (moveInput != Vector2.zero)
        {
            float cameraYaw = _mainCamera != null ? _mainCamera.transform.eulerAngles.y : transform.eulerAngles.y;
            _targetRotation = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + cameraYaw;

            float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation,
                                                   ref _rotationVelocity, RotationSmoothTime);

            transform.rotation = Quaternion.Euler(0f, rotation, 0f);
        }

        Vector3 targetDir = Quaternion.Euler(0f, _targetRotation, 0f) * Vector3.forward;
        LastMoveDirection = targetDir.normalized * inputMagnitude;

        // drain stamina for sprinting
        if (_stamina != null && sprintInput && targetSpeed > MoveSpeed * 0.5f)
        {
            bool ok = _stamina.Use(SprintStaminaPerSecond * Time.deltaTime);
            if (!ok)
            {
                sprintInput = false;
                targetSpeed = MoveSpeed;
            }
        }

        if (!CanMoveOverride)
        {
            targetSpeed = 0f;
            LastMoveDirection = Vector3.zero;
            _speed = 0f;
            _animationBlend = 0f;
        }

        _controller.Move(targetDir.normalized * (_speed * Time.deltaTime)
                        + new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);

        if (_hasAnimator)
        {
            _animator.SetFloat(_animIDSpeed, _animationBlend);
            _animator.SetFloat(_animIDMotionSpeed, inputMagnitude);
        }
    }

    private void JumpAndGravity()
    {
        if (Grounded)
        {
            _fallTimeoutDelta = FallTimeout;

            if (_hasAnimator)
            {
                _animator.SetBool(_animIDJump, false);
                _animator.SetBool(_animIDFreeFall, false);
            }

            if (_verticalVelocity < 0f)
                _verticalVelocity = -2f;

            // Jump input (Space bar or controller button)
            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump")) && _jumpTimeoutDelta <= 0f)
            {
                _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);

                if (_hasAnimator)
                    _animator.SetBool(_animIDJump, true);
            }

            if (_jumpTimeoutDelta >= 0f)
                _jumpTimeoutDelta -= Time.deltaTime;
        }
        else
        {
            _jumpTimeoutDelta = JumpTimeout;

            if (_fallTimeoutDelta >= 0f)
            {
                _fallTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                if (_hasAnimator)
                    _animator.SetBool(_animIDFreeFall, true);
            }
        }

        if (_verticalVelocity < _terminalVelocity)
            _verticalVelocity += Gravity * Time.deltaTime;
    }

    private static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360f) angle += 360f;
        if (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }
}
