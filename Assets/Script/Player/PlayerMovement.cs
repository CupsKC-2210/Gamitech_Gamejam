using UnityEngine;
using UnityEngine.InputSystem;

namespace Gamitech.Player
{
    [System.Serializable]
    public struct ArmorWeightProfile
    {
        [Tooltip("Kecepatan gerak horizontal maksimal pada level armor ini.")]
        public float moveSpeed;

        [Tooltip("Kekuatan lompatan ke atas pada level armor ini.")]
        public float jumpForce;

        [Tooltip("Skala gravitasi Rigidbody2D (lebih tinggi = terasa lebih berat).")]
        public float gravityScale;

        [Tooltip("Percepatan gerak di darat (lebih kecil = terasa lebih berat/lamban).")]
        public float acceleration;
    }

    /// <summary>
    /// Mengatur pergerakan platformer 2D pemain yang bobot dan kelincahannya
    /// berubah dinamis mengikuti jumlah armor (0 = paling lincah, 4 = paling berat).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Input (Opsional - otomatis pakai WASD/Arrows/Space/Gamepad)")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Profil Bobot per Level Armor (Index 0 = Tanpa Armor, 4 = Full Armor)")]
        [SerializeField] private ArmorWeightProfile[] weightProfiles = new ArmorWeightProfile[]
        {
            // 0 Armor: Paling ringan & lincah
            new ArmorWeightProfile { moveSpeed = 9.0f, jumpForce = 15.0f, gravityScale = 2.6f, acceleration = 75f },
            // 1 Armor: Ringan
            new ArmorWeightProfile { moveSpeed = 7.4f, jumpForce = 13.2f, gravityScale = 3.0f, acceleration = 60f },
            // 2 Armor: Sedang
            new ArmorWeightProfile { moveSpeed = 5.6f, jumpForce = 10.9f, gravityScale = 3.6f, acceleration = 46f },
            // 3 Armor: Berat
            new ArmorWeightProfile { moveSpeed = 4.7f, jumpForce = 10.0f, gravityScale = 4.1f, acceleration = 35f },
            // 4 Armor: Paling berat & lambat
            new ArmorWeightProfile { moveSpeed = 3.8f, jumpForce = 9.2f,  gravityScale = 4.6f, acceleration = 26f },
        };

