using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Gamitech.Player
{
    /// <summary>
    /// Mengatur sistem Armor (4 -> 0), i-frames, knockback, feedback hurt kelap-kelip merah,
    /// visual perisai di karakter, serta kematian (1-hit saat armor 0) dan respawn di Checkpoint.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerArmor : MonoBehaviour
    {
        [Header("Armor Settings")]
        [SerializeField] private int maxArmor = 4;
        [SerializeField] private float invulnerabilityDuration = 1.2f;

        [Header("Default Knockback")]
        [SerializeField] private float defaultKnockbackX = 5.5f;
        [SerializeField] private float defaultKnockbackY = 6.0f;

        [Header("Hurt Visual Feedback")]
        [SerializeField] private Color hurtColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private float blinkInterval = 0.08f;

        [Header("Visual Armor di Karakter (Opsional)")]
        [Tooltip("Isi 4 GameObject perisai/orb di sekitar player. Hilang satu per satu saat armor berkurang.")]
        [SerializeField] private GameObject[] armorShieldVisuals;

        [Tooltip("Sprite saat memiliki armor (>= 1). Kosongkan jika belum pakai asset karakter.")]
        [SerializeField] private Sprite armoredSprite;

        [Tooltip("Sprite saat tidak punya armor (0). Kosongkan jika belum pakai asset karakter.")]
        [SerializeField] private Sprite unarmoredSprite;

        [Header("Respawn / Checkpoint")]
        [SerializeField] private Transform currentCheckpoint;

        [Header("Events")]
        public UnityEvent<int, int> onArmorChanged;
        public UnityEvent onPlayerDied;

        public event Action<int, int> ArmorUpdated;

        private PlayerMovement playerMovement;
        private SpriteRenderer spriteRenderer;
        private Color originalColor = Color.white;

        private int currentArmor;
        private bool isInvulnerable;
        private Vector3 initialSpawnPosition;
        private Coroutine hurtBlinkCoroutine;

        public int CurrentArmor => currentArmor;
        public int MaxArmor => maxArmor;
        public bool IsInvulnerable => isInvulnerable;

        private void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }

            initialSpawnPosition = transform.position;
        }

        private void Start()
        {
            SetArmor(maxArmor);
        }

        /// <summary>
        /// Dipanggil oleh Obstacle atau Enemy ketika player terkena serangan/jebakan.
        /// </summary>
        public void TakeDamage(Vector2 hitSourcePosition, int damage = 1, float knockbackX = -1f, float knockbackY = -1f)
        {
            if (isInvulnerable || damage <= 0) return;

            // Jika armor sudah 0, sentuhan berikutnya langsung mematikan player (1-hit mati)
            if (currentArmor <= 0)
            {
                Die();
                return;
            }

            int nextArmor = Mathf.Max(0, currentArmor - damage);
            SetArmor(nextArmor);

            float appliedForceX = knockbackX >= 0f ? knockbackX : defaultKnockbackX;
            float appliedForceY = knockbackY >= 0f ? knockbackY : defaultKnockbackY;
            playerMovement.ApplyKnockback(hitSourcePosition, appliedForceX, appliedForceY);

            StartInvulnerabilityFeedback();
        }

        /// <summary>
        /// Mengatur ulang jumlah armor (misalnya saat respawn atau mengambil item armor).
        /// </summary>
        public void SetArmor(int amount)
        {
            currentArmor = Mathf.Clamp(amount, 0, maxArmor);
            playerMovement.ApplyArmorWeight(currentArmor);
            RefreshArmorVisuals();

            onArmorChanged?.Invoke(currentArmor, maxArmor);
            ArmorUpdated?.Invoke(currentArmor, maxArmor);
        }

        /// <summary>
        /// Memperbarui titik checkpoint aktif untuk respawn.
        /// </summary>
        public void SetCheckpoint(Transform checkpointTransform)
        {
            currentCheckpoint = checkpointTransform;
        }

        /// <summary>
        /// Mematikan player lalu respawn ke checkpoint (atau posisi awal).
        /// </summary>
        public void Die()
        {
            StopHurtFeedback();
            onPlayerDied?.Invoke();
            Respawn();
        }

        public void Respawn()
        {
            Vector3 respawnPos = currentCheckpoint != null ? currentCheckpoint.position : initialSpawnPosition;
            transform.position = respawnPos;
            playerMovement.ResetMovement();
            SetArmor(maxArmor);
        }

        private void StartInvulnerabilityFeedback()
        {
            StopHurtFeedback();
            hurtBlinkCoroutine = StartCoroutine(HurtBlinkRoutine());
        }

        private void StopHurtFeedback()
        {
            if (hurtBlinkCoroutine != null)
            {
                StopCoroutine(hurtBlinkCoroutine);
                hurtBlinkCoroutine = null;
            }

            isInvulnerable = false;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
        }

        private IEnumerator HurtBlinkRoutine()
        {
            isInvulnerable = true;
            float elapsed = 0f;
            bool showHurtTint = true;

            while (elapsed < invulnerabilityDuration)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = showHurtTint ? hurtColor : originalColor;
                }

                showHurtTint = !showHurtTint;
                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            isInvulnerable = false;
            hurtBlinkCoroutine = null;
        }

        private void RefreshArmorVisuals()
        {
            if (armorShieldVisuals != null && armorShieldVisuals.Length > 0)
            {
                for (int i = 0; i < armorShieldVisuals.Length; i++)
                {
                    if (armorShieldVisuals[i] != null)
                    {
                        armorShieldVisuals[i].SetActive(i < currentArmor);
                    }
                }
            }

            if (spriteRenderer != null)
            {
                if (currentArmor > 0 && armoredSprite != null)
                {
                    spriteRenderer.sprite = armoredSprite;
                }
                else if (currentArmor <= 0 && unarmoredSprite != null)
                {
                    spriteRenderer.sprite = unarmoredSprite;
                }
            }
        }
    }
}
