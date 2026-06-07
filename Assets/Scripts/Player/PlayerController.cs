using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float jumpHeight = 1.5f;
    public float gravity = -9.81f;
    
    [Header("Look Settings")]
    public float lookSensitivity = 2f;

    [Header("Swimming Settings")]
    public float swimSpeed = 3f;
    public float sinkSpeed = -3f;        // How fast player sinks in water
    public float swimUpSpeed = 4f;        // How fast player swims up (Space key)
    public float waterDrag = 0.92f;       // Slows down movement in water
    public float lavaDamageRate = 10f;    // Damage per second in lava

    [Header("Input Actions")]
    public InputActionReference moveAction;
    public InputActionReference lookAction;
    public InputActionReference jumpAction;
    public InputActionReference sprintAction;

    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;
    private Transform cameraTransform;
    private float xRotation = 0f;

    // Liquid state
    private bool isInWater = false;
    private bool isInLava = false;
    private WorldGenerator worldGen;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        Camera cam = GetComponentInChildren<Camera>();
        if (cam != null)
        {
            cameraTransform = cam.transform;
        }
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Start()
    {
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cameraTransform = cam.transform;
            }
        }
        
        worldGen = FindAnyObjectByType<WorldGenerator>();
    }

    void Update()
    {
        CheckLiquidState();
        HandleLook();
        HandleMovement();
    }

    /// <summary>
    /// Check if player's feet or body are inside water or lava.
    /// </summary>
    void CheckLiquidState()
    {
        isInWater = false;
        isInLava = false;

        if (worldGen == null || worldGen.biomeGenerator == null) return;

        // Check at player's feet position
        int px = Mathf.FloorToInt(transform.position.x);
        int py = Mathf.FloorToInt(transform.position.y);
        int pz = Mathf.FloorToInt(transform.position.z);

        // Check feet and body level
        for (int checkY = py; checkY <= py + 1; checkY++)
        {
            byte blockAtPlayer = worldGen.GetBlock(px, checkY, pz);

            if (blockAtPlayer == (byte)BlockID.Water)
                isInWater = true;
            else if (blockAtPlayer == (byte)BlockID.Lava)
                isInLava = true;
        }
    }

    void HandleLook()
    {
        float mouseX = 0f;
        float mouseY = 0f;

        if (lookAction != null && lookAction.action != null)
        {
            Vector2 lookInput = lookAction.action.ReadValue<Vector2>();
            mouseX = lookInput.x * lookSensitivity * Time.deltaTime;
            mouseY = lookInput.y * lookSensitivity * Time.deltaTime;
        }
        else if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            mouseX = delta.x * (lookSensitivity * 0.05f);
            mouseY = delta.y * (lookSensitivity * 0.05f);
        }

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleMovement()
    {
        isGrounded = controller.isGrounded;

        // ─── Get Input ───
        Vector2 moveInput = Vector2.zero;
        bool isSprinting = false;
        bool isJumping = false;

        if (moveAction != null && moveAction.action != null)
        {
            moveInput = moveAction.action.ReadValue<Vector2>();
            isSprinting = sprintAction != null && sprintAction.action.IsPressed();
            isJumping = jumpAction != null && jumpAction.action.IsPressed(); // IsPressed for continuous swim
        }
        else if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;

            isSprinting = Keyboard.current.leftShiftKey.isPressed;
            isJumping = Keyboard.current.spaceKey.isPressed; // Hold Space to swim up
        }

        // ─── SWIMMING MODE (Water or Lava) ───
        if (isInWater || isInLava)
        {
            // Horizontal movement (slower in liquid)
            Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
            float liquidSpeed = isInLava ? swimSpeed * 0.5f : swimSpeed; // Even slower in lava
            controller.Move(move * liquidSpeed * Time.deltaTime);

            // Vertical: sink naturally, swim up with Space
            if (isJumping)
            {
                // Swim upward
                velocity.y = Mathf.Lerp(velocity.y, swimUpSpeed, Time.deltaTime * 5f);
            }
            else
            {
                // Sink slowly
                velocity.y = Mathf.Lerp(velocity.y, sinkSpeed, Time.deltaTime * 3f);
            }

            // Apply water drag (slows down all velocity)
            velocity.y *= waterDrag;

            controller.Move(velocity * Time.deltaTime);
            return; // Skip normal movement
        }

        // ─── NORMAL GROUND MODE ───
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        Vector3 groundMove = transform.right * moveInput.x + transform.forward * moveInput.y;
        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

        controller.Move(groundMove * currentSpeed * Time.deltaTime);

        if (isJumping && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void OnEnable()
    {
        if (moveAction != null) moveAction.action.Enable();
        if (lookAction != null) lookAction.action.Enable();
        if (jumpAction != null) jumpAction.action.Enable();
        if (sprintAction != null) sprintAction.action.Enable();
    }

    void OnDisable()
    {
        if (moveAction != null) moveAction.action.Disable();
        if (lookAction != null) lookAction.action.Disable();
        if (jumpAction != null) jumpAction.action.Disable();
        if (sprintAction != null) sprintAction.action.Disable();
    }
}
