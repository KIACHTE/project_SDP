using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves a capsule using CharacterController and the Unity Input System.
/// Supports WASD / Arrow keys / Gamepad left stick for movement and Space / Gamepad South for jumping.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerCapsuleController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float jumpHeight = 1.25f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Optional Input Actions (auto-bound if left empty)")]
    [SerializeField] private InputActionReference moveActionReference;
    [SerializeField] private InputActionReference jumpActionReference;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction jumpAction;
    private bool ownsMoveAction;
    private bool ownsJumpAction;
    private Vector3 velocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        InitializeActions();
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
    }

    private void OnDestroy()
    {
        if (ownsMoveAction)
        {
            moveAction?.Dispose();
        }

        if (ownsJumpAction)
        {
            jumpAction?.Dispose();
        }
    }

    private void Update()
    {
        bool isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        Vector3 moveDirection = GetMoveDirection(input);

        if (moveDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (isGrounded && jumpAction != null && jumpAction.WasPressedThisFrame())
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 totalMotion = (moveDirection * moveSpeed + new Vector3(0f, velocity.y, 0f)) * Time.deltaTime;
        controller.Move(totalMotion);
    }

    private void InitializeActions()
    {
        if (moveActionReference != null && moveActionReference.action != null)
        {
            moveAction = moveActionReference.action;
            ownsMoveAction = false;
        }
        else
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
            ownsMoveAction = true;
        }

        if (jumpActionReference != null && jumpActionReference.action != null)
        {
            jumpAction = jumpActionReference.action;
            ownsJumpAction = false;
        }
        else
        {
            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
            ownsJumpAction = true;
        }
    }

    private static Vector3 GetMoveDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        Camera mainCamera = Camera.main;
        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;

        if (mainCamera != null)
        {
            Vector3 camForward = mainCamera.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.001f)
            {
                forward = camForward.normalized;
            }

            Vector3 camRight = mainCamera.transform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude > 0.001f)
            {
                right = camRight.normalized;
            }
        }

        Vector3 direction = forward * input.y + right * input.x;
        return direction.sqrMagnitude > 1f ? direction.normalized : direction;
    }
}
