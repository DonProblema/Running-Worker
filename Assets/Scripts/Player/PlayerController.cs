using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Physics and input for the runner: jumping, landing, crashing and collecting.
    /// Presentation (animation, particles, audio) lives in <see cref="PlayerFeedback"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        private const string JumpActionPath = "Gameplay/Jump";
        private const string GroundTag = "Ground";
        private const string ObstacleTag = "Obstacle";
        private const string FoodTag = "Food";

        [SerializeField] private InputActionAsset actions;
        [SerializeField, Min(0f)] private float jumpForce = 550f;

        [Tooltip("Gravity scale applied to this body only, so other rigidbodies keep normal gravity.")]
        [FormerlySerializedAs("gravityModifier")]
        [SerializeField, Min(0f)] private float gravityMultiplier = 1.5f;

        private Rigidbody body;
        private InputAction jumpAction;
        private bool controllable;
        private bool jumpRequested;

        public event Action Jumped;
        public event Action Landed;
        public event Action Crashed;
        public event Action<GameObject> Collected;

        public bool IsGrounded { get; private set; } = true;

        public bool IsDead { get; private set; }

        /// <summary>Enables or disables player input; the game manager drives this from the game state.</summary>
        public void SetControllable(bool value)
        {
            controllable = value && !IsDead;
            if (!controllable)
            {
                jumpRequested = false;
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();

            if (actions == null)
            {
                throw new InvalidOperationException($"{nameof(PlayerController)} needs an input actions asset.");
            }

            jumpAction = actions.FindAction(JumpActionPath, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            jumpAction.performed += OnJumpPerformed;
            jumpAction.Enable();
        }

        private void OnDisable()
        {
            jumpAction.performed -= OnJumpPerformed;
            jumpAction.Disable();
        }

        private void FixedUpdate()
        {
            if (gravityMultiplier != 1f && body.useGravity)
            {
                body.AddForce(Physics.gravity * (gravityMultiplier - 1f), ForceMode.Acceleration);
            }

            if (jumpRequested)
            {
                jumpRequested = false;
                Jump();
            }
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (controllable && IsGrounded)
            {
                jumpRequested = true;
            }
        }

        private void Jump()
        {
            if (!controllable || !IsGrounded)
            {
                return;
            }

            body.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            IsGrounded = false;
            Jumped?.Invoke();
        }

        private void OnCollisionEnter(Collision collision)
        {
            GameObject other = collision.gameObject;

            if (other.CompareTag(FoodTag))
            {
                Collect(other);
                return;
            }

            if (IsDead)
            {
                return;
            }

            if (other.CompareTag(GroundTag))
            {
                if (!IsGrounded)
                {
                    IsGrounded = true;
                    Landed?.Invoke();
                }
            }
            else if (other.CompareTag(ObstacleTag))
            {
                Crash();
            }
        }

        private void Collect(GameObject item)
        {
            if (!IsDead)
            {
                Collected?.Invoke(item);
            }

            Destroy(item);
        }

        private void Crash()
        {
            IsDead = true;
            SetControllable(false);
            Crashed?.Invoke();
        }
    }
}
