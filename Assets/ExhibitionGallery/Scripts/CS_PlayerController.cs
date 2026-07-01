using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class CS_PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private CharacterController characterController;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Camera")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minPitch = -75f;
    [SerializeField] private float maxPitch = 75f;
    [SerializeField] private float startYaw;
    [SerializeField] private float startPitch;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 2.2f, -4.5f);
    [SerializeField] private float cameraPivotHeight = 1.6f;
    [SerializeField] private float cameraLookDistance = 10f;
    [SerializeField] private float cameraPositionSmooth = 10f;

    [Header("Debug")]
    [SerializeField] private bool enableInputDebugLogs = true;
    [SerializeField] private float inputLogInterval = 0.2f;
    [SerializeField] private bool enableLifecycleDebugLogs = true;
    [SerializeField] private float heartbeatLogInterval = 2f;

    private bool isInputLocked;
    private float yaw;
    private float pitch;
    private float nextInputLogTime;
    private float nextHeartbeatLogTime;
    private float verticalVelocity;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector3 startCameraPosition;
    private Quaternion startCameraRotation;

    private void Awake()
    {
        TryAssignCharacterController();
        TryAssignMainCamera();
        ApplyCursorLockState();
        ApplyStartLook();
        CacheStartState();
        SnapCamera();
        LogLifecycle("Awake");
    }

    private void OnEnable()
    {
        ApplyCursorLockState();
        LogLifecycle("OnEnable");
    }

    private void Start()
    {
        TryAssignCharacterController();
        TryAssignMainCamera();
        ApplyStartLook();
        SnapCamera();
        LogLifecycle("Start");
    }

    private void Update()
    {
        LogHeartbeat();

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        LogInput(horizontal, vertical, mouseX, mouseY);

        if (isInputLocked)
        {
            return;
        }

        // Move the player using old input axes.
        UpdateMovement(horizontal, vertical);
        // Rotate the follow camera using mouse input.
        UpdateLook(mouseX, mouseY);
    }

    private void LateUpdate()
    {
        if (characterController == null)
        {
            TryAssignCharacterController();
        }

        if (cameraRoot == null)
        {
            TryAssignMainCamera();
            if (cameraRoot == null)
            {
                return;
            }
        }

        // Keep the third-person camera behind the player.
        UpdateCameraFollow();
    }

    // Allow other systems to pause player controls.
    public void SetInputLocked(bool shouldLock)
    {
        isInputLocked = shouldLock;
    }

    // Return the player and camera to the saved lobby state.
    public void ResetToLobbyStart()
    {
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.SetPositionAndRotation(startPosition, startRotation);

        if (cameraRoot != null)
        {
            cameraRoot.SetPositionAndRotation(startCameraPosition, startCameraRotation);
            ApplyStartLook();
            SnapCamera();
        }

        if (characterController != null)
        {
            characterController.enabled = true;
        }

        verticalVelocity = 0f;
    }

    private void UpdateMovement(float horizontal, float vertical)
    {
        Vector3 forward = cameraRoot != null ? cameraRoot.forward : transform.forward;
        Vector3 right = cameraRoot != null ? cameraRoot.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = (right * horizontal) + (forward * vertical);
        bool hasMoveInput = moveDirection.sqrMagnitude > 0.0001f;
        if (hasMoveInput)
        {
            moveDirection.Normalize();
        }

        if (hasMoveInput)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (characterController != null && characterController.enabled)
        {
            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -1f;
            }

            verticalVelocity += Physics.gravity.y * Time.deltaTime;

            Vector3 moveDelta = (moveDirection * moveSpeed) + (Vector3.up * verticalVelocity);
            characterController.Move(moveDelta * Time.deltaTime);
            return;
        }

        verticalVelocity = 0f;

        if (!hasMoveInput)
        {
            return;
        }

        transform.position += moveDirection * moveSpeed * Time.deltaTime;
    }

    private void UpdateLook(float mouseX, float mouseY)
    {
        yaw += mouseX * mouseSensitivity;
        pitch -= mouseY * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void UpdateCameraFollow()
    {
        Vector3 pivotPoint = GetCameraPivotPoint();
        Quaternion orbitRotation = Quaternion.Euler(0f, yaw, 0f);
        Quaternion lookRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 targetPosition = pivotPoint + (orbitRotation * cameraOffset);
        Vector3 lookTarget = pivotPoint + (lookRotation * Vector3.forward * cameraLookDistance);
        Quaternion targetRotation = Quaternion.LookRotation(lookTarget - targetPosition, Vector3.up);

        cameraRoot.position = Vector3.Lerp(
            cameraRoot.position,
            targetPosition,
            cameraPositionSmooth * Time.deltaTime);

        cameraRoot.rotation = targetRotation;
    }

    private void SnapCamera()
    {
        if (cameraRoot == null)
        {
            return;
        }

        Vector3 pivotPoint = GetCameraPivotPoint();
        Quaternion orbitRotation = Quaternion.Euler(0f, yaw, 0f);
        Quaternion lookRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 targetPosition = pivotPoint + (orbitRotation * cameraOffset);
        Vector3 lookTarget = pivotPoint + (lookRotation * Vector3.forward * cameraLookDistance);
        Quaternion targetRotation = Quaternion.LookRotation(lookTarget - targetPosition, Vector3.up);
        cameraRoot.SetPositionAndRotation(targetPosition, targetRotation);
    }

    private void TryAssignMainCamera()
    {
        if (cameraRoot == null && Camera.main != null)
        {
            cameraRoot = Camera.main.transform;
        }
    }

    private void TryAssignCharacterController()
    {
        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }
    }

    private void ApplyStartLook()
    {
        yaw = startYaw;
        pitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void ApplyCursorLockState()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private Vector3 GetCameraPivotPoint()
    {
        return transform.position + (Vector3.up * cameraPivotHeight);
    }

    private void CacheStartState()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        startCameraPosition = cameraRoot != null ? cameraRoot.position : Vector3.zero;
        startCameraRotation = cameraRoot != null ? cameraRoot.rotation : Quaternion.identity;
    }

    private void CacheCameraAngles()
    {
        if (cameraRoot == null)
        {
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            return;
        }

        Vector3 euler = cameraRoot.rotation.eulerAngles;
        yaw = euler.y;
        pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void LogInput(float horizontal, float vertical, float mouseX, float mouseY)
    {
        if (!enableInputDebugLogs)
        {
            return;
        }

        bool hasAxisInput = Mathf.Abs(horizontal) > 0.001f || Mathf.Abs(vertical) > 0.001f;
        bool hasMouseInput = Mathf.Abs(mouseX) > 0.001f || Mathf.Abs(mouseY) > 0.001f;
        bool hasKeyEdge =
            Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.S) ||
            Input.GetKeyDown(KeyCode.D);

        if (!hasAxisInput && !hasMouseInput && !hasKeyEdge)
        {
            return;
        }

        if (Time.unscaledTime < nextInputLogTime)
        {
            return;
        }

        nextInputLogTime = Time.unscaledTime + inputLogInterval;

        Debug.Log(
            $"[CS_PlayerController] Input detected | " +
            $"Horizontal: {horizontal:F2}, Vertical: {vertical:F2}, " +
            $"Mouse X: {mouseX:F2}, Mouse Y: {mouseY:F2}, Locked: {isInputLocked}");
    }

    private void LogLifecycle(string phase)
    {
        if (!enableLifecycleDebugLogs)
        {
            return;
        }

        Debug.Log(
            $"[CS_PlayerController] {phase} | " +
            $"Object: {name}, Enabled: {enabled}, ActiveInHierarchy: {gameObject.activeInHierarchy}, " +
            $"Camera Assigned: {cameraRoot != null}, CharacterController Assigned: {characterController != null}");
    }

    private void LogHeartbeat()
    {
        if (!enableLifecycleDebugLogs)
        {
            return;
        }

        if (Time.unscaledTime < nextHeartbeatLogTime)
        {
            return;
        }

        nextHeartbeatLogTime = Time.unscaledTime + heartbeatLogInterval;

        Debug.Log(
            $"[CS_PlayerController] Update heartbeat | " +
            $"Position: {transform.position}, Locked: {isInputLocked}, " +
            $"Camera Assigned: {cameraRoot != null}, CharacterController Assigned: {characterController != null}");
    }
}
