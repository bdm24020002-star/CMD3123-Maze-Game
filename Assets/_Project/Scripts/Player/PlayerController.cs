using MazeGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeGame.Player
{
    /// <summary>
    /// Third-person movement using a CharacterController and the new Input System.
    /// Movement is relative to the camera, so "up" always moves away from the camera.
    ///
    /// Setup: tag the player object "Player", add a CharacterController, add this script.
    /// Mobile: an On-Screen Stick bound to &lt;Gamepad&gt;/leftStick drives the same Move action,
    /// and an On-Screen Button bound to &lt;Gamepad&gt;/buttonSouth drives Sprint.
    ///
    /// Owner: Nicole. This is a working starting point; tune it, add animation, footsteps, etc.
    /// Report: compare CharacterController with Rigidbody-based movement.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 6f;
        [Tooltip("Degrees per second the character turns to face its movement direction.")]
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float gravity = -20f;

        [Header("References")]
        [Tooltip("Leave empty to use the Main Camera.")]
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Optional. Needs a float parameter named \"Speed\".")]
        [SerializeField] private Animator animator;

        [Header("Input (default bindings are added automatically if empty)")]
        [SerializeField] private InputAction moveAction =
            new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        [SerializeField] private InputAction sprintAction =
            new InputAction("Sprint", InputActionType.Button);

        /// <summary>True while sprinting. Useful for an enemy that hunts by sound.</summary>
        public bool IsSprinting { get; private set; }
        /// <summary>Current horizontal speed in metres per second.</summary>
        public float CurrentSpeed { get; private set; }

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private CharacterController controller;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            AddDefaultBindings();
        }

        private void OnEnable()
        {
            moveAction.Enable();
            sprintAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            sprintAction.Disable();
        }

        private void Update()
        {
            bool canMove = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            if (!canMove)
            {
                CurrentSpeed = 0f;
                UpdateAnimator();
                return;
            }

            Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            Vector3 move = GetCameraRelativeDirection(input);

            IsSprinting = sprintAction.IsPressed() && move.sqrMagnitude > 0.01f;
            float speed = IsSprinting ? sprintSpeed : walkSpeed;

            if (move.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            // Keep the controller pressed to the ground, then apply gravity.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * speed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            Vector3 horizontal = controller.velocity;
            horizontal.y = 0f;
            CurrentSpeed = horizontal.magnitude;
            UpdateAnimator();
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (cameraTransform == null)
                return new Vector3(input.x, 0f, input.y);

            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            // A camera looking straight down has no flat forward; use its up vector instead.
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.ProjectOnPlane(cameraTransform.up, Vector3.up);
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            return forward * input.y + right * input.x;
        }

        private void UpdateAnimator()
        {
            if (animator != null) animator.SetFloat(SpeedHash, CurrentSpeed);
        }

        private void AddDefaultBindings()
        {
            if (moveAction.bindings.Count == 0)
            {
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
                moveAction.AddBinding("<Gamepad>/leftStick"); // also used by the mobile On-Screen Stick
            }

            if (sprintAction.bindings.Count == 0)
            {
                sprintAction.AddBinding("<Keyboard>/leftShift");
                sprintAction.AddBinding("<Gamepad>/buttonSouth"); // also used by a mobile On-Screen Button
            }
        }
    }
}
