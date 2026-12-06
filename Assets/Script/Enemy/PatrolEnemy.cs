using System.Collections;
using Gamitech.Player;
using UnityEngine;

namespace Gamitech.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PatrolEnemy : MonoBehaviour
    {
        [Header("Patroli")]
        [Tooltip("Kecepatan dalam unit dunia per detik.")]
        [SerializeField, Min(0f)] private float kecepatan = 1.5f;
        [Tooltip("Jarak dalam unit dunia dari posisi awal ke ujung kiri.")]
        [SerializeField, Min(0f)] private float jarakKiri = 2f;
        [Tooltip("Jarak dalam unit dunia dari posisi awal ke ujung kanan.")]
        [SerializeField, Min(0f)] private float jarakKanan = 2f;
        [SerializeField] private bool mulaiKeKanan = true;
        [Tooltip("Lama berhenti di tiap ujung, dalam detik.")]
        [SerializeField, Min(0f)] private float jedaBalik = 0.25f;

        [Header("Deteksi Tembok")]
        [SerializeField] private bool deteksiTembok = true;
        [Tooltip("Layer tembok yang membuat enemy putar balik (default: Ground + Obstacle).")]
        [SerializeField] private LayerMask wallLayer;
        [Tooltip("Jarak sensor di depan sisi badan enemy untuk mendeteksi tembok.")]
        [SerializeField, Min(0.01f)] private float jarakDeteksiTembok = 0.08f;

        [Header("Deteksi Lubang / Batas Platform")]
        [SerializeField] private bool deteksiJurang = true;
        [Tooltip("Layer tanah pijakan enemy (default: Ground).")]
        [SerializeField] private LayerMask groundLayer;
        [Tooltip("Jarak offset di depan sisi badan untuk mengecek apakah di bawah masih ada tanah.")]
        [SerializeField, Min(0.01f)] private float offsetDepanJurang = 0.06f;
        [Tooltip("Panjang sensor ke bawah dari kaki enemy untuk mendeteksi tanah.")]
        [SerializeField, Min(0.05f)] private float jarakDeteksiJurang = 0.35f;

        [Header("Visual & Injakan")]
        [SerializeField] private bool spriteAsliHadapKanan = true;
        [Tooltip("Kecepatan vertikal player setelah menginjak kepala enemy.")]
        [SerializeField, Min(0f)] private float pantulan = 7f;
        [Tooltip("Durasi animasi kematian sebelum musuh menghilang.")]
        [SerializeField, Min(0f)] private float deathAnimDelay = 0.34f;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip stompSfx;
        [SerializeField] private AudioClip stoneBreakSfx;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private SpriteRenderer spriteRenderer;
        private Animator animator;

        private Vector2 origin;
        private bool movingRight;
        private float waitRemaining;
        private bool defeated;
        private PlayerArmor stompingPlayer;

        private void Respawn()
        {
            StopAllCoroutines();
            if (stompingPlayer != null)
            {
                stompingPlayer.onPlayerDied.RemoveListener(Respawn);
                stompingPlayer = null;
            }
            transform.position = new Vector3(origin.x, origin.y, transform.position.z);
            movingRight = mulaiKeKanan;
            waitRemaining = 0f;
            defeated = false;
            body.simulated = true;
            if (bodyCollider != null) bodyCollider.enabled = true;
            UpdateVisualFlip();
            gameObject.SetActive(true);
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.ResetTrigger(DieHash);
                animator.SetBool(IsWalkingHash, false);
                animator.Rebind();
                animator.Update(0f);
            }
        }

        private void OnDestroy()
        {
            if (stompingPlayer != null)
                stompingPlayer.onPlayerDied.RemoveListener(Respawn);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            origin = body.position;
            movingRight = mulaiKeKanan;
            UpdateVisualFlip();

            if (groundLayer == 0)
            {
                int ground = LayerMask.GetMask("Ground");
                if (ground != 0) groundLayer = ground;
            }

            if (wallLayer == 0)
            {
                int mask = LayerMask.GetMask("Ground", "Obstacle");
                if (mask != 0) wallLayer = mask;
            }
        }

        private void FixedUpdate()
        {
            if (defeated) return;

            if (waitRemaining > 0f)
            {
                waitRemaining -= Time.fixedDeltaTime;
                SetWalkingAnimator(false);
                return;
            }

            float dir = movingRight ? 1f : -1f;
            if ((deteksiTembok && HasWallAhead(dir)) || (deteksiJurang && IsAtPlatformEdge(dir)))
            {
                TurnAround();
                return;
            }

            Vector2 position = body.position;
            float targetX = movingRight ? origin.x + jarakKanan : origin.x - jarakKiri;
            position.x = Mathf.MoveTowards(position.x, targetX, kecepatan * Time.fixedDeltaTime);
            body.MovePosition(position);
            SetWalkingAnimator(true);

            if (Mathf.Approximately(position.x, targetX))
            {
                TurnAround();
            }
        }

        private void TurnAround()
        {
            movingRight = !movingRight;
            waitRemaining = jedaBalik;
            SetWalkingAnimator(false);
            UpdateVisualFlip();
        }

        private void UpdateVisualFlip()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.flipX = spriteAsliHadapKanan ? !movingRight : movingRight;
        }

        private void SetWalkingAnimator(bool walking)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(IsWalkingHash, walking);
            }
        }

        private bool HasWallAhead(float dir)
        {
            if (bodyCollider == null) return false;

            Bounds b = bodyCollider.bounds;
            Vector2 rayOrigin = new Vector2(b.center.x, b.center.y);
            float rayDistance = b.extents.x + jarakDeteksiTembok;
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.right * dir, rayDistance, wallLayer);
            return hit.collider != null;
        }

        private bool IsAtPlatformEdge(float dir)
        {
            if (bodyCollider == null) return false;

            Bounds b = bodyCollider.bounds;

            bool hasGroundUnderCenter = Physics2D.Raycast(b.center, Vector2.down, b.extents.y + jarakDeteksiJurang, groundLayer).collider != null;
            if (!hasGroundUnderCenter) return false;

            float checkX = dir > 0f ? b.max.x + offsetDepanJurang : b.min.x - offsetDepanJurang;
            Vector2 frontFootOrigin = new Vector2(checkX, b.min.y + 0.08f);
            bool hasGroundAhead = Physics2D.CircleCast(frontFootOrigin, 0.05f, Vector2.down, jarakDeteksiJurang, groundLayer).collider != null;

            return !hasGroundAhead;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePlayerContact(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlayerContact(collision);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandlePlayerTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandlePlayerTrigger(other);
        }

        private void HandlePlayerTrigger(Collider2D other)
        {
            if (defeated || other == null || !other.CompareTag("Player")) return;

            PlayerArmor armor = other.GetComponentInParent<PlayerArmor>();
            if (armor == null || armor.IsDead) return;

            Rigidbody2D playerRb = other.attachedRigidbody;
            if (playerRb != null && bodyCollider != null && playerRb.linearVelocity.y < -0.1f)
            {
                Collider2D playerBodyCol = armor.GetComponent<Collider2D>();
                if (playerBodyCol != null && playerBodyCol.bounds.min.y >= bodyCollider.bounds.max.y - 0.12f)
                {
                    return;
                }
            }

            armor.TakeDamage(body.position, 1);
        }

        private void HandlePlayerContact(Collision2D collision)
        {
            if (defeated || collision.rigidbody == null ||
                !collision.rigidbody.TryGetComponent<PlayerArmor>(out var armor)) return;

            if (armor.IsDead) return;

            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > -0.7f) continue;

                defeated = true;
                body.simulated = false;
                if (bodyCollider != null) bodyCollider.enabled = false;

                if (armor.TryGetComponent<PlayerMovement>(out var movement))
                {
                    movement.Bounce(pantulan);
                }

                AudioChannelVolume.PlaySfx2D(stompSfx, sfxVolume);
                AudioChannelVolume.PlaySfx2D(stoneBreakSfx, sfxVolume * 0.8f);

                stompingPlayer = armor;
                stompingPlayer.onPlayerDied.AddListener(Respawn);

                if (animator != null && animator.runtimeAnimatorController != null && deathAnimDelay > 0f)
                {
                    SetWalkingAnimator(false);
                    animator.SetTrigger(DieHash);
                    StartCoroutine(DisableAfterDeathAnim());
                }
                else
                {
                    gameObject.SetActive(false);
                }
                return;
            }

            armor.TakeDamage(body.position, 1);
        }

        private IEnumerator DisableAfterDeathAnim()
        {
            yield return new WaitForSeconds(deathAnimDelay);
            gameObject.SetActive(false);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying && body != null ? (Vector3)origin : transform.position;
            Vector3 left = center + Vector3.left * jarakKiri;
            Vector3 right = center + Vector3.right * jarakKanan;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(left, right);
            Gizmos.DrawWireSphere(left, 0.1f);
            Gizmos.DrawWireSphere(right, 0.1f);

            if (bodyCollider == null) bodyCollider = GetComponent<BoxCollider2D>();
            if (bodyCollider == null) return;

            Bounds b = bodyCollider.bounds;
            float dir = Application.isPlaying ? (movingRight ? 1f : -1f) : (mulaiKeKanan ? 1f : -1f);

            if (deteksiTembok)
            {
                float rayDistance = b.extents.x + jarakDeteksiTembok;
                Gizmos.color = Color.red;
                Gizmos.DrawLine(b.center, b.center + Vector3.right * (dir * rayDistance));
            }

            if (deteksiJurang)
            {
                float checkX = dir > 0f ? b.max.x + offsetDepanJurang : b.min.x - offsetDepanJurang;
                Vector3 frontFootOrigin = new Vector3(checkX, b.min.y + 0.08f, 0f);
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(frontFootOrigin, frontFootOrigin + Vector3.down * jarakDeteksiJurang);
            }
        }
    }
}
