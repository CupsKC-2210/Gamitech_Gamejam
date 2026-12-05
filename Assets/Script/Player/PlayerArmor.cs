using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Gamitech.Player
{
    /// <summary>
    /// Mengatur sistem Armor (4 -> 0), i-frames, knockback, feedback hurt kelap-kelip merah,
    /// visual perisai di karakter, serta kematian (menghilang + partikel butiran -> Game Over).
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerArmor : MonoBehaviour
    {
        public enum DeathCause
        {
            Damage,
            Obstacle,
            Enemy,
            Pitfall
        }

        [Header("Armor Settings")]
        [SerializeField] private int maxArmor = 4;
        [SerializeField] private float invulnerabilityDuration = 1.2f;

        [Header("Default Knockback")]
        [SerializeField] private float defaultKnockbackX = 5.5f;
        [SerializeField] private float defaultKnockbackY = 6.5f;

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

        [Header("Death & Game Over")]
        [Tooltip("ParticleSystem saat player mati. Jika kosong, otomatis membuat partikel butiran bawaan Unity.")]
        [SerializeField] private ParticleSystem deathParticles;
        [SerializeField] private Color deathParticleColor = new Color(1f, 0.9f, 0.85f, 1f);
        [SerializeField] private float deathToGameOverDelay = 0.85f;

        [Header("Events")]
        public UnityEvent<int, int> onArmorChanged;
        public UnityEvent onPlayerDied;

        public event Action<int, int> ArmorUpdated;
        public event Action<DeathCause> PlayerDiedWithCause;

        private PlayerMovement playerMovement;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private Color originalColor = Color.white;

        private int currentArmor;
        private bool isInvulnerable;
        private bool isDead;
        private Coroutine hurtBlinkCoroutine;

        public int CurrentArmor => currentArmor;
        public int MaxArmor => maxArmor;
        public bool IsInvulnerable => isInvulnerable;
        public bool IsDead => isDead;

        private void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }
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
            if (isDead || isInvulnerable || damage <= 0) return;

            // Jika armor sudah 0, sentuhan berikutnya langsung mematikan player (1-hit mati -> Game Over)
            if (currentArmor <= 0)
            {
                Die(DeathCause.Damage);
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
        /// Mengatur ulang jumlah armor.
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
        /// Mematikan player (default penyebab Damage/Obstacle).
        /// </summary>
        public void Die()
        {
            Die(DeathCause.Damage);
        }

        /// <summary>
        /// Mematikan player dengan penyebab spesifik (menghilang + partikel butiran -> Game Over).
        /// </summary>
        public void Die(DeathCause cause)
        {
            if (isDead) return;
            isDead = true;

            StopHurtFeedback();
            HidePlayerAndFreeze();
            PlayDeathParticles();

            onPlayerDied?.Invoke();
            StartCoroutine(NotifyGameOverAfterDelay(cause));
        }

        private void HidePlayerAndFreeze()
        {
            if (playerMovement != null)
            {
                playerMovement.ResetMovement();
                playerMovement.enabled = false;
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (bodyCollider != null)
            {
                bodyCollider.enabled = false;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            if (armorShieldVisuals != null)
            {
                for (int i = 0; i < armorShieldVisuals.Length; i++)
                {
                    if (armorShieldVisuals[i] != null)
                    {
                        armorShieldVisuals[i].SetActive(false);
                    }
                }
            }
        }

        private void PlayDeathParticles()
        {
            if (deathParticles == null)
            {
                deathParticles = CreateDefaultDeathParticles();
            }

            if (deathParticles != null)
            {
                deathParticles.transform.position = transform.position;
                deathParticles.Play();
            }
        }

        private ParticleSystem CreateDefaultDeathParticles()
        {
            GameObject fxObj = new GameObject("DeathParticles");
            fxObj.transform.position = transform.position;

            ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.22f);
            main.startColor = deathParticleColor;
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve shrinkCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)
            );
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, shrinkCurve);

            ParticleSystemRenderer psRenderer = fxObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sortingOrder = 5;
            }

            return ps;
        }

        private IEnumerator NotifyGameOverAfterDelay(DeathCause cause)
        {
            yield return new WaitForSecondsRealtime(deathToGameOverDelay);
            PlayerDiedWithCause?.Invoke(cause);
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
                        armorShieldVisuals[i].SetActive(!isDead && i < currentArmor);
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