        [Header("Ground Check")]
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.7f, 0.15f);
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private LayerMask obstacleLayer;

        [Header("Platformer Feel")]
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.1f;
        [SerializeField] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float knockbackLockDuration = 0.12f;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private PlayerArmor playerArmor;

        private InputAction moveAction;
        private InputAction jumpAction;
        private bool ownsCreatedActions;

        private ArmorWeightProfile activeProfile;
        private float moveInputX;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private float knockbackTimer;
        private bool isGrounded;

        public bool IsGrounded => isGrounded;
        public float FacingDirection { get; private set; } = 1f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            playerArmor = GetComponent<PlayerArmor>();

            rb.freezeRotation = true;

            // Mencegah player menempel di sisi tembok vertikal (tanpa membuat lantai licin seperti es
            // karena kecepatan horizontal dikontrol langsung oleh MoveTowards di FixedUpdate)
            if (bodyCollider != null && bodyCollider.sharedMaterial == null)
            {
                bodyCollider.sharedMaterial = new PhysicsMaterial2D("PlayerZeroFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }

            if (groundLayer == 0)
            {
                int defaultGround = LayerMask.GetMask("Ground");
                if (defaultGround != 0)
                {
                    groundLayer = defaultGround;
                }
            }

            if (obstacleLayer == 0)
            {
                int defaultObstacle = LayerMask.GetMask("Obstacle");
                if (defaultObstacle != 0)
                {
                    obstacleLayer = defaultObstacle;
                }
            }

            SetupInputActions();
            ApplyArmorWeight(weightProfiles.Length - 1);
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
            if (ownsCreatedActions)
            {
                moveAction?.Dispose();
                jumpAction?.Dispose();
            }
        }

        private void Update()
        {
            ReadInput();
            UpdateGroundCheck();
            UpdateJumpTimers();
            HandleFlip();
        }

        private void FixedUpdate()
        {
            // Tetap izinkan pemain melompat saat hurt/knockback agar tidak terjebak di obstacle
            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.fixedDeltaTime;
                TryExecuteJump();
                return;
            }

            ApplyHorizontalMovement();
            TryExecuteJump();
        }

        /// <summary>
        /// Menyesuaikan statistik gerak berdasarkan jumlah armor saat ini.
        /// </summary>
        public void ApplyArmorWeight(int currentArmor)
        {
            if (weightProfiles == null || weightProfiles.Length == 0) return;

            int index = Mathf.Clamp(currentArmor, 0, weightProfiles.Length - 1);
            activeProfile = weightProfiles[index];

            if (rb != null)
            {
                rb.gravityScale = activeProfile.gravityScale;
            }
        }

        /// <summary>
        /// Memberikan dorongan pantulan terarah saat pemain terkena serangan/obstacle.
        /// </summary>
        public void ApplyKnockback(Vector2 sourcePosition, float forceX, float forceY)
        {
            float dirX = transform.position.x >= sourcePosition.x ? 1f : -1f;

            // Jika posisi horizontal hampir tepat sejajar, pantulkan berlawanan arah hadap
            if (Mathf.Abs(transform.position.x - sourcePosition.x) < 0.05f)
            {
                dirX = -FacingDirection;
            }

            knockbackTimer = knockbackLockDuration;
            coyoteCounter = coyoteTime;
            rb.linearVelocity = new Vector2(dirX * forceX, forceY);
        }

        /// <summary>
        /// Memantulkan pemain ke atas (dipakai skrip Enemy saat kepala enemy terinjak).
        /// </summary>
        public void Bounce(float bounceForce)
        {
            knockbackTimer = 0f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceForce);
        }

        /// <summary>
        /// Menghentikan kecepatan pemain saat mati atau respawn.
        /// </summary>
        public void ResetMovement()
        {
            knockbackTimer = 0f;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            moveInputX = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        private void SetupInputActions()
        {
            if (inputActions != null)
            {
                InputActionMap playerMap = inputActions.FindActionMap("Player", false);
                if (playerMap != null)
                {
                    moveAction = playerMap.FindAction("Move", false);
                    jumpAction = playerMap.FindAction("Jump", false);
                }
            }

            if (moveAction != null && jumpAction != null) return;

            // Fallback otomatis jika InputActionAsset belum di-assign di Inspector
            ownsCreatedActions = true;

            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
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

            jumpAction = new InputAction("Jump", InputActionType.Button, expectedControlType: "Button");
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Keyboard>/w");
            jumpAction.AddBinding("<Keyboard>/upArrow");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
        }

        private void ReadInput()
        {
            Vector2 moveVec = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            bool jumpPressedThisFrame = jumpAction != null && jumpAction.WasPressedThisFrame();
            bool jumpReleasedThisFrame = jumpAction != null && jumpAction.WasReleasedThisFrame();

            // Fallback langsung ke Keyboard.current agar A/D/Panah/Spasi selalu terbaca responsif
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float kbX = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbX += 1f;
                if (Mathf.Abs(kbX) > 0.01f)
                {
                    moveVec.x = kbX;
                }

                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                {
                    jumpPressedThisFrame = true;
                }

                if (kb.spaceKey.wasReleasedThisFrame || kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame)
                {
                    jumpReleasedThisFrame = true;
                }
            }

            moveInputX = Mathf.Abs(moveVec.x) > 0.05f ? Mathf.Sign(moveVec.x) * Mathf.Clamp01(Mathf.Abs(moveVec.x)) : 0f;

            if (jumpPressedThisFrame)
            {
                jumpBufferCounter = jumpBufferTime;
            }

            // Variable jump height ala Super Mario: lepas tombol lompat lebih cepat = lompat lebih pendek
            if (jumpReleasedThisFrame && rb.linearVelocity.y > 0f && knockbackTimer <= 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            }
        }

        private void UpdateGroundCheck()
        {
            Vector2 checkCenter = GetGroundCheckPosition();
            LayerMask activeCheckMask = groundLayer;

            // Selama i-frames setelah kena obstacle, izinkan melompat dari atas obstacle agar tidak terjebak
            if (playerArmor != null && playerArmor.IsInvulnerable)
            {
                activeCheckMask |= obstacleLayer;
            }

            isGrounded = Physics2D.OverlapBox(checkCenter, groundCheckSize, 0f, activeCheckMask) != null;

            if (isGrounded && rb.linearVelocity.y <= 0.1f)
            {
                coyoteCounter = coyoteTime;
            }
            else if (!isGrounded)
            {
                coyoteCounter -= Time.deltaTime;
            }
        }

        private void UpdateJumpTimers()
        {
            if (jumpBufferCounter > 0f)
            {
                jumpBufferCounter -= Time.deltaTime;
            }
        }

        private void ApplyHorizontalMovement()
        {
            float targetVelocityX = moveInputX * activeProfile.moveSpeed;
            float newVelocityX = Mathf.MoveTowards(
                rb.linearVelocity.x,
                targetVelocityX,
                activeProfile.acceleration * Time.fixedDeltaTime
            );

            rb.linearVelocity = new Vector2(newVelocityX, rb.linearVelocity.y);
        }

        private void TryExecuteJump()
        {
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                knockbackTimer = 0f;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, activeProfile.jumpForce);
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
            }
        }

        private void HandleFlip()
        {
            if (Mathf.Abs(moveInputX) < 0.05f) return;

            FacingDirection = moveInputX > 0f ? 1f : -1f;
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = FacingDirection < 0f;
            }
        }

        private Vector2 GetGroundCheckPosition()
        {
            if (groundCheckPoint != null)
            {
                return groundCheckPoint.position;
            }

            if (bodyCollider != null)
            {
                Bounds bounds = bodyCollider.bounds;
                return new Vector2(bounds.center.x, bounds.min.y - 0.03f);
            }

            return (Vector2)transform.position + Vector2.down * 0.5f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(GetGroundCheckPosition(), groundCheckSize);
        }
    }
}
