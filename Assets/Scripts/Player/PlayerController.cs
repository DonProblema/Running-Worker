using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace RunningWorker.Gameplay
{
    /// <summary>
    /// Physics and input for the runner: jumping, landing and touching obstacles or food.
    /// What a hit means is decided by the <see cref="GameManager"/>; presentation lives in
    /// <see cref="PlayerFeedback"/>.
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
        private Collider[] colliders;
        private InputAction jumpAction;
        private bool controllable;
        private bool jumpPressed;
        private bool jumpPressedByPointer;
        private bool jumpRequested;

        /// <summary>Raised when input is enabled or disabled: the run started, paused, resumed or ended.</summary>
        public event Action<bool> ControllableChanged;

        public event Action Jumped;
        public event Action Landed;

        /// <summary>Raised with the invulnerability seconds when the player loses a life.</summary>
        public event Action<float> Damaged;

        public event Action Died;

        /// <summary>Raised when the player touches an obstacle; the game decides what it means.</summary>
        public event Action<GameObject> ObstacleHit;

        public event Action<GameObject> Collected;

        public bool IsGrounded { get; private set; } = true;

        public bool IsDead { get; private set; }

        /// <summary>Enables or disables player input; the game manager drives this from the game state.</summary>
        public void SetControllable(bool value)
        {
            bool next = value && !IsDead;
            bool changed = next != controllable;
            controllable = next;
            if (!controllable)
            {
                jumpPressed = false;
                jumpPressedByPointer = false;
                jumpRequested = false;
            }

            if (changed)
            {
                ControllableChanged?.Invoke(controllable);
            }
        }

        /// <summary>The player lost a life: let the obstacle through and play the hurt feedback.</summary>
        public void TakeDamage(GameObject obstacle, float invulnerableSeconds)
        {
            PassThrough(obstacle);
            Damaged?.Invoke(invulnerableSeconds);
        }

        /// <summary>Stops colliding with the obstacle, so it does not block or hit the player again.</summary>
        public void PassThrough(GameObject obstacle)
        {
            if (obstacle == null)
            {
                return;
            }

            foreach (Collider other in obstacle.GetComponentsInChildren<Collider>())
            {
                foreach (Collider own in colliders)
                {
                    Physics.IgnoreCollision(own, other);
                }
            }
        }

        public void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            SetControllable(false);
            Died?.Invoke();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();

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
            jumpPressed = true;
            jumpPressedByPointer |= context.control?.device is Pointer;
        }

        // Late, so the UI module has processed this frame's pointer: a tap on a button must not also jump.
        private void LateUpdate()
        {
            if (!jumpPressed)
            {
                return;
            }

            bool overUi = jumpPressedByPointer && IsPointerOverUi();
            jumpPressed = false;
            jumpPressedByPointer = false;

            if (controllable && IsGrounded && !overUi)
            {
                jumpRequested = true;
            }
        }

        private static bool IsPointerOverUi()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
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

        // Food is a trigger: a solid collider would stop the jump halfway, like hitting a ceiling.
        private void OnTriggerEnter(Collider other)
        {
            GameObject item = other.gameObject;
            if (!item.CompareTag(FoodTag))
            {
                return;
            }

            if (!IsDead)
            {
                Collected?.Invoke(item);
            }

            Destroy(item);
        }

        private void OnCollisionEnter(Collision collision)
        {
            GameObject other = collision.gameObject;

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
                ObstacleHit?.Invoke(other);
            }
        }
    }
}
